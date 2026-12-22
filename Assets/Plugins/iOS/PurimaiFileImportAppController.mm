#include <TargetConditionals.h>

#if defined(__APPLE__) && TARGET_OS_IOS

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <UniformTypeIdentifiers/UniformTypeIdentifiers.h>
#import <objc/runtime.h>
#include <atomic>
#include <cstdio>

#include "UnityAppController.h"
#include "UI/UnityScene.h"
#include "Unity/UnityInterface.h"

extern bool _unityAppReady;

namespace
{
    constexpr NSUInteger kCopyBufferSize = 64 * 1024;
    std::atomic<long long> gImportSequence{0};
    NSString* gPendingLaunchDuplicateUrl = nil;

    long long CurrentTimeMillis()
    {
        return static_cast<long long>([[NSDate date] timeIntervalSince1970] * 1000.0);
    }

    NSString* SanitizeFileName(NSString* rawName)
    {
        if (rawName == nil || rawName.length == 0)
            return [NSString stringWithFormat:@"imported_%lld", CurrentTimeMillis()];

        NSCharacterSet* illegalChars = [NSCharacterSet characterSetWithCharactersInString:@"\\/:*?\"<>|"];
        NSArray<NSString*>* parts = [rawName componentsSeparatedByCharactersInSet:illegalChars];
        NSString* sanitized = [parts componentsJoinedByString:@"_"];
        return sanitized.length > 0 ? sanitized : [NSString stringWithFormat:@"imported_%lld", CurrentTimeMillis()];
    }

    NSString* ExtractOriginalFileName(NSURL* effectiveUrl, NSURL* fallbackUrl)
    {
        NSString* candidate = effectiveUrl.lastPathComponent;
        if (candidate == nil || candidate.length == 0)
            candidate = fallbackUrl.lastPathComponent;

        return SanitizeFileName(candidate);
    }

    NSString* ExtractContentTypeIdentifier(NSURL* url)
    {
        UTType* contentType = nil;
        NSError* error = nil;
        if ([url getResourceValue:&contentType forKey:NSURLContentTypeKey error:&error] && contentType != nil)
            return contentType.identifier ?: @"";

        return @"";
    }

    NSString* AllocateDestinationPath(NSString* importDir, NSString* originalFileName)
    {
        NSFileManager* fm = [NSFileManager defaultManager];
        NSString* candidate = [importDir stringByAppendingPathComponent:originalFileName];
        if (![fm fileExistsAtPath:candidate])
            return candidate;

        NSString* ext = originalFileName.pathExtension;
        NSString* baseName = originalFileName.stringByDeletingPathExtension;
        long long seq = ++gImportSequence;
        NSString* uniqueName = ext.length > 0
            ? [NSString stringWithFormat:@"%@_%lld_%lld.%@", baseName, CurrentTimeMillis(), seq, ext]
            : [NSString stringWithFormat:@"%@_%lld_%lld", baseName, CurrentTimeMillis(), seq];

        return [importDir stringByAppendingPathComponent:uniqueName];
    }

    BOOL StreamCopyFile(NSURL* sourceUrl, NSString* destPath)
    {
        NSInputStream* input = [NSInputStream inputStreamWithURL:sourceUrl];
        NSOutputStream* output = [NSOutputStream outputStreamToFileAtPath:destPath append:NO];
        if (input == nil || output == nil)
            return NO;

        [input open];
        [output open];

        if (input.streamStatus == NSStreamStatusError || output.streamStatus == NSStreamStatusError)
        {
            [input close];
            [output close];
            [[NSFileManager defaultManager] removeItemAtPath:destPath error:nil];
            return NO;
        }

        NSMutableData* bufferData = [NSMutableData dataWithLength:kCopyBufferSize];
        uint8_t* buffer = static_cast<uint8_t*>(bufferData.mutableBytes);
        BOOL succeeded = YES;

        while ([input hasBytesAvailable] || input.streamStatus == NSStreamStatusOpen)
        {
            NSInteger bytesRead = [input read:buffer maxLength:kCopyBufferSize];
            if (bytesRead < 0)
            {
                succeeded = NO;
                break;
            }
            if (bytesRead == 0)
                break;

            NSInteger totalWritten = 0;
            while (totalWritten < bytesRead)
            {
                NSInteger written = [output write:(buffer + totalWritten) maxLength:(bytesRead - totalWritten)];
                if (written <= 0)
                {
                    succeeded = NO;
                    break;
                }
                totalWritten += written;
            }

            if (!succeeded)
                break;
        }

        [input close];
        [output close];

        if (!succeeded)
            [[NSFileManager defaultManager] removeItemAtPath:destPath error:nil];

        return succeeded;
    }

    void CleanupInboxItemIfNeeded(NSURL* sourceUrl, NSString* documentsDir, NSString* copiedDestPath)
    {
        if (sourceUrl == nil || documentsDir == nil)
            return;

        NSURL* inboxUrl = [NSURL fileURLWithPath:[documentsDir stringByAppendingPathComponent:@"Inbox"] isDirectory:YES];
        NSString* resolvedInbox = inboxUrl.URLByResolvingSymlinksInPath.path;
        NSString* resolvedSource = sourceUrl.URLByResolvingSymlinksInPath.path;
        NSString* resolvedDest = [NSURL fileURLWithPath:copiedDestPath].URLByResolvingSymlinksInPath.path;

        if (resolvedInbox.length == 0 || resolvedSource.length == 0)
            return;

        NSString* inboxPrefix = [resolvedInbox hasSuffix:@"/"]
            ? resolvedInbox
            : [resolvedInbox stringByAppendingString:@"/"];

        if ([resolvedSource hasPrefix:inboxPrefix] && ![resolvedSource isEqualToString:resolvedDest])
            [[NSFileManager defaultManager] removeItemAtURL:sourceUrl error:nil];
    }

    void EnqueueAndNotifyUnity(NSString* documentsDir, NSString* destPath, NSString* originalFileName, NSString* sourceUri, NSString* wantType)
    {
        NSFileManager* fm = [NSFileManager defaultManager];
        NSString* pendingDir = [documentsDir stringByAppendingPathComponent:@"PendingImports"];
        NSError* dirError = nil;
        if (![fm createDirectoryAtPath:pendingDir withIntermediateDirectories:YES attributes:nil error:&dirError])
        {
            NSLog(@"[FileImport] Failed to create PendingImports dir: %@", dirError);
            return;
        }

        NSDictionary<NSString*, NSString*>* record = @{
            @"sandboxFilePath": destPath ?: @"",
            @"originalFileName": originalFileName ?: @"",
            @"sourceUri": sourceUri ?: @"",
            @"wantType": wantType ?: @""
        };

        NSError* jsonError = nil;
        NSData* jsonData = [NSJSONSerialization dataWithJSONObject:record options:0 error:&jsonError];
        if (jsonData == nil)
        {
            NSLog(@"[FileImport] Failed to serialize PendingImportRecord: %@", jsonError);
            return;
        }

        long long seq = ++gImportSequence;
        NSString* token = [NSString stringWithFormat:@"%lld_%lld", CurrentTimeMillis(), seq];
        NSString* tempPath = [pendingDir stringByAppendingPathComponent:[NSString stringWithFormat:@"%@.tmp", token]];
        NSString* finalPath = [pendingDir stringByAppendingPathComponent:[NSString stringWithFormat:@"%@.json", token]];

        if (![jsonData writeToFile:tempPath options:0 error:&dirError])
        {
            NSLog(@"[FileImport] Failed to write temp queue file: %@", dirError);
            return;
        }

        if (std::rename(tempPath.fileSystemRepresentation, finalPath.fileSystemRepresentation) != 0)
        {
            NSLog(@"[FileImport] Failed to rename temp queue file to final json: %@", finalPath);
            [fm removeItemAtPath:tempPath error:nil];
            return;
        }

        NSString* payload = [[NSString alloc] initWithData:jsonData encoding:NSUTF8StringEncoding];
        dispatch_block_t notifyBlock = ^{
            if (_unityAppReady && payload != nil)
                UnitySendMessage("ImportReceiver", "OnFileReceived", payload.UTF8String);
        };

        if ([NSThread isMainThread])
            notifyBlock();
        else
            dispatch_async(dispatch_get_main_queue(), notifyBlock);
    }

    struct ScopedSecurityAccess
    {
        NSURL* url;
        BOOL active;

        explicit ScopedSecurityAccess(NSURL* targetUrl)
            : url(targetUrl), active(targetUrl != nil ? [targetUrl startAccessingSecurityScopedResource] : NO)
        {
        }

        ~ScopedSecurityAccess()
        {
            if (active && url != nil)
                [url stopAccessingSecurityScopedResource];
        }

        ScopedSecurityAccess(const ScopedSecurityAccess&) = delete;
        ScopedSecurityAccess& operator=(const ScopedSecurityAccess&) = delete;
    };

    void CopyIncomingUrlToSandbox(NSURL* url)
    {
        if (url == nil || !url.isFileURL)
            return;

        NSString* documentsDir = NSSearchPathForDirectoriesInDomains(NSDocumentDirectory, NSUserDomainMask, YES).firstObject;
        if (documentsDir == nil || documentsDir.length == 0)
            return;

        NSFileManager* fm = [NSFileManager defaultManager];
        NSString* importDir = [documentsDir stringByAppendingPathComponent:@"Imports"];
        NSError* dirError = nil;
        if (![fm createDirectoryAtPath:importDir withIntermediateDirectories:YES attributes:nil error:&dirError])
        {
            NSLog(@"[FileImport] Failed to create Imports dir: %@", dirError);
            return;
        }

        ScopedSecurityAccess securityScope(url);

        __block BOOL copied = NO;
        __block NSString* destPath = nil;
        __block NSString* originalFileName = nil;
        __block NSString* wantType = @"";

        auto copyAccessor = ^(NSURL* coordinatedUrl) {
            NSURL* targetUrl = coordinatedUrl ?: url;
            wantType = ExtractContentTypeIdentifier(targetUrl);
            originalFileName = ExtractOriginalFileName(targetUrl, url);
            destPath = AllocateDestinationPath(importDir, originalFileName);
            copied = StreamCopyFile(targetUrl, destPath);
        };

        NSError* coordError = nil;
        NSFileCoordinator* coordinator = [[NSFileCoordinator alloc] initWithFilePresenter:nil];
        [coordinator coordinateReadingItemAtURL:url
                                        options:NSFileCoordinatorReadingWithoutChanges
                                          error:&coordError
                                     byAccessor:copyAccessor];

        if (!copied && coordError != nil)
            copyAccessor(url);

        if (!copied || destPath == nil)
        {
            NSLog(@"[FileImport] Failed to copy incoming URL: %@ (coordError: %@)", url, coordError);
            return;
        }

        CleanupInboxItemIfNeeded(url, documentsDir, destPath);
        EnqueueAndNotifyUnity(documentsDir, destPath, originalFileName, url.absoluteString, wantType);
    }
}

@interface PurimaiFileImportAppController : UnityAppController
@end

@implementation PurimaiFileImportAppController

- (BOOL)application:(UIApplication*)application didFinishLaunchingWithOptions:(NSDictionary*)launchOptions
{
    BOOL result = [super application:application didFinishLaunchingWithOptions:launchOptions];

    NSURL* launchUrl = launchOptions[UIApplicationLaunchOptionsURLKey];
    if ([launchUrl isKindOfClass:[NSURL class]] && launchUrl.isFileURL)
    {
        gPendingLaunchDuplicateUrl = [launchUrl.absoluteString copy];
        CopyIncomingUrlToSandbox(launchUrl);
    }

    return result;
}

- (void)applicationDidBecomeActive:(UIApplication*)application
{
    [super applicationDidBecomeActive:application];

    if (gPendingLaunchDuplicateUrl != nil)
    {
        dispatch_async(dispatch_get_main_queue(), ^{
            gPendingLaunchDuplicateUrl = nil;
        });
    }
}

- (BOOL)application:(UIApplication*)app openURL:(NSURL*)url options:(NSDictionary<NSString*, id>*)options
{
    BOOL result = [super application:app openURL:url options:options];

    if ([url isKindOfClass:[NSURL class]] && url.isFileURL)
    {
        if (gPendingLaunchDuplicateUrl != nil && [url.absoluteString isEqualToString:gPendingLaunchDuplicateUrl])
        {
            gPendingLaunchDuplicateUrl = nil;
            return result;
        }

        CopyIncomingUrlToSandbox(url);
    }

    return result;
}

@end

IMPL_APP_CONTROLLER_SUBCLASS(PurimaiFileImportAppController)

@implementation UnityScene (PurimaiFileImport)

+ (void)load
{
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        Class cls = [UnityScene class];

        SEL connectSel = @selector(scene:willConnectToSession:options:);
        SEL swizzledConnectSel = @selector(purimai_scene:willConnectToSession:options:);
        Method connectMethod = class_getInstanceMethod(cls, connectSel);
        Method swizzledConnectMethod = class_getInstanceMethod(cls, swizzledConnectSel);
        if (connectMethod != nullptr && swizzledConnectMethod != nullptr)
            method_exchangeImplementations(connectMethod, swizzledConnectMethod);

        SEL openSel = @selector(scene:openURLContexts:);
        SEL swizzledOpenSel = @selector(purimai_scene:openURLContexts:);
        Method openMethod = class_getInstanceMethod(cls, openSel);
        Method swizzledOpenMethod = class_getInstanceMethod(cls, swizzledOpenSel);
        if (openMethod != nullptr && swizzledOpenMethod != nullptr)
            method_exchangeImplementations(openMethod, swizzledOpenMethod);
    });
}

- (void)purimai_scene:(UIScene*)scene willConnectToSession:(UISceneSession*)session options:(UISceneConnectionOptions*)connectionOptions
{
    for (UIOpenURLContext* context in connectionOptions.URLContexts)
    {
        if (context.URL != nil && context.URL.isFileURL)
            CopyIncomingUrlToSandbox(context.URL);
    }

    [self purimai_scene:scene willConnectToSession:session options:connectionOptions];
}

- (void)purimai_scene:(UIScene*)scene openURLContexts:(NSSet<UIOpenURLContext*>*)URLContexts
{
    for (UIOpenURLContext* context in URLContexts)
    {
        if (context.URL != nil && context.URL.isFileURL)
            CopyIncomingUrlToSandbox(context.URL);
    }

    [self purimai_scene:scene openURLContexts:URLContexts];
}

@end

extern "C" void Purimai_ShareFile(const char* filePathUtf8)
{
    if (filePathUtf8 == nullptr)
        return;

    NSString* filePath = [NSString stringWithUTF8String:filePathUtf8];
    if (filePath == nil || filePath.length == 0)
        return;

    dispatch_async(dispatch_get_main_queue(), ^{
        if (![[NSFileManager defaultManager] fileExistsAtPath:filePath])
            return;

        NSURL* fileUrl = [NSURL fileURLWithPath:filePath];
        UIViewController* presenter = UnityGetGLViewController();
        while (presenter.presentedViewController != nil)
            presenter = presenter.presentedViewController;

        if (presenter == nil)
            return;

        UIActivityViewController* activityVC =
            [[UIActivityViewController alloc] initWithActivityItems:@[fileUrl] applicationActivities:nil];

        UIPopoverPresentationController* popover = activityVC.popoverPresentationController;
        if (popover != nil)
        {
            popover.sourceView = presenter.view;
            popover.sourceRect = CGRectMake(CGRectGetMidX(presenter.view.bounds),
                                            CGRectGetMidY(presenter.view.bounds),
                                            1.0,
                                            1.0);
            popover.permittedArrowDirections = 0;
        }

        [presenter presentViewController:activityVC animated:YES completion:nil];
    });
}

#endif

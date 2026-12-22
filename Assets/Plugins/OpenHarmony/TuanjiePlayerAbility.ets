import window from '@ohos.window';
import promptAction from '@ohos.promptAction';
import { AbilityConstant, common, OpenLinkOptions, UIAbility, Want } from '@kit.AbilityKit';
import { BusinessError } from '@kit.BasicServicesKit';
import { fileIo, fileUri } from '@kit.CoreFileKit';
import { uniformTypeDescriptor } from '@kit.ArkData';
import { i18n } from '@kit.LocalizationKit';
import { systemShare } from '@kit.ShareKit';
import { privacyManager } from '@kit.StoreKit';
import {
  REGISTER_GLOBAL_CALL_OBJECT,
  UNREGISTER_GLOBAL_CALL_OBJECT,
  SetToGlobalThis,
  Tuanjie,
  TuanjiePlayer,
  TuanjieLog
} from 'tuanjieLib';
//import { launchAcceleration } from '@kit.GraphicsAccelerateKit';

interface PendingImportRecord {
  sandboxFilePath: string;
  originalFileName: string;
  sourceUri: string;
  wantType: string;
}

const PRIVACY_BRIDGE_NAME: string = 'PrivacyBridge';
const LOCALIZATION_BRIDGE_NAME: string = 'LocalizationBridge';
const SHARE_BRIDGE_NAME: string = 'ShareBridge';

class ShareBridge {
  private context: common.UIAbilityContext;

  constructor(context: common.UIAbilityContext) {
    this.context = context;
  }

  shareFile(filePath: string, title: string): void {
    if (!filePath || filePath.length === 0) {
      return;
    }

    try {
      const uri = fileUri.getUriFromPath(filePath);
      const sharedData = new systemShare.SharedData({
        utd: uniformTypeDescriptor.UniformDataType.ZIP_ARCHIVE,
        uri: uri,
        title: title && title.length > 0 ? title : 'Purimai Logs'
      });

      const controller = new systemShare.ShareController(sharedData);
      controller.show(this.context, {
        selectionMode: systemShare.SelectionMode.SINGLE,
        previewMode: systemShare.SharePreviewMode.DETAIL
      }).catch((err: BusinessError) => {
        TuanjieLog.error(`[Share] ShareController.show failed (${err.code}): ${err.message}`);
      });
    } catch (err) {
      const error = err as BusinessError;
      TuanjieLog.error(`[Share] shareFile failed (${error.code}): ${error.message}`);
    }
  }
}

class LocalizationBridge {
  private context: common.UIAbilityContext;

  constructor(context: common.UIAbilityContext) {
    this.context = context;
  }

  getSystemLanguage(): string {
    try {
      const lang: string = i18n.System.getSystemLanguage();
      if (lang && lang.length > 0) {
        return lang;
      }
    } catch (err) {
      const error = err as BusinessError;
      TuanjieLog.warn(`[Localization] getSystemLanguage failed (${error.code}): ${error.message}`);
    }

    const configLang: string = this.context.config?.language ?? '';
    if (configLang.length > 0) {
      return configLang;
    }

    return '';
  }
}

class PrivacyBridge {
  private context: common.UIAbilityContext;
  private windowStage: window.WindowStage | null = null;

  constructor(context: common.UIAbilityContext) {
    this.context = context;
  }

  setWindowStage(windowStage: window.WindowStage | null): void {
    this.windowStage = windowStage;
  }

  getPrivacyStatementUrl(fallbackUrl: string): string {
    if (!canIUse('SystemCapability.AppGalleryService.PrivacyManager')) {
      return fallbackUrl;
    }

    try {
      const info: privacyManager.AppPrivacyMgmtInfo = privacyManager.getAppPrivacyMgmtInfo();
      const links: privacyManager.AppPrivacyLink[] = info.privacyInfo;
      for (let i = 0; i < links.length; i++) {
        if (links[i].type === privacyManager.AppPrivacyLinkType.PRIVACY_STATEMENT_LINK && links[i].url.length > 0) {
          return links[i].url;
        }
      }
    } catch (err) {
      const error = err as BusinessError;
      TuanjieLog.warn(`[Privacy] getAppPrivacyMgmtInfo fallback (${error.code}): ${error.message}`);
    }

    return fallbackUrl;
  }

  openPrivacyStatement(fallbackUrl: string): void {
    const targetUrl = this.getPrivacyStatementUrl(fallbackUrl);
    if (targetUrl.length === 0) {
      return;
    }

    const options: OpenLinkOptions = { appLinkingOnly: false };
    this.context.openLink(targetUrl, options).catch(() => {
      const browserWant: Want = {
        action: 'ohos.want.action.viewData',
        entities: ['entity.system.browsable'],
        uri: targetUrl
      };
      this.context.startAbility(browserWant).catch((err: BusinessError) => {
        TuanjieLog.error(`[Privacy] Failed to open privacy statement (${err.code}): ${err.message}`);
      });
    });
  }

  isPrivacyAgreed(): boolean {
    if (!canIUse('SystemCapability.AppGalleryService.PrivacyManager')) {
      return true;
    }

    try {
      const results: privacyManager.AppPrivacyResult[] = privacyManager.getAppPrivacyResult();
      for (let i = 0; i < results.length; i++) {
        if (results[i].result !== privacyManager.AppPrivacyResultType.FULL_MODE_AGREED) {
          return false;
        }
      }
      return results.length > 0;
    } catch (err) {
      const error = err as BusinessError;
      TuanjieLog.warn(`[Privacy] getAppPrivacyResult failed (${error.code}): ${error.message}`);
      return true;
    }
  }

  requestPrivacyConsent(): void {
    if (!canIUse('SystemCapability.AppGalleryService.PrivacyManager')) {
      return;
    }

    try {
      privacyManager.requestAppPrivacyConsent(this.context).catch((err: BusinessError) => {
        TuanjieLog.error(`[Privacy] requestAppPrivacyConsent failed (${err.code}): ${err.message}`);
      });
    } catch (err) {
      const error = err as BusinessError;
      TuanjieLog.error(`[Privacy] requestAppPrivacyConsent exception (${error.code}): ${error.message}`);
    }
  }

  confirmAndRevokeConsent(title: string, message: string, cancelText: string, confirmText: string): void {
    if (this.windowStage === null) {
      this.revokeConsentAndExit();
      return;
    }

    try {
      const uiContext = this.windowStage.getMainWindowSync().getUIContext();
      const dialogOptions: promptAction.ShowDialogOptions = {
        title: title,
        message: message,
        buttons: [
          { text: cancelText, color: '#666666' },
          { text: confirmText, color: '#E84026' }
        ]
      };
      uiContext.getPromptAction().showDialog(dialogOptions).then((res: promptAction.ShowDialogSuccessResponse) => {
        if (res.index === 1) {
          this.revokeConsentAndExit();
        }
      }).catch((err: BusinessError) => {
        TuanjieLog.error(`[Privacy] showDialog failed (${err.code}): ${err.message}`);
      });
    } catch (err) {
      const error = err as BusinessError;
      TuanjieLog.error(`[Privacy] Failed to present dialog (${error.code}): ${error.message}`);
    }
  }

  private revokeConsentAndExit(): void {
    if (canIUse('SystemCapability.AppGalleryService.PrivacyManager')) {
      try {
        privacyManager.disableService();
      } catch (err) {
        const error = err as BusinessError;
        TuanjieLog.error(`[Privacy] disableService failed (${error.code}): ${error.message}`);
      }
    }

    this.context.terminateSelf().catch((err: BusinessError) => {
      TuanjieLog.error(`[Privacy] terminateSelf failed (${err.code}): ${err.message}`);
    });
  }
}

export default class TuanjiePlayerAbility extends UIAbility {
  private defaultPageUri: string = 'pages/Index';
  private tuanjiePlayer: TuanjiePlayer = TuanjiePlayer.getInstance();
  private privacyBridge: PrivacyBridge | null = null;
  private localizationBridge: LocalizationBridge | null = null;
  private shareBridge: ShareBridge | null = null;
  private importSeq: number = 0;

  onCreate(want: Want, launchParam: AbilityConstant.LaunchParam): void {
    this.setConfig();
    this.registerHmsAbility();
    this.privacyBridge = new PrivacyBridge(this.context);
    REGISTER_GLOBAL_CALL_OBJECT(PRIVACY_BRIDGE_NAME, this.privacyBridge);
    this.localizationBridge = new LocalizationBridge(this.context);
    REGISTER_GLOBAL_CALL_OBJECT(LOCALIZATION_BRIDGE_NAME, this.localizationBridge);
    this.shareBridge = new ShareBridge(this.context);
    REGISTER_GLOBAL_CALL_OBJECT(SHARE_BRIDGE_NAME, this.shareBridge);
    this.tuanjiePlayer.onCreate(this.context, want, launchParam);
    this.handleIncomingWant(want);
  }

  onDestroy(): void {
    UNREGISTER_GLOBAL_CALL_OBJECT(SHARE_BRIDGE_NAME);
    this.shareBridge = null;
    UNREGISTER_GLOBAL_CALL_OBJECT(LOCALIZATION_BRIDGE_NAME);
    this.localizationBridge = null;
    UNREGISTER_GLOBAL_CALL_OBJECT(PRIVACY_BRIDGE_NAME);
    this.privacyBridge = null;
    this.tuanjiePlayer.onDestroy();
  }

  onWindowStageCreate(windowStage: window.WindowStage): void {
    this.privacyBridge?.setWindowStage(windowStage);
    windowStage.loadContent(this.defaultPageUri, (err: ESObject, data: ESObject) => {
      if (err.code) {
        TuanjieLog.error('Failed to load the content. Cause: %{public}s', JSON.stringify(err) ?? '');
        return;
      }
      TuanjieLog.info('Succeeded in loading the content. Data: %{public}s', JSON.stringify(data) ?? '');
    });
    this.tuanjiePlayer.onWindowStageCreate(windowStage);
  }

  onWindowStageWillDestroy(): void {
    this.tuanjiePlayer.onWindowStageWillDestroy();
  }

  onWindowStageDestroy(): void {
    this.privacyBridge?.setWindowStage(null);
    this.tuanjiePlayer.onWindowStageDestroy();
  }

  onForeground(): void {
    this.tuanjiePlayer.onForeground();
  }

  onBackground(): void {
    this.tuanjiePlayer.onBackground();
  }

  onNewWant(want: Want, launchParam: AbilityConstant.LaunchParam): void {
    this.tuanjiePlayer.onNewWant(want, launchParam);
    this.handleIncomingWant(want);
  }

  setConfig(): void {
    SetToGlobalThis('staticSplashScreenFit', $r('app.integer.StaticSplashScreenFit'));
    SetToGlobalThis('appSplash', $r('app.media.app_splash'));
    SetToGlobalThis('showStaticSplash', $r('app.integer.ShowStaticSplashScreen'));
  }

  private registerHmsAbility(): void {
    SetToGlobalThis('isLaunchSnapshotEnabled', this.isLaunchSnapshotEnabled);
  }

  private isLaunchSnapshotEnabled(): boolean {
    let enable = false;
    if (canIUse('SystemCapability.GraphicsGame.LaunchAcceleration')) {
      //enable = launchAcceleration.isLaunchMirrorEnabled();
      TuanjieLog.info(`launchAcceleration isLaunchMirrorEnabled enable = ${enable}`);
    }
    return enable;
  }

  private handleIncomingWant(want: Want): void {
    const uris = this.collectIncomingUris(want);
    if (uris.length === 0) {
      return;
    }

    const wantType: string = want.type ?? '';
    for (let i = 0; i < uris.length; i++) {
      this.copyIncomingUriToSandbox(uris[i], wantType);
    }
  }

  private collectIncomingUris(want: Want): string[] {
    const result: string[] = [];

    if (want.uri && want.uri.startsWith('file://')) {
      result.push(want.uri);
    }

    const params = want.parameters;
    if (params) {
      const streamParam = params['ability.params.stream'];
      if (Array.isArray(streamParam)) {
        for (let i = 0; i < streamParam.length; i++) {
          const item: Object = streamParam[i];
          if (typeof item === 'string' && item.startsWith('file://') && result.indexOf(item) < 0) {
            result.push(item);
          }
        }
      } else if (typeof streamParam === 'string' && streamParam.startsWith('file://') && result.indexOf(streamParam) < 0) {
        result.push(streamParam);
      }
    }

    return result;
  }

  private extractFileName(uri: string): string {
    try {
      const parsed = new fileUri.FileUri(uri);
      if (parsed.name && parsed.name.length > 0) {
        return this.sanitizeFileName(parsed.name);
      }
    } catch (_) {
      // Fallback to manual URI decoding below
    }

    const withoutQuery = uri.split('?')[0];
    const rawName = decodeURIComponent(withoutQuery.substring(withoutQuery.lastIndexOf('/') + 1));
    return this.sanitizeFileName(rawName.length > 0 ? rawName : `imported_${Date.now()}`);
  }

  private sanitizeFileName(name: string): string {
    return name.replace(/[\\/:*?"<>|]/g, '_');
  }

  private ensureDirectory(dirPath: string): void {
    if (!fileIo.accessSync(dirPath)) {
      fileIo.mkdirSync(dirPath, true);
    }
  }

  private allocateDestPath(importDir: string, originalFileName: string): string {
    const candidate = `${importDir}/${originalFileName}`;
    if (!fileIo.accessSync(candidate)) {
      return candidate;
    }

    const dotIndex = originalFileName.lastIndexOf('.');
    const baseName = dotIndex > 0 ? originalFileName.substring(0, dotIndex) : originalFileName;
    const ext = dotIndex > 0 ? originalFileName.substring(dotIndex) : '';
    this.importSeq += 1;
    return `${importDir}/${baseName}_${Date.now()}_${this.importSeq}${ext}`;
  }

  private copyIncomingUriToSandbox(uri: string, wantType: string): void {
    let srcFile: fileIo.File | null = null;
    let destFile: fileIo.File | null = null;

    try {
      srcFile = fileIo.openSync(uri, fileIo.OpenMode.READ_ONLY);

      const originalFileName = this.extractFileName(uri);
      const importDir = `${this.context.filesDir}/Imports`;
      this.ensureDirectory(importDir);

      const destPath = this.allocateDestPath(importDir, originalFileName);
      destFile = fileIo.openSync(
        destPath,
        fileIo.OpenMode.READ_WRITE | fileIo.OpenMode.CREATE | fileIo.OpenMode.TRUNC
      );
      fileIo.copyFileSync(srcFile.fd, destFile.fd);

      fileIo.closeSync(srcFile);
      srcFile = null;
      fileIo.closeSync(destFile);
      destFile = null;

      const record: PendingImportRecord = {
        sandboxFilePath: destPath,
        originalFileName: originalFileName,
        sourceUri: uri,
        wantType: wantType
      };
      this.enqueueAndNotifyUnity(record);
    } catch (err) {
      TuanjieLog.error(`[FileImport] Failed to copy uri: ${uri}, err: ${JSON.stringify(err)}`);
    } finally {
      if (srcFile !== null) {
        try {
          fileIo.closeSync(srcFile);
        } catch (_) {
        }
      }
      if (destFile !== null) {
        try {
          fileIo.closeSync(destFile);
        } catch (_) {
        }
      }
    }
  }

  private enqueueAndNotifyUnity(record: PendingImportRecord): void {
    const pendingDir = `${this.context.filesDir}/PendingImports`;
    this.ensureDirectory(pendingDir);

    this.importSeq += 1;
    const token = `${Date.now()}_${this.importSeq}`;
    const tempPath = `${pendingDir}/${token}.tmp`;
    const finalPath = `${pendingDir}/${token}.json`;
    const payload = JSON.stringify(record);

    const queueFile = fileIo.openSync(
      tempPath,
      fileIo.OpenMode.READ_WRITE | fileIo.OpenMode.CREATE | fileIo.OpenMode.TRUNC
    );
    fileIo.writeSync(queueFile.fd, payload);
    fileIo.closeSync(queueFile);
    fileIo.renameSync(tempPath, finalPath);

    try {
      Tuanjie.TuanjieSendMessage('ImportReceiver', 'OnFileReceived', payload);
    } catch (_) {
      // During cold start, the C# runtime may not be initialized yet;
      // ImportReceiver will consume PendingImports/*.json once started.
    }
  }
}

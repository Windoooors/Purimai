import window from '@ohos.window';
import { AbilityConstant, UIAbility, Want } from '@kit.AbilityKit';
import { fileIo, fileUri } from '@kit.CoreFileKit';
import { SetToGlobalThis, Tuanjie, TuanjiePlayer, TuanjieLog } from 'tuanjieLib';
//import { launchAcceleration } from '@kit.GraphicsAccelerateKit';

interface PendingImportRecord {
  sandboxFilePath: string;
  originalFileName: string;
  sourceUri: string;
  wantType: string;
}

export default class TuanjiePlayerAbility extends UIAbility {
  private defaultPageUri: string = 'pages/Index';
  private tuanjiePlayer: TuanjiePlayer = TuanjiePlayer.getInstance();
  private importSeq: number = 0;

  onCreate(want: Want, launchParam: AbilityConstant.LaunchParam): void {
    this.setConfig();
    this.registerHmsAbility();
    this.tuanjiePlayer.onCreate(this.context, want, launchParam);
    this.handleIncomingWant(want);
  }

  onDestroy(): void {
    this.tuanjiePlayer.onDestroy();
  }

  onWindowStageCreate(windowStage: window.WindowStage): void {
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

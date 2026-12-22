using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using CompressionLevel = System.IO.Compression.CompressionLevel;
#if UNITY_EDITOR
using UnityEditor;
#elif UNITY_IOS
using System.Runtime.InteropServices;
#endif

namespace Logging
{
    public static class LogExporter
    {
        private const string ExportFolderName = "LogExports";
        private const string ShareTitle = "Purimai Logs";

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void Purimai_ShareFile(string filePath);
#endif

        public static void ExportLogs()
        {
            try
            {
                var archivePath = CreateLogArchive();
                if (string.IsNullOrEmpty(archivePath))
                    return;

                ShareArchive(archivePath);
            }
            catch (Exception ex)
            {
                Logger.LogException(ex, "Failed to export logs");
            }
        }

        private static string CreateLogArchive()
        {
            Logger.Flush();

            var logDir = Logger.LogDirectory;
            if (!Directory.Exists(logDir))
                Directory.CreateDirectory(logDir);

            var logFiles = Directory.GetFiles(logDir, "*.log");
            if (logFiles.Length == 0)
            {
                Logger.LogInfo("Log export requested with no prior log files.");
                Logger.Flush();
                logFiles = Directory.GetFiles(logDir, "*.log");
            }

            if (logFiles.Length == 0)
                return null;

            var exportDir = Path.Combine(Application.temporaryCachePath, ExportFolderName);
            Directory.CreateDirectory(exportDir);
            CleanupPreviousArchives(exportDir);

            var archiveName = $"purimai-logs-{DateTime.Now:yyyyMMdd-HHmmss}.zip";
            var archivePath = Path.Combine(exportDir, archiveName);

            using (var archiveStream = new FileStream(archivePath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create))
            {
                foreach (var logFile in logFiles)
                {
                    var entryName = Path.GetFileName(logFile);
                    var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);

                    using var sourceStream = new FileStream(logFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var entryStream = entry.Open();
                    sourceStream.CopyTo(entryStream);
                }
            }

            Logger.LogInfo($"Packaged {logFiles.Length} log file(s) into {archiveName}.");
            return archivePath;
        }

        private static void CleanupPreviousArchives(string exportDir)
        {
            foreach (var oldZip in Directory.GetFiles(exportDir, "*.zip"))
            {
                try
                {
                    File.Delete(oldZip);
                }
                catch (Exception)
                {
                    // Ignore locked or already-removed temporary archives.
                }
            }
        }

        private static void ShareArchive(string archivePath)
        {
#if UNITY_EDITOR
            EditorUtility.RevealInFinder(archivePath);
#elif UNITY_ANDROID
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            using var importActivity = new AndroidJavaClass("org.setchin.purimai.fileimport.PurimaiFileImportActivity");
            importActivity.CallStatic("shareFile", activity, archivePath, ShareTitle);
#elif UNITY_IOS
            Purimai_ShareFile(archivePath);
#elif UNITY_OPENHARMONY
            OpenHarmonyJSClass.CallOnUIThread("ShareBridge", "shareFile", archivePath, ShareTitle);
#else
            var exportDir = Path.GetDirectoryName(archivePath);
            if (!string.IsNullOrEmpty(exportDir))
                Application.OpenURL("file://" + exportDir);
#endif
        }
    }
}

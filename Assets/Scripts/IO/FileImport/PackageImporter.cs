using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Logger = Logging.Logger;

namespace IO.FileImport
{
    public readonly struct PackageImportResult
    {
        public PackageImportResult(IReadOnlyList<string> importedChartDirectories, int importedSkinCount)
        {
            ImportedChartDirectories = importedChartDirectories ?? Array.Empty<string>();
            ImportedSkinCount = importedSkinCount;
        }

        public IReadOnlyList<string> ImportedChartDirectories { get; }
        public int ImportedSkinCount { get; }
    }

    public static class PackageImporter
    {
        public static async Task<PackageImportResult> ImportBatchAsync(
            IReadOnlyList<ImportedFileInfo> files,
            IProgress<ImportProgressReport> progress = null)
        {
            if (files == null || files.Count == 0)
                return new PackageImportResult(Array.Empty<string>(), 0);

            var persistentDataPath = Application.persistentDataPath;
            var chartsRoot = Path.Combine(persistentDataPath, "Charts");
            var skinsRoot = Path.Combine(persistentDataPath, "Skins");

            return await Task.Run(() =>
            {
                Directory.CreateDirectory(chartsRoot);
                Directory.CreateDirectory(skinsRoot);

                var importedChartDirs = new List<string>();
                var usedDirsInBatch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var importedSkinCount = 0;

                for (var fileIndex = 0; fileIndex < files.Count; fileIndex++)
                {
                    var fileInfo = files[fileIndex];
                    try
                    {
                        switch (fileInfo.FileType)
                        {
                            case ImportedFileType.ChartPackage:
                                ExtractArchiveUnits(
                                    fileInfo,
                                    "maidata.txt",
                                    chartsRoot,
                                    "imported_chart",
                                    false,
                                    usedDirsInBatch,
                                    importedChartDirs,
                                    fileIndex,
                                    files.Count,
                                    progress);
                                break;

                            case ImportedFileType.SkinPackage:
                                var skinDirs = new List<string>();
                                ExtractArchiveUnits(
                                    fileInfo,
                                    "metadata.json",
                                    skinsRoot,
                                    "imported_skin",
                                    true,
                                    usedDirsInBatch,
                                    skinDirs,
                                    fileIndex,
                                    files.Count,
                                    progress);
                                importedSkinCount += skinDirs.Count;
                                break;

                            default:
                                Logger.LogError(
                                    $"Skipped unsupported or corrupted package: {fileInfo.OriginalFileName}");
                                ReportFileProgress(progress, fileIndex, files.Count, 1f, fileInfo.OriginalFileName);
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError(
                            $"Failed to import '{fileInfo.OriginalFileName}': {ex.Message}\nStack Trace: {ex.StackTrace}");
                        ReportFileProgress(progress, fileIndex, files.Count, 1f, fileInfo.OriginalFileName);
                    }
                    finally
                    {
                        TryDeleteFile(fileInfo.SandboxFilePath);
                    }
                }

                return new PackageImportResult(importedChartDirs, importedSkinCount);
            });
        }

        private static void ExtractArchiveUnits(
            ImportedFileInfo fileInfo,
            string markerFileName,
            string destinationRoot,
            string fallbackFolderName,
            bool normalizeMarkerFileToLower,
            HashSet<string> usedDirsInBatch,
            List<string> extractedTargetDirs,
            int fileIndex,
            int totalFiles,
            IProgress<ImportProgressReport> progress)
        {
            using var archive = ZipFile.OpenRead(fileInfo.SandboxFilePath);

            var validEntries = archive.Entries
                .Where(e => !string.IsNullOrEmpty(e.Name) && !IsMacOsMetadata(e.FullName))
                .Select(e => (Entry: e, NormalizedPath: NormalizeEntryPath(e.FullName)))
                .Where(x => !string.IsNullOrEmpty(x.NormalizedPath))
                .ToList();

            var unitRoots = validEntries
                .Where(x => string.Equals(x.Entry.Name, markerFileName, StringComparison.OrdinalIgnoreCase))
                .Select(x => GetNormalizedParentDirectory(x.NormalizedPath))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x.Length)
                .ToList();

            if (unitRoots.Count == 0)
            {
                Logger.LogError($"No '{markerFileName}' found in package: {fileInfo.OriginalFileName}");
                ReportFileProgress(progress, fileIndex, totalFiles, 1f, fileInfo.OriginalFileName);
                return;
            }

            var extractionPlan = new List<(ZipArchiveEntry Entry, string DestinationPath)>();

            foreach (var unitRoot in unitRoots)
            {
                var rawFolderName = string.IsNullOrEmpty(unitRoot)
                    ? Path.GetFileNameWithoutExtension(fileInfo.OriginalFileName)
                    : GetLeafSegment(unitRoot);

                var folderName = SanitizeDirectoryName(rawFolderName, fallbackFolderName);
                var targetDir = AllocateTargetDirectory(destinationRoot, folderName, usedDirsInBatch);

                Directory.CreateDirectory(targetDir);
                extractedTargetDirs.Add(targetDir);

                var targetDirFullPath = Path.GetFullPath(targetDir)
                                            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                        + Path.DirectorySeparatorChar;

                var prefix = string.IsNullOrEmpty(unitRoot) ? string.Empty : unitRoot + "/";

                foreach (var item in validEntries)
                {
                    var matchedRoot = FindBestMatchingRoot(item.NormalizedPath, unitRoots);
                    if (!string.Equals(matchedRoot, unitRoot, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var relativePath = prefix.Length > 0
                        ? item.NormalizedPath.Substring(prefix.Length)
                        : item.NormalizedPath;

                    if (string.IsNullOrEmpty(relativePath))
                        continue;

                    if (normalizeMarkerFileToLower &&
                        string.Equals(relativePath, markerFileName, StringComparison.OrdinalIgnoreCase))
                        relativePath = markerFileName.ToLowerInvariant();

                    var destPath = Path.GetFullPath(Path.Combine(targetDir, relativePath));
                    if (!destPath.StartsWith(targetDirFullPath, StringComparison.Ordinal))
                        continue;

                    extractionPlan.Add((item.Entry, destPath));
                }
            }

            if (extractionPlan.Count == 0)
            {
                ReportFileProgress(progress, fileIndex, totalFiles, 1f, fileInfo.OriginalFileName);
                return;
            }

            for (var i = 0; i < extractionPlan.Count; i++)
            {
                var (entry, destPath) = extractionPlan[i];
                var parentDir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(parentDir))
                    Directory.CreateDirectory(parentDir);

                entry.ExtractToFile(destPath, true);
                ReportFileProgress(progress, fileIndex, totalFiles, (float)(i + 1) / extractionPlan.Count,
                    fileInfo.OriginalFileName);
            }
        }

        private static string AllocateTargetDirectory(
            string destinationRoot,
            string folderName,
            HashSet<string> usedDirsInBatch)
        {
            var candidate = Path.Combine(destinationRoot, folderName);
            if (!Directory.Exists(candidate) && usedDirsInBatch.Add(candidate))
                return candidate;

            var dotIndex = folderName.LastIndexOf('.');
            var basePart = dotIndex > 0 ? folderName.Substring(0, dotIndex) : folderName;
            var tailPart = dotIndex > 0 ? folderName.Substring(dotIndex) : string.Empty;

            var suffix = 2;
            while (true)
            {
                var suffixedName = $"{basePart}_{suffix}{tailPart}";
                var numbered = Path.Combine(destinationRoot, suffixedName);
                if (!Directory.Exists(numbered) && usedDirsInBatch.Add(numbered))
                    return numbered;

                suffix++;
            }
        }

        private static string FindBestMatchingRoot(string normalizedPath, List<string> sortedUnitRoots)
        {
            string best = null;
            foreach (var root in sortedUnitRoots)
                if (root.Length == 0 ||
                    normalizedPath.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase))
                    best = root;

            return best;
        }

        private static string NormalizeEntryPath(string fullName)
        {
            return fullName.Replace('\\', '/').TrimStart('/');
        }

        private static string GetNormalizedParentDirectory(string normalizedPath)
        {
            var lastSlash = normalizedPath.LastIndexOf('/');
            return lastSlash < 0 ? string.Empty : normalizedPath.Substring(0, lastSlash);
        }

        private static string GetLeafSegment(string normalizedDirectory)
        {
            var lastSlash = normalizedDirectory.LastIndexOf('/');
            return lastSlash < 0 ? normalizedDirectory : normalizedDirectory.Substring(lastSlash + 1);
        }

        private static string SanitizeDirectoryName(string rawName, string fallback)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return fallback;

            var invalidChars = Path.GetInvalidFileNameChars();
            var chars = rawName.Trim().Select(c => invalidChars.Contains(c) ? '_' : c).ToArray();
            var sanitized = new string(chars).Trim(' ', '.');
            return string.IsNullOrWhiteSpace(sanitized) ? fallback : sanitized;
        }

        private static bool IsMacOsMetadata(string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
                return false;

            if (fullName.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase) ||
                fullName.StartsWith("__MACOSX\\", StringComparison.OrdinalIgnoreCase))
                return true;

            return Path.GetFileName(fullName).StartsWith("._", StringComparison.Ordinal);
        }

        private static void ReportFileProgress(
            IProgress<ImportProgressReport> progress,
            int fileIndex,
            int totalFiles,
            float currentFileProgress,
            string message)
        {
            if (progress == null || totalFiles <= 0)
                return;

            var overall = (fileIndex + Mathf.Clamp01(currentFileProgress)) / totalFiles;
            progress.Report(new ImportProgressReport
            {
                Percentage = overall,
                Message = message
            });
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
            }
        }

        public struct ImportProgressReport
        {
            public float Percentage;
            public string Message;
        }
    }
}
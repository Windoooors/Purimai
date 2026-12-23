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
        private const int MaxArchiveNestingDepth = 4;

        public static async Task<PackageImportResult> ImportBatchAsync(
            IReadOnlyList<ImportedFileInfo> files,
            IProgress<ImportProgressReport> progress = null)
        {
            if (files == null || files.Count == 0)
                return new PackageImportResult(Array.Empty<string>(), 0);

            return await ImportBatchToRootAsync(Application.persistentDataPath, files, progress);
        }

        internal static async Task<PackageImportResult> ImportBatchToRootAsync(
            string persistentDataPath,
            IReadOnlyList<ImportedFileInfo> files,
            IProgress<ImportProgressReport> progress = null)
        {
            if (files == null || files.Count == 0)
                return new PackageImportResult(Array.Empty<string>(), 0);

            var chartsRoot = Path.Combine(persistentDataPath, "Charts");
            var skinsRoot = Path.Combine(persistentDataPath, "Skins");
            var nestedTempRoot = Path.Combine(persistentDataPath, "Imports", $"_nested_{Guid.NewGuid():N}");

            return await Task.Run(() =>
            {
                Directory.CreateDirectory(chartsRoot);
                Directory.CreateDirectory(skinsRoot);

                var context = new ExtractionContext(chartsRoot, skinsRoot, nestedTempRoot, progress);

                try
                {
                    for (var fileIndex = 0; fileIndex < files.Count; fileIndex++)
                    {
                        var fileInfo = files[fileIndex];
                        var sliceStart = (float)fileIndex / files.Count;
                        var sliceEnd = (float)(fileIndex + 1) / files.Count;

                        try
                        {
                            if (IsSupportedPackageType(fileInfo.FileType))
                            {
                                ExtractPackageRecursive(
                                    fileInfo,
                                    context,
                                    0,
                                    sliceStart,
                                    sliceEnd);
                            }
                            else
                            {
                                Logger.LogError(
                                    $"Skipped unsupported or corrupted package: {fileInfo.OriginalFileName}");
                                context.Report(sliceEnd, fileInfo.OriginalFileName);
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.LogError(
                                $"Failed to import '{fileInfo.OriginalFileName}': {ex.Message}\nStack Trace: {ex.StackTrace}");
                            context.Report(sliceEnd, fileInfo.OriginalFileName);
                        }
                        finally
                        {
                            TryDeleteFile(fileInfo.SandboxFilePath);
                        }
                    }
                }
                finally
                {
                    TryDeleteDirectory(nestedTempRoot);
                }

                return new PackageImportResult(context.ImportedChartDirs, context.ImportedSkinCount);
            });
        }

        private static bool IsSupportedPackageType(ImportedFileType fileType)
        {
            return fileType is ImportedFileType.ChartPackage
                or ImportedFileType.SkinPackage
                or ImportedFileType.BundlePackage;
        }

        private static void ExtractPackageRecursive(
            ImportedFileInfo fileInfo,
            ExtractionContext context,
            int depth,
            float progressStart,
            float progressEnd)
        {
            if (depth > MaxArchiveNestingDepth)
            {
                Logger.LogError($"Exceeded max archive nesting depth ({MaxArchiveNestingDepth}): {fileInfo.OriginalFileName}");
                context.Report(progressEnd, fileInfo.OriginalFileName);
                return;
            }

            using var archive = ImportedFileClassifier.OpenZipWithEncodingFallback(fileInfo.SandboxFilePath);

            var validEntries = new List<NormalizedArchiveEntry>(archive.Entries.Count);
            foreach (var entry in archive.Entries)
            {
                if (ImportedFileClassifier.TryNormalizeFileEntryPath(entry.FullName, out var normalizedPath, out var fileName))
                    validEntries.Add(new NormalizedArchiveEntry(entry, normalizedPath, fileName));
            }

            var chartRootSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in validEntries)
            {
                if (string.Equals(item.FileName, "maidata.txt", StringComparison.OrdinalIgnoreCase))
                    chartRootSet.Add(GetNormalizedParentDirectory(item.NormalizedPath));
            }

            var chartRoots = chartRootSet.OrderBy(x => x.Length).ToList();

            var skinRootSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in validEntries)
            {
                if (!string.Equals(item.FileName, "metadata.json", StringComparison.OrdinalIgnoreCase))
                    continue;

                var parentDir = GetNormalizedParentDirectory(item.NormalizedPath);
                if (chartRootSet.Contains(parentDir))
                    continue;

                if (fileInfo.FileType == ImportedFileType.SkinPackage ||
                    ImportedFileClassifier.LooksLikePurimaiSkinMetadata(item.Entry))
                {
                    skinRootSet.Add(parentDir);
                }
            }

            var skinRoots = skinRootSet.OrderBy(x => x.Length).ToList();

            var allDirectUnitRoots = chartRoots
                .Concat(skinRoots)
                .OrderBy(x => x.Length)
                .ToList();

            var nestedPackages = depth < MaxArchiveNestingDepth
                ? validEntries
                    .Where(x => ImportedFileClassifier.IsNestedPackageFileName(x.FileName) &&
                                FindBestMatchingRoot(x.NormalizedPath, allDirectUnitRoots) == null)
                    .ToList()
                : new List<NormalizedArchiveEntry>();

            var totalUnits = chartRoots.Count + skinRoots.Count + nestedPackages.Count;
            if (totalUnits == 0)
            {
                Logger.LogError($"No valid chart, skin, or nested package found in: {fileInfo.OriginalFileName}");
                context.Report(progressEnd, fileInfo.OriginalFileName);
                return;
            }

            var unitIndex = 0;

            foreach (var chartRoot in chartRoots)
            {
                var (unitStart, unitEnd) = GetSliceRange(progressStart, progressEnd, unitIndex++, totalUnits);
                var extractedDir = ExtractDirectUnit(
                    fileInfo.OriginalFileName,
                    chartRoot,
                    "maidata.txt",
                    context.ChartsRoot,
                    "imported_chart",
                    false,
                    validEntries,
                    allDirectUnitRoots,
                    context,
                    unitStart,
                    unitEnd);

                if (!string.IsNullOrEmpty(extractedDir))
                    context.ImportedChartDirs.Add(extractedDir);
            }

            foreach (var skinRoot in skinRoots)
            {
                var (unitStart, unitEnd) = GetSliceRange(progressStart, progressEnd, unitIndex++, totalUnits);
                var extractedDir = ExtractDirectUnit(
                    fileInfo.OriginalFileName,
                    skinRoot,
                    "metadata.json",
                    context.SkinsRoot,
                    "imported_skin",
                    true,
                    validEntries,
                    allDirectUnitRoots,
                    context,
                    unitStart,
                    unitEnd);

                if (!string.IsNullOrEmpty(extractedDir))
                    context.ImportedSkinCount++;
            }

            foreach (var nestedEntry in nestedPackages)
            {
                var (unitStart, unitEnd) = GetSliceRange(progressStart, progressEnd, unitIndex++, totalUnits);
                ExtractNestedArchiveEntry(nestedEntry, context, depth + 1, unitStart, unitEnd);
            }
        }

        private static string ExtractDirectUnit(
            string packageOriginalFileName,
            string unitRoot,
            string markerFileName,
            string destinationRoot,
            string fallbackFolderName,
            bool normalizeMarkerFileToLower,
            List<NormalizedArchiveEntry> validEntries,
            List<string> allDirectUnitRoots,
            ExtractionContext context,
            float progressStart,
            float progressEnd)
        {
            var rawFolderName = string.IsNullOrEmpty(unitRoot)
                ? Path.GetFileNameWithoutExtension(packageOriginalFileName)
                : GetLeafSegment(unitRoot);

            var folderName = SanitizeDirectoryName(rawFolderName, fallbackFolderName);
            var targetDir = AllocateTargetDirectory(destinationRoot, folderName, context.UsedDirsInBatch);

            var targetDirFullPath = Path.GetFullPath(targetDir)
                                        .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                    + Path.DirectorySeparatorChar;

            var prefix = string.IsNullOrEmpty(unitRoot) ? string.Empty : unitRoot + "/";
            var extractionPlan = new List<(ZipArchiveEntry Entry, string DestinationPath)>();

            foreach (var item in validEntries)
            {
                var matchedRoot = FindBestMatchingRoot(item.NormalizedPath, allDirectUnitRoots);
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

            if (extractionPlan.Count == 0)
            {
                context.UsedDirsInBatch.Remove(targetDir);
                context.Report(progressEnd, packageOriginalFileName);
                return null;
            }

            Directory.CreateDirectory(targetDir);

            for (var i = 0; i < extractionPlan.Count; i++)
            {
                var (entry, destPath) = extractionPlan[i];
                var parentDir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(parentDir))
                    Directory.CreateDirectory(parentDir);

                entry.ExtractToFile(destPath, true);
                var fraction = (float)(i + 1) / extractionPlan.Count;
                context.Report(Lerp(progressStart, progressEnd, fraction), packageOriginalFileName);
            }

            return targetDir;
        }

        private static void ExtractNestedArchiveEntry(
            NormalizedArchiveEntry nestedEntry,
            ExtractionContext context,
            int nextDepth,
            float progressStart,
            float progressEnd)
        {
            Directory.CreateDirectory(context.NestedTempRoot);

            var ext = Path.GetExtension(nestedEntry.FileName);
            var tempNestedPath = Path.Combine(context.NestedTempRoot, $"{Guid.NewGuid():N}{ext}");
            var unpackMidProgress = Lerp(progressStart, progressEnd, 0.25f);

            try
            {
                nestedEntry.Entry.ExtractToFile(tempNestedPath, true);
                context.Report(unpackMidProgress, nestedEntry.FileName);

                var nestedInfo = ImportedFileClassifier.Classify(tempNestedPath, nestedEntry.FileName);
                if (!IsSupportedPackageType(nestedInfo.FileType))
                {
                    Logger.LogError($"Skipped unsupported nested file: {nestedEntry.FileName}");
                    context.Report(progressEnd, nestedEntry.FileName);
                    return;
                }

                ExtractPackageRecursive(
                    nestedInfo,
                    context,
                    nextDepth,
                    unpackMidProgress,
                    progressEnd);
            }
            catch (Exception ex)
            {
                Logger.LogError(
                    $"Failed to import nested package '{nestedEntry.FileName}': {ex.Message}\nStack Trace: {ex.StackTrace}");
                context.Report(progressEnd, nestedEntry.FileName);
            }
            finally
            {
                TryDeleteFile(tempNestedPath);
            }
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Math.Clamp(t, 0f, 1f);
        }

        private static (float Start, float End) GetSliceRange(float start, float end, int index, int count)
        {
            var span = end - start;
            return (start + span * index / count, start + span * (index + 1) / count);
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
            {
                if (root.Length == 0 ||
                    normalizedPath.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase))
                {
                    best = root;
                }
            }

            return best;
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

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                    Directory.Delete(path, true);
            }
            catch (Exception)
            {
            }
        }

        private readonly struct NormalizedArchiveEntry
        {
            public NormalizedArchiveEntry(ZipArchiveEntry entry, string normalizedPath, string fileName)
            {
                Entry = entry;
                NormalizedPath = normalizedPath;
                FileName = fileName;
            }

            public ZipArchiveEntry Entry { get; }
            public string NormalizedPath { get; }
            public string FileName { get; }
        }

        private sealed class ExtractionContext
        {
            private readonly IProgress<ImportProgressReport> _progress;

            public ExtractionContext(
                string chartsRoot,
                string skinsRoot,
                string nestedTempRoot,
                IProgress<ImportProgressReport> progress)
            {
                ChartsRoot = chartsRoot;
                SkinsRoot = skinsRoot;
                NestedTempRoot = nestedTempRoot;
                _progress = progress;
            }

            public string ChartsRoot { get; }
            public string SkinsRoot { get; }
            public string NestedTempRoot { get; }
            public List<string> ImportedChartDirs { get; } = new();
            public HashSet<string> UsedDirsInBatch { get; } = new(StringComparer.OrdinalIgnoreCase);
            public int ImportedSkinCount { get; set; }

            public void Report(float percentage, string message)
            {
                _progress?.Report(new ImportProgressReport
                {
                    Percentage = Math.Clamp(percentage, 0f, 1f),
                    Message = message
                });
            }
        }

        public struct ImportProgressReport
        {
            public float Percentage;
            public string Message;
        }
    }
}

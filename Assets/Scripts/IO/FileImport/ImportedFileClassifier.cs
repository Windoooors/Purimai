using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json.Linq;

namespace IO.FileImport
{
    public static class ImportedFileClassifier
    {
        public const string UtdAdx = "org.setchin.purimai.adx";
        public const string UtdPuriskin = "org.setchin.purimai.puriskin";
        public const string UtdZip = "general.zip-archive";
        public const string UtiZip = "public.zip-archive";
        public const string UtiPkwareZip = "com.pkware.zip-archive";

        public const string MimeAdx = "application/x-purimai-adx";
        public const string MimeAdxAlt = "application/x-adx";
        public const string MimeAdxVnd = "application/vnd.purimai.adx";

        public const string MimePuriskin = "application/x-purimai-skin";
        public const string MimePuriskinAlt = "application/x-puriskin";
        public const string MimePuriskinVnd = "application/vnd.purimai.puriskin";

        private const int GbkCodePage = 936;
        private const long MaxMetadataJsonBytes = 256 * 1024;

        private static readonly string[] SkinMetadataKeys =
        {
            "LoaderVersion",
            "DisplayNameEn",
            "DisplayNameZh",
            "Textures",
            "Effects",
            "SfxData",
            "HasJudgeCircleColor",
            "HoldColorRelatedHoldEffect"
        };

        public static ImportedFileInfo Classify(
            string sandboxFilePath,
            string originalFileName = null,
            string harmonyWantType = null,
            string sourceUri = null)
        {
            var effectiveName = !string.IsNullOrWhiteSpace(originalFileName)
                ? originalFileName
                : Path.GetFileName(sandboxFilePath ?? string.Empty);

            var ext = (Path.GetExtension(effectiveName) ?? string.Empty).ToLowerInvariant();
            var wantType = (harmonyWantType ?? string.Empty).Trim();

            var archiveSummary = InspectZipArchive(sandboxFilePath);

            if (ext == ".puriskin")
                return new ImportedFileInfo(
                    ImportedFileType.SkinPackage,
                    FileTypeMatchSource.FileExtension,
                    sandboxFilePath,
                    effectiveName,
                    ext,
                    wantType,
                    sourceUri,
                    archiveSummary.MaidataCount);

            if (ext == ".adx")
                return new ImportedFileInfo(
                    ImportedFileType.ChartPackage,
                    FileTypeMatchSource.FileExtension,
                    sandboxFilePath,
                    effectiveName,
                    ext,
                    wantType,
                    sourceUri,
                    archiveSummary.MaidataCount);

            if (IsPuriskinPlatformType(wantType))
                return new ImportedFileInfo(
                    ImportedFileType.SkinPackage,
                    FileTypeMatchSource.HarmonyWantType,
                    sandboxFilePath,
                    effectiveName,
                    ext,
                    wantType,
                    sourceUri,
                    archiveSummary.MaidataCount);

            if (IsAdxPlatformType(wantType))
                return new ImportedFileInfo(
                    ImportedFileType.ChartPackage,
                    FileTypeMatchSource.HarmonyWantType,
                    sandboxFilePath,
                    effectiveName,
                    ext,
                    wantType,
                    sourceUri,
                    archiveSummary.MaidataCount);

            if (archiveSummary.IsValidZip)
            {
                if (archiveSummary.NestedPackageCount > 0 ||
                    (archiveSummary.MaidataCount > 0 && archiveSummary.HasSkinMetadata))
                {
                    return new ImportedFileInfo(
                        ImportedFileType.BundlePackage,
                        FileTypeMatchSource.ArchiveContentInspection,
                        sandboxFilePath,
                        effectiveName,
                        ext,
                        wantType,
                        sourceUri,
                        archiveSummary.MaidataCount);
                }

                if (archiveSummary.MaidataCount > 0)
                    return new ImportedFileInfo(
                        ImportedFileType.ChartPackage,
                        FileTypeMatchSource.ArchiveContentInspection,
                        sandboxFilePath,
                        effectiveName,
                        ext,
                        wantType,
                        sourceUri,
                        archiveSummary.MaidataCount);

                if (archiveSummary.HasSkinMetadata)
                    return new ImportedFileInfo(
                        ImportedFileType.SkinPackage,
                        FileTypeMatchSource.ArchiveContentInspection,
                        sandboxFilePath,
                        effectiveName,
                        ext,
                        wantType,
                        sourceUri,
                        0);

                return new ImportedFileInfo(
                    ImportedFileType.GenericZipArchive,
                    FileTypeMatchSource.ArchiveContentInspection,
                    sandboxFilePath,
                    effectiveName,
                    ext,
                    wantType,
                    sourceUri,
                    0);
            }

            return new ImportedFileInfo(
                ImportedFileType.Unknown,
                FileTypeMatchSource.None,
                sandboxFilePath,
                effectiveName,
                ext,
                wantType,
                sourceUri,
                0);
        }

        internal static ZipArchive OpenZipWithEncodingFallback(string filePath)
        {
            var archive = ZipFile.OpenRead(filePath);
            var hasReplacementChar = false;

            foreach (var entry in archive.Entries)
            {
                if (!string.IsNullOrEmpty(entry.FullName) && entry.FullName.IndexOf('\uFFFD') >= 0)
                {
                    hasReplacementChar = true;
                    break;
                }
            }

            if (!hasReplacementChar)
                return archive;

            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                var gbk = Encoding.GetEncoding(GbkCodePage);
                archive.Dispose();
                return ZipFile.Open(filePath, ZipArchiveMode.Read, gbk);
            }
            catch (Exception)
            {
                return archive;
            }
        }

        internal static bool TryNormalizeFileEntryPath(string fullName, out string normalizedPath, out string fileName)
        {
            normalizedPath = string.Empty;
            fileName = string.Empty;

            if (string.IsNullOrEmpty(fullName))
                return false;

            var replaced = fullName.Replace('\\', '/');
            if (replaced.EndsWith("/", StringComparison.Ordinal))
                return false;

            normalizedPath = replaced.TrimStart('/');
            if (string.IsNullOrEmpty(normalizedPath) || IsMacOsMetadataPath(normalizedPath))
                return false;

            var lastSlash = normalizedPath.LastIndexOf('/');
            fileName = lastSlash < 0 ? normalizedPath : normalizedPath.Substring(lastSlash + 1);
            return !string.IsNullOrEmpty(fileName);
        }

        internal static bool IsNestedPackageFileName(string fileName)
        {
            var ext = Path.GetExtension(fileName);
            return EqualsIgnoreCase(ext, ".adx") ||
                   EqualsIgnoreCase(ext, ".puriskin") ||
                   EqualsIgnoreCase(ext, ".zip") ||
                   EqualsIgnoreCase(ext, ".purimai");
        }

        internal static bool LooksLikePurimaiSkinMetadata(ZipArchiveEntry entry)
        {
            if (entry.Length <= 0 || entry.Length > MaxMetadataJsonBytes)
                return false;

            try
            {
                using var stream = entry.Open();
                using var reader = new StreamReader(stream);
                var obj = JObject.Parse(reader.ReadToEnd());

                foreach (var key in SkinMetadataKeys)
                    if (obj.GetValue(key, StringComparison.OrdinalIgnoreCase) != null)
                        return true;

                return obj.GetValue("Data", StringComparison.OrdinalIgnoreCase) != null &&
                       obj.GetValue("Version", StringComparison.OrdinalIgnoreCase) != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static ArchiveInspectionResult InspectZipArchive(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return default;

            try
            {
                using var archive = OpenZipWithEncodingFallback(filePath);
                var maidataCount = 0;
                var nestedPackageCount = 0;
                var hasSkinMetadata = false;

                foreach (var entry in archive.Entries)
                {
                    if (!TryNormalizeFileEntryPath(entry.FullName, out _, out var fileName))
                        continue;

                    if (EqualsIgnoreCase(fileName, "maidata.txt"))
                    {
                        maidataCount++;
                        continue;
                    }

                    if (!hasSkinMetadata && EqualsIgnoreCase(fileName, "metadata.json"))
                    {
                        hasSkinMetadata = LooksLikePurimaiSkinMetadata(entry);
                        continue;
                    }

                    if (IsNestedPackageFileName(fileName))
                        nestedPackageCount++;
                }

                return new ArchiveInspectionResult
                {
                    IsValidZip = true,
                    MaidataCount = maidataCount,
                    NestedPackageCount = nestedPackageCount,
                    HasSkinMetadata = hasSkinMetadata
                };
            }
            catch (Exception)
            {
                return default;
            }
        }

        private static bool IsMacOsMetadataPath(string normalizedPath)
        {
            if (normalizedPath.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase))
                return true;

            var lastSlash = normalizedPath.LastIndexOf('/');
            var fileName = lastSlash < 0 ? normalizedPath : normalizedPath.Substring(lastSlash + 1);
            return fileName.StartsWith("._", StringComparison.Ordinal);
        }

        private static bool IsPuriskinPlatformType(string wantType)
        {
            return EqualsIgnoreCase(wantType, UtdPuriskin) ||
                   EqualsIgnoreCase(wantType, MimePuriskin) ||
                   EqualsIgnoreCase(wantType, MimePuriskinAlt) ||
                   EqualsIgnoreCase(wantType, MimePuriskinVnd);
        }

        private static bool IsAdxPlatformType(string wantType)
        {
            return EqualsIgnoreCase(wantType, UtdAdx) ||
                   EqualsIgnoreCase(wantType, MimeAdx) ||
                   EqualsIgnoreCase(wantType, MimeAdxAlt) ||
                   EqualsIgnoreCase(wantType, MimeAdxVnd);
        }

        private static bool EqualsIgnoreCase(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private struct ArchiveInspectionResult
        {
            public bool IsValidZip;
            public int MaidataCount;
            public int NestedPackageCount;
            public bool HasSkinMetadata;
        }
    }
}

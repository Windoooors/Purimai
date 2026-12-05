using System;
using System.IO;
using System.IO.Compression;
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

        private const long MaxMetadataJsonBytes = 256 * 1024;

        private static readonly string[] SkinMetadataKeys =
        {
            "LoaderVersion",
            "DisplayNameEn",
            "DisplayNameZh",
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

            // 1. Explicit custom extension match (.puriskin / .adx)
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

            // 2. Explicit platform UTD / UTI / MIME match (in case URI stripped or altered filename extension)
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

            // 3. Archive content inspection (e.g. .zip containing maidata.txt or skin metadata.json)
            if (archiveSummary.IsValidZip)
            {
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

        private static ArchiveInspectionResult InspectZipArchive(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return default;

            try
            {
                using var archive = ZipFile.OpenRead(filePath);
                var maidataCount = 0;
                var hasSkinMetadata = false;

                foreach (var entry in archive.Entries)
                {
                    // Skip directory entries and macOS resource fork metadata
                    if (string.IsNullOrEmpty(entry.Name) || IsMacOsMetadataEntry(entry.FullName))
                        continue;

                    if (EqualsIgnoreCase(entry.Name, "maidata.txt"))
                    {
                        maidataCount++;
                        continue;
                    }

                    if (!hasSkinMetadata && EqualsIgnoreCase(entry.Name, "metadata.json"))
                        hasSkinMetadata = LooksLikePurimaiSkinMetadata(entry);
                }

                return new ArchiveInspectionResult
                {
                    IsValidZip = true,
                    MaidataCount = maidataCount,
                    HasSkinMetadata = hasSkinMetadata
                };
            }
            catch (Exception)
            {
                return default;
            }
        }

        private static bool IsMacOsMetadataEntry(string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
                return false;

            if (fullName.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase) ||
                fullName.StartsWith("__MACOSX\\", StringComparison.OrdinalIgnoreCase))
                return true;

            var name = Path.GetFileName(fullName);
            return name.StartsWith("._", StringComparison.Ordinal);
        }

        private static bool LooksLikePurimaiSkinMetadata(ZipArchiveEntry entry)
        {
            if (entry.Length <= 0 || entry.Length > MaxMetadataJsonBytes)
                return false;

            try
            {
                using var stream = entry.Open();
                using var reader = new StreamReader(stream);
                var jsonText = reader.ReadToEnd();
                var obj = JObject.Parse(jsonText);

                foreach (var key in SkinMetadataKeys)
                    if (obj.GetValue(key, StringComparison.OrdinalIgnoreCase) != null)
                        return true;

                // Fallback: Data + Version combination used by ThemeDataDto
                return obj.GetValue("Data", StringComparison.OrdinalIgnoreCase) != null &&
                       obj.GetValue("Version", StringComparison.OrdinalIgnoreCase) != null;
            }
            catch (Exception)
            {
                return false;
            }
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
            public bool HasSkinMetadata;
        }
    }
}
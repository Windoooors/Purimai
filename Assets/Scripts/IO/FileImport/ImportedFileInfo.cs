namespace IO.FileImport
{
    public enum ImportedFileType
    {
        Unknown = 0,
        ChartPackage = 1,
        SkinPackage = 2,
        GenericZipArchive = 3,
        BundlePackage = 4
    }

    public enum FileTypeMatchSource
    {
        None = 0,
        FileExtension = 1,
        HarmonyWantType = 2,
        ArchiveContentInspection = 3
    }

    public sealed class ImportedFileInfo
    {
        public ImportedFileInfo(
            ImportedFileType fileType,
            FileTypeMatchSource matchSource,
            string sandboxFilePath,
            string originalFileName,
            string extension,
            string harmonyWantType,
            string sourceUri,
            int chartCountInArchive)
        {
            FileType = fileType;
            MatchSource = matchSource;
            SandboxFilePath = sandboxFilePath ?? string.Empty;
            OriginalFileName = originalFileName ?? string.Empty;
            Extension = extension ?? string.Empty;
            HarmonyWantType = harmonyWantType ?? string.Empty;
            SourceUri = sourceUri ?? string.Empty;
            ChartCountInArchive = chartCountInArchive;
        }

        public ImportedFileType FileType { get; }
        public FileTypeMatchSource MatchSource { get; }
        public string SandboxFilePath { get; }
        public string OriginalFileName { get; }
        public string Extension { get; }
        public string HarmonyWantType { get; }
        public string SourceUri { get; }
        public int ChartCountInArchive { get; }
        public bool IsMultiChartBundle => ChartCountInArchive > 1 || FileType == ImportedFileType.BundlePackage;

        public override string ToString()
        {
            return $"FileType={FileType} (via {MatchSource}), FileName={OriginalFileName}, " +
                   $"Ext={Extension}, WantType={HarmonyWantType}, Charts={ChartCountInArchive}, Path={SandboxFilePath}";
        }
    }
}

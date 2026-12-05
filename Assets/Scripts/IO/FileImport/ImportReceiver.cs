using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Game.Theming;
using Newtonsoft.Json;
using UI;
using UI.LevelSelection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
using Logger = Logging.Logger;

namespace IO.FileImport
{
    [Preserve]
    public class ImportReceiver : MonoBehaviour
    {
        public const string ReceiverGameObjectName = "ImportReceiver";

        private static ImportReceiver _instance;

        private bool _hasPendingCheck;
        private bool _isImporting;

        public static ImportReceiver Instance => _instance ??= FindAnyObjectByType<ImportReceiver>();

        public static event Action<ImportedFileInfo> OnExternalFileImported;

        private static string PendingImportsDirectory =>
            Path.Combine(Application.persistentDataPath, "PendingImports");

        private static string SandboxImportsDirectory =>
            Path.Combine(Application.persistentDataPath, "Imports");

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            gameObject.name = ReceiverGameObjectName;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            _hasPendingCheck = true;
        }

        private void Update()
        {
            if (!_hasPendingCheck || _isImporting)
                return;

            if (!CanImportAtLevelSelection())
                return;

            _hasPendingCheck = false;
            if (HasPendingImports())
                _ = ImportAtLevelSelectionAsync();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
                _hasPendingCheck = true;
        }

        [Preserve]
        public void OnFileReceived(string payloadJson)
        {
            _hasPendingCheck = true;
        }

        public static bool HasPendingImports()
        {
            if (!Directory.Exists(PendingImportsDirectory))
                return false;

            return Directory.GetFiles(PendingImportsDirectory, "*.json").Length > 0;
        }

        public static bool TryDequeuePendingFiles(out List<ImportedFileInfo> files)
        {
            files = null;

            if (!Directory.Exists(PendingImportsDirectory))
                return false;

            var recordPaths = Directory.GetFiles(PendingImportsDirectory, "*.json");
            if (recordPaths.Length == 0)
                return false;

            Array.Sort(recordPaths, StringComparer.Ordinal);
            var result = new List<ImportedFileInfo>(recordPaths.Length);

            foreach (var recordFilePath in recordPaths)
            {
                PendingImportRecord record;
                try
                {
                    var content = File.ReadAllText(recordFilePath);
                    File.Delete(recordFilePath);
                    record = JsonConvert.DeserializeObject<PendingImportRecord>(content);
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Failed to read pending import record '{recordFilePath}': {ex.Message}");
                    TryDeleteFile(recordFilePath);
                    continue;
                }

                if (record == null || string.IsNullOrWhiteSpace(record.SandboxFilePath))
                    continue;

                if (!File.Exists(record.SandboxFilePath))
                {
                    Logger.LogError($"Pending import file missing in sandbox: {record.SandboxFilePath}");
                    continue;
                }

                var fileInfo = ImportedFileClassifier.Classify(
                    record.SandboxFilePath,
                    record.OriginalFileName,
                    record.WantType,
                    record.SourceUri);

                Logger.LogInfo($"Queued external file for import: {fileInfo}");
                result.Add(fileInfo);
                OnExternalFileImported?.Invoke(fileInfo);
            }

            if (result.Count == 0)
                return false;

            files = result;
            return true;
        }

        public static void SimulateImportFromPath(string externalFilePath, string harmonyWantType = "")
        {
            if (string.IsNullOrWhiteSpace(externalFilePath) || !File.Exists(externalFilePath))
                throw new FileNotFoundException("External file not found.", externalFilePath);

            Directory.CreateDirectory(SandboxImportsDirectory);
            Directory.CreateDirectory(PendingImportsDirectory);

            var originalFileName = Path.GetFileName(externalFilePath);
            var destPath = Path.Combine(SandboxImportsDirectory, originalFileName);
            if (File.Exists(destPath))
            {
                var baseName = Path.GetFileNameWithoutExtension(originalFileName);
                var ext = Path.GetExtension(originalFileName);
                destPath = Path.Combine(
                    SandboxImportsDirectory,
                    $"{baseName}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}{ext}");
            }

            File.Copy(externalFilePath, destPath, true);

            var record = new PendingImportRecord
            {
                SandboxFilePath = destPath,
                OriginalFileName = originalFileName,
                SourceUri = externalFilePath,
                WantType = harmonyWantType ?? string.Empty
            };

            var recordPath = Path.Combine(
                PendingImportsDirectory,
                $"{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid():N}.json");

            File.WriteAllText(recordPath, JsonConvert.SerializeObject(record));

            if (Instance != null)
                Instance._hasPendingCheck = true;
        }

        private async Task ImportAtLevelSelectionAsync()
        {
            _isImporting = true;
            try
            {
                var ui = UIManager.Instance;
                ui.ShowPackageImportLoadingScreen();

                await Task.Delay(300);

                await ui.packageImportLoadingManager.Load(async result =>
                {
                    if (result.ImportedSkinCount > 0)
                    {
                        ThemeManager.Load();
                        if (ThemeApplier.Instance != null)
                            ThemeApplier.Instance.LoadTheme();

                        if (ui.themeUiManager != null)
                            ui.themeUiManager.RefreshList();
                    }

                    if (result.ImportedChartDirectories.Count > 0)
                    {
                        await MaidataManager.LoadDirectoriesAsync(result.ImportedChartDirectories);

                        if (ui.levelSelectionManager != null)
                            ui.levelSelectionManager.RefreshAfterImport();
                    }
                });
            }
            catch (Exception ex)
            {
                Logger.LogError($"Import failed: {ex.Message}\nStack Trace: {ex.StackTrace}");
            }
            finally
            {
                _isImporting = false;
                if (HasPendingImports())
                    _hasPendingCheck = true;
            }
        }

        private static bool CanImportAtLevelSelection()
        {
            var ui = UIManager.Instance;
            if (ui == null || ui.levelSelectionManager == null)
                return false;

            if (ui.titleScreenManager != null ||
                ui.pauseManager != null ||
                ui.resultManager != null ||
                ui.chartMetadataLoadingManager != null ||
                ui.packageImportLoadingManager != null)
                return false;

            if (LevelLoader.Instance != null && LevelLoader.Instance.IsEnteringLevel)
                return false;

            return SceneManager.GetActiveScene().name != "Game";
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
            }
        }

        [Preserve]
        [JsonObject]
        private sealed class PendingImportRecord
        {
            [JsonProperty("sandboxFilePath")]
            public string SandboxFilePath { get; set; }

            [JsonProperty("originalFileName")]
            public string OriginalFileName { get; set; }

            [JsonProperty("sourceUri")]
            public string SourceUri { get; set; }

            [JsonProperty("wantType")]
            public string WantType { get; set; }
        }
    }
}

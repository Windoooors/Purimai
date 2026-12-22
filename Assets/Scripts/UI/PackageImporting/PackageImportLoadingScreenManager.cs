using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using IO.FileImport;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace UI.PackageImporting
{
    public class PackageImportLoadingScreenManager : MonoBehaviour
    {
        private static PackageImportLoadingScreenManager _instance;
        public VisualTreeAsset loadingVisualTreeAsset;

        private VisualElement _loadingScreenRoot;

        public static PackageImportLoadingScreenManager Instance =>
            !_instance
#if UNITY_6000_5_OR_NEWER
                ? FindObjectsByType<PackageImportLoadingScreenManager>(FindObjectsInactive.Include)[^1]
#else
                ? FindObjectsByType<PackageImportLoadingScreenManager>(FindObjectsInactive.Include,
                    FindObjectsSortMode.None)[^1]
#endif
                : _instance;

        public Label ProgressLabel { get; private set; }

        private void Awake()
        {
            _instance = this;
            Initialize();
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(_instance, this))
                _instance = null;

            UIManager.Instance.RootElement?.Remove(_loadingScreenRoot);
        }

        private void Initialize()
        {
            var treeAsset = loadingVisualTreeAsset
                ? loadingVisualTreeAsset
                : Resources.Load<VisualTreeAsset>("UI/UXML/PackageImporting");

            _loadingScreenRoot = treeAsset.Instantiate();

            UIManager.Instance.RootElement.Add(_loadingScreenRoot);
            _loadingScreenRoot.BringToFront();

            _loadingScreenRoot.style.position = new StyleEnum<Position>(Position.Absolute);
            _loadingScreenRoot.style.top = 0;
            _loadingScreenRoot.style.left = 0;
            _loadingScreenRoot.style.bottom = 0;
            _loadingScreenRoot.style.right = 0;

            ProgressLabel = _loadingScreenRoot.Q<Label>("progress-label");

            var titleLabel = _loadingScreenRoot.Q<Label>("loading-label");
            var localizedTitle = new LocalizedString("UI.LevelSelection", "import_loading.message");
            titleLabel.text = localizedTitle.GetLocalizedString();

            _loadingScreenRoot.AddToClassList("background-hidden");

            StartCoroutine(ShowLoadingScreen());

            return;

            IEnumerator ShowLoadingScreen()
            {
                yield return new WaitForSeconds(0.1f);
                _loadingScreenRoot.AddToClassList("background-in-animation");
                _loadingScreenRoot.RemoveFromClassList("background-hidden");
                yield return new WaitForSeconds(0.2f);
            }
        }

        public async Task<PackageImportResult> Load(
            Func<PackageImportResult, Task> onBeforeHide = null,
            Action onLoadComplete = null)
        {
            var chartDirectories = new List<string>();
            var importedSkinCount = 0;

            var progress = new Progress<PackageImporter.ImportProgressReport>(report =>
            {
                if (ProgressLabel != null)
                    ProgressLabel.text = $"{report.Percentage * 100:0.00}%";
            });

            while (ImportReceiver.TryDequeuePendingFiles(out var pendingFiles))
            {
                var batchResult = await PackageImporter.ImportBatchAsync(pendingFiles, progress);
                foreach (var dir in batchResult.ImportedChartDirectories)
                    if (!chartDirectories.Contains(dir))
                        chartDirectories.Add(dir);

                importedSkinCount += batchResult.ImportedSkinCount;
            }

            if (ProgressLabel != null)
                ProgressLabel.text = "100.00%";

            var finalResult = new PackageImportResult(chartDirectories, importedSkinCount);

            if (onBeforeHide != null)
                await onBeforeHide(finalResult);

            var hideCompleted = new TaskCompletionSource<bool>();
            StartCoroutine(HideLoadingScreen(hideCompleted));
            await hideCompleted.Task;

            return finalResult;

            IEnumerator HideLoadingScreen(TaskCompletionSource<bool> completion)
            {
                yield return new WaitForSeconds(0.1f);
                _loadingScreenRoot.AddToClassList("background-in-animation");
                _loadingScreenRoot.AddToClassList("background-hidden");
                yield return new WaitForSeconds(0.2f);

                onLoadComplete?.Invoke();
                completion.TrySetResult(true);
                Destroy(gameObject);
            }
        }
    }
}
using System;
using System.Collections;
using System.IO;
using Game.Theming;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using Logger = Logging.Logger;

namespace UI.Theming
{
    public class ThemeUiListHelper : MonoBehaviour
    {
        public VisualTreeAsset themeSelectorTreeAsset;
        public VisualTreeAsset itemTreeAsset;

        public float itemHeight = 65;

        private ThemeData[] _items;

        protected void SetUpList(ListView listView, ThemeData[] items)
        {
            _items = items;
            listView.fixedItemHeight = itemHeight;

            var isZh = LocalizationSettings.SelectedLocale.Identifier.Code.StartsWith("zh");

            listView.makeItem += () =>
            {
                var element = itemTreeAsset.Instantiate();
                element.Q<Button>("delete-button").clicked += () => OnDeleteClicked(listView, element);
                return element;
            };

            listView.pickingMode = PickingMode.Ignore;

            listView.selectionType = SelectionType.None;

            var scrollView = listView.Q<ScrollView>();

            scrollView.verticalScrollerVisibility = ScrollerVisibility.Hidden;

            scrollView.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;

            listView.bindItem += (element, i) =>
            {
                CleanupItemUserData(element);

                var userData = new ItemUserData();

                var itemData = _items[i];
                userData.ItemData = itemData;

                var elementRoot = element.Q<VisualElement>("settings-item");

                var displayName = isZh ? itemData.themeDataDto.DisplayNameZh : itemData.themeDataDto.DisplayNameEn;
                elementRoot.Q<Label>("item-title").text = displayName;
                elementRoot.Q<Label>("item-name-watermark").text = displayName;

                var description = isZh ? itemData.themeDataDto.DescriptionZh : itemData.themeDataDto.DescriptionEn;
                elementRoot.Q<Label>("item-description").text = description;

                var isDefaultTheme = itemData == ThemeManager.DefaultTheme || itemData.InStreamingAssets;
                elementRoot.Q<Button>("delete-button").SetEnabled(!isDefaultTheme);

                VisualElement valuePanel = themeSelectorTreeAsset.Instantiate();

                elementRoot.Add(valuePanel);
                userData.ThemeManipulator = new ThemeSelectorManipulator(itemData);
                valuePanel.Q("theme-selector").AddManipulator(userData.ThemeManipulator);

                userData.ThemeSelector = valuePanel;

                element.userData = userData;
            };

            listView.unbindItem += (element, _) =>
            {
                CleanupItemUserData(element);
            };

            listView.itemsSource = _items;
        }

        protected void UpdateListItems(ListView listView, ThemeData[] items)
        {
            _items = items;
            listView.itemsSource = _items;
            listView.Rebuild();
            ThemeSelectorManipulator.NotifyUpdate();
        }

        private void OnDeleteClicked(ListView listView, VisualElement element)
        {
            if (element?.userData is not ItemUserData userData || userData.ItemData == null)
                return;

            var targetTheme = userData.ItemData;
            if (targetTheme == ThemeManager.DefaultTheme || targetTheme.InStreamingAssets)
                return;

            if (targetTheme.AppliedModules != 0 && ThemeManager.DefaultTheme != null)
            {
                ThemeManager.DefaultTheme.AppliedModules |= targetTheme.AppliedModules;
                targetTheme.AppliedModules = 0;
            }

            ThemeManager.SkinDataList.Remove(targetTheme);

            if (!string.IsNullOrEmpty(targetTheme.Path) && Directory.Exists(targetTheme.Path))
            {
                try
                {
                    Directory.Delete(targetTheme.Path, true);
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Failed to delete skin directory '{targetTheme.Path}': {ex.Message}");
                }
            }

            UpdateListItems(listView, ThemeManager.SkinDataList.ToArray());
        }

        private static void CleanupItemUserData(VisualElement element)
        {
            if (element?.userData is not ItemUserData userData)
                return;

            if (userData.ThemeSelector != null)
            {
                if (userData.ThemeManipulator != null)
                {
                    userData.ThemeSelector.Q("theme-selector")
                        ?.RemoveManipulator(userData.ThemeManipulator);
                }

                var elementRoot = element.Q<VisualElement>("settings-item");
                if (elementRoot != null && userData.ThemeSelector.parent == elementRoot)
                    elementRoot.Remove(userData.ThemeSelector);
            }

            element.userData = null;
        }

        private class ItemUserData
        {
            public ThemeData ItemData;
            public Manipulator ThemeManipulator;
            public VisualElement ThemeSelector;
        }
    }

    public class ThemeUiManager : ThemeUiListHelper
    {
        private static ThemeUiManager _instance;

        public VisualTreeAsset themeSelectorPanelTreeAsset;

        private VisualElement _root;
        private VisualElement _themeSelectorPanelTree;
        private ListView _listView;

        public static ThemeUiManager Instance => _instance ??= FindAnyObjectByType<ThemeUiManager>();

        private void Awake()
        {
            Initialize();
        }

        private void OnDestroy()
        {
            UIManager.Instance.RootElement?.Remove(_themeSelectorPanelTree);
        }

        private void Initialize()
        {
            _root = UIManager.Instance.RootElement;

            _themeSelectorPanelTree = themeSelectorPanelTreeAsset.Instantiate();

            _themeSelectorPanelTree.style.position = Position.Absolute;
            _themeSelectorPanelTree.style.left = 0;
            _themeSelectorPanelTree.style.right = 0;
            _themeSelectorPanelTree.style.top = 0;
            _themeSelectorPanelTree.style.bottom = 0;

            _root.Add(_themeSelectorPanelTree);

            var titleLabel = _themeSelectorPanelTree.Q<Label>("function-title-label");
            var functionTitleLocalizedString = new LocalizedString("UI.LevelSelection", "theme.title");

            titleLabel.text = functionTitleLocalizedString.GetLocalizedString();

            var clickablePanel = _themeSelectorPanelTree.Q("transparent-panel").Q("clickable-panel");

            clickablePanel.RegisterCallback<PointerUpEvent>(_ => { ClosePanel(); });

            _listView = _themeSelectorPanelTree.Q<ListView>();

            SetUpList(_listView, ThemeManager.SkinDataList.ToArray());

            StartCoroutine(Show());
        }

        public void RefreshList()
        {
            if (_listView != null)
                UpdateListItems(_listView, ThemeManager.SkinDataList.ToArray());
        }

        private IEnumerator Show()
        {
            yield return new WaitForSeconds(0.1f);
            _themeSelectorPanelTree.style.display = DisplayStyle.Flex;
            _themeSelectorPanelTree.AddToClassList("shown");
        }

        private void DestroySelf()
        {
            Destroy(gameObject);
        }

        private void ClosePanel()
        {
            _themeSelectorPanelTree.RemoveFromClassList("shown");
            _themeSelectorPanelTree.AddToClassList("hidden");

            StartCoroutine(ClosePanelRoutine());

            return;

            IEnumerator ClosePanelRoutine()
            {
                yield return new WaitForSeconds(0.5f);

                ThemeApplier.Instance.LoadTheme();

                DestroySelf();
            }
        }
    }
}

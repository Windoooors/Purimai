using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.LevelSelection
{
    public class CategoryListManager : MonoBehaviour
    {
        private const int VirtualCount = 70000;

        private static CategoryListManager _instance;

        public VisualTreeAsset itemTemplate;

        public EventHandler<ChangeCategoryEventArgs> OnCategoryTendsToChange;
        private ListView _categoryList;

        private VisualElement _categoryPanel;
        private VisualElement _controlPanel;
        private CategoryData[] _data;
        private UQueryState<TemplateContainer> _itemContainersQuery;
        private bool _itemContainersQueryInitialized;

        private int _lastSelectedIndex;

        private CategoryData[] _rawData;
        private ScrollView _scrollView;
        private SnapScrollManipulator _snapManipulator;

        public static CategoryListManager Instance =>
            !_instance
                ? FindObjectsByType<CategoryListManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)[^1]
                : _instance;

        private void Awake()
        {
            _instance = this;

            LevelLoader.Instance.PlayerPrefsSavingProcedure += () =>
            {
                var index = _categoryList.selectedIndex % _rawData.Length;

                PlayerPrefs.SetInt("CategoryListIndex", index);
            };
        }

        private void Update()
        {
            SetStyle();
        }

        private void OnDestroy()
        {
            _scrollView.RemoveManipulator(_snapManipulator);
        }

        private void OnApplicationQuit()
        {
            var index = _categoryList.selectedIndex % _rawData.Length;

            PlayerPrefs.SetInt("CategoryListIndex", index);
        }

        public void Initialize()
        {
            _controlPanel = LevelSelectionManager.Instance.LevelSelectionTree.Q<VisualElement>("control-panel");

            _categoryPanel = _controlPanel.Q<VisualElement>("category-panel");

            _categoryList = _categoryPanel.Q<ListView>("category-list");
            _itemContainersQuery = _categoryList.Query<TemplateContainer>().Build();
            _itemContainersQueryInitialized = true;

            _scrollView = _categoryList.Q<ScrollView>();

            _categoryList.fixedItemHeight = 44;

            _categoryList.makeItem = () =>
            {
                var element = itemTemplate.Instantiate();
                element.userData = new CategoryItemUserData
                {
                    NameLabel = element.Q<VisualElement>("category-item").Q<Label>("category-name-label")
                };
                return element;
            };
            _categoryList.bindItem = (element, index) =>
            {
                var userData = (CategoryItemUserData)element.userData;
                userData.NameLabel.text = _data[index].CategoryNameEntryString;
                userData.LastRelativeY = float.NaN;

                SetSingleItemStyle(element);
                element.style.display = DisplayStyle.Flex;
            };

            _categoryList.unbindItem = (element, _) =>
            {
                if (element.userData is CategoryItemUserData userData)
                {
                    userData.NameLabel.text = "";
                    userData.LastRelativeY = float.NaN;
                }

                element.style.display = DisplayStyle.None;
            };

            _scrollView.verticalScroller.valueChanged += _ => { SetStyle(); };

            _snapManipulator = new SnapScrollManipulator(44, 162);

            _snapManipulator.OnSnapToItem += (sender, args) =>
            {
                if (args.IsByHand) ChangeCategoryActively(args.TargetIndex);

                _categoryList.selectedIndex = args.TargetIndex;
            };

            _scrollView.AddManipulator(_snapManipulator);
        }

        private void ChangeCategoryActively(int index)
        {
            if (_rawData == null)
                return;

            var targetIndex = index % _rawData.Length;

            var e = new ChangeCategoryEventArgs
            {
                TargetItem = _rawData[targetIndex].FirstItem,
                Direction = index > _lastSelectedIndex ? 1 : -1
            };

            _lastSelectedIndex = index;

            OnCategoryTendsToChange?.Invoke(this, e);
        }

        public void ChangeCategoryPassively(CategoryData target, bool animated = true)
        {
            var targetRawIndex = _rawData.ToList().IndexOf(target);

            _snapManipulator.SnapToNearest(0, targetRawIndex, _categoryList.selectedIndex, _rawData.Length, _scrollView,
                out var targetIndex, false, animated);
            _categoryList.selectedIndex = targetIndex;
        }

        public void ChangeData(CategoryData[] categories)
        {
            _rawData = categories;

            var dataList = new List<CategoryData>();

            if (_rawData.Length > 0)
                while (dataList.Count < VirtualCount)
                    dataList.AddRange(_rawData);

            _data = dataList.ToArray();

            _categoryList.itemsSource = _data;

            _snapManipulator.SnapToItem(VirtualCount / 2, _scrollView, false, true, false);

            _lastSelectedIndex = _categoryList.selectedIndex;
        }

        private void SetStyle()
        {
            if (!_itemContainersQueryInitialized)
                return;

            foreach (var item in _itemContainersQuery)
                SetSingleItemStyle(item);
        }

        private void SetSingleItemStyle(VisualElement item)
        {
            var relativeY = item.layout.y - _scrollView.verticalScroller.value;
            if (item.userData is CategoryItemUserData userData)
            {
                if (relativeY.Equals(userData.LastRelativeY))
                    return;

                userData.LastRelativeY = relativeY;
            }

            var distance = Mathf.Abs(relativeY - 162);
            item.style.opacity = Mathf.Clamp01(1 - distance / 115);
        }

        private sealed class CategoryItemUserData
        {
            public float LastRelativeY = float.NaN;
            public Label NameLabel;
        }

        public class ChangeCategoryEventArgs : EventArgs
        {
            public int Direction;
            public LevelListItemData TargetItem;
        }
    }
}
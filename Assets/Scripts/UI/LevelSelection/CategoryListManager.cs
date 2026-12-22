using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.LevelSelection
{
    public class CategoryListManager : MonoBehaviour
    {
        private const int VirtualCount = 70000;
        private const int RecenterThreshold = VirtualCount / 10;

        private static CategoryListManager _instance;

        public VisualTreeAsset itemTemplate;

        private ListView _categoryList;

        private VisualElement _categoryPanel;
        private VisualElement _controlPanel;
        private CategoryData[] _data;
        private UQueryState<TemplateContainer> _itemContainersQuery;
        private bool _itemContainersQueryInitialized;

        private CategoryData[] _rawData;
        private ScrollView _scrollView;

        public SnapScrollManipulator SnapManipulator { get; private set; }


        public CategoryData TargetCategory => GetCategoryAt(SnapManipulator?.ReferenceIndex ?? -1);

        public static CategoryListManager Instance =>
            !_instance
                ? FindAnyObjectByType<CategoryListManager>(FindObjectsInactive.Include)
                : _instance;

        private void Awake()
        {
            _instance = this;

            LevelLoader.Instance.PlayerPrefsSavingProcedure += SaveCategoryIndex;
        }

        private void Update()
        {
            SetStyle();
        }

        private void OnDestroy()
        {
            _scrollView.RemoveManipulator(SnapManipulator);
        }

        private void OnApplicationQuit()
        {
            SaveCategoryIndex();
        }

        private void SaveCategoryIndex()
        {
            if (_rawData == null || _rawData.Length == 0 || _categoryList == null || _categoryList.selectedIndex < 0)
                return;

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
                element.AddManipulator(new Clickable(() => OnItemClicked(element)));
                return element;
            };
            _categoryList.bindItem = (element, index) =>
            {
                var userData = (CategoryItemUserData)element.userData;
                userData.NameLabel.text = _data[index].CategoryNameEntryString;
                userData.LastRelativeY = float.NaN;
                userData.Index = index;

                SetSingleItemStyle(element);
                element.style.display = DisplayStyle.Flex;
            };

            _categoryList.unbindItem = (element, _) =>
            {
                if (element.userData is CategoryItemUserData userData)
                {
                    userData.NameLabel.text = "";
                    userData.LastRelativeY = float.NaN;
                    userData.Index = -1;
                }

                element.style.display = DisplayStyle.None;
            };

            _scrollView.verticalScroller.valueChanged += _ => { SetStyle(); };

            SnapManipulator = new SnapScrollManipulator(44, 162);

            // Only keeps the selection in sync; cross-list synchronization happens live in LevelSelectionManager.
            SnapManipulator.OnSnapToItem += (_, args) => _categoryList.selectedIndex = args.TargetIndex;

            _scrollView.AddManipulator(SnapManipulator);
        }

        private void OnItemClicked(VisualElement element)
        {
            if (element?.userData is not CategoryItemUserData { Index: >= 0 } userData)
                return;

            SnapManipulator.UserSnapToItem(userData.Index);
        }


        public void RecenterIfNeeded()
        {
            if (_rawData == null || _rawData.Length == 0)
                return;

            var index = SnapManipulator.CenteredIndex;
            if (Math.Abs(index - VirtualCount / 2) <= RecenterThreshold)
                return;

            var rawCount = _rawData.Length;
            var targetIndex = SnapScrollManipulator.FindNearestIndex(VirtualCount / 2,
                (index % rawCount + rawCount) % rawCount, rawCount, 0);

            SnapManipulator.SnapToItem(targetIndex, false);
            _categoryList.selectedIndex = targetIndex;
        }

        public CategoryData GetCategoryAt(int index)
        {
            if (_data == null || index < 0 || index >= _data.Length)
                return null;

            return _data[index];
        }


        public int ResolveIndexFor(CategoryData category, int fromIndex)
        {
            if (_rawData == null || _rawData.Length == 0 || category == null)
                return fromIndex;

            var rawIndex = Array.IndexOf(_rawData, category);

            return rawIndex < 0
                ? fromIndex
                : SnapScrollManipulator.FindNearestIndex(fromIndex, rawIndex, _rawData.Length, 0);
        }

        public void FollowCategory(CategoryData target, int direction, bool animated = true)
        {
            if (_rawData == null || _rawData.Length == 0 || target == null)
                return;

            var targetRawIndex = Array.IndexOf(_rawData, target);
            if (targetRawIndex < 0)
                return;

            _categoryList.selectedIndex =
                SnapManipulator.SnapToNearest(direction, targetRawIndex, _rawData.Length, animated);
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
            _categoryList.RefreshItems();

            if (_data.Length == 0)
            {
                _categoryList.selectedIndex = -1;
                return;
            }

            SnapManipulator.SnapToItem(VirtualCount / 2, false);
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
            public int Index = -1;
            public float LastRelativeY = float.NaN;
            public Label NameLabel;
        }
    }
}
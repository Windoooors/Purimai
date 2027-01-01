using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Game;
using LitMotion;
using UI.ChartMetadataLoading;
using UI.Settings;
using UI.Settings.Managers;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using Logger = Logging.Logger;

namespace UI.LevelSelection
{
    public class LevelSelectionManager : MonoBehaviour
    {
        public enum SortingRules
        {
            Alphabet,
            Difficulty,
            Undefined
        }

        private const float ItemHeight = 126;
        private const int VirtualCount = 100000;


        private const int RecenterThreshold = VirtualCount / 10;


        private const float CategoryFastScrollVelocity = 50f;


        private const float SongFastFollowVelocity = 50f;


        private const float CoverResumeDelay = 0.15f;


        private const int MaxTextureUploadsPerFrame = 2;

        private static LevelSelectionManager _instance;

        public SortingRules groupByRule = SortingRules.Undefined;

        public VisualTreeAsset itemTemplate;

        public VisualTreeAsset levelSelectionTreeAsset;

        public LevelLoader levelLoader;

        public bool songPreviewing = true;

        private Texture2D _appliedLargeCoverTexture;
        private VisualElement _confirmEntryBackground;
        private LevelListItemData[] _data;
        private UQueryState<TemplateContainer> _itemContainersQuery;
        private bool _itemContainersQueryInitialized;
        private VisualElement _largeSongCover;

        private Maidata _lastPreviewedMaidata;

        private ListView _listView;
        private Button _modsButton;
        private LevelListItemData[] _rawData;
        private Button _refreshButton;
        private ScoreContentPanel _scoreContentPanel;
        private ScrollView _scrollView;
        private TextField _searchField;
        private LocalizedString _searchHintLocalizedString;
        private string _searchQuery = string.Empty;
        private Button _settingsButton;

        private SnapScrollManipulator _snapManipulator;
        private bool _songPlaying;

        private Button _sortButton;


        private SyncList _syncAuthority = SyncList.Songs;

        private bool _syncSuppressed;
        private Button _themesButton;
        private Button _titleButton;
        public AudioHandlerBase AudioHandler { get; set; }

        public VisualElement LevelSelectionTree { get; set; }

        public int ItemCount => _rawData.Length;

        public static LevelSelectionManager Instance => _instance ??= FindAnyObjectByType<LevelSelectionManager>();

        private void Awake()
        {
            LevelSelectionTree = levelSelectionTreeAsset.Instantiate();

            LevelSelectionTree.style.position = Position.Absolute;
            LevelSelectionTree.style.left = 0;
            LevelSelectionTree.style.top = 0;
            LevelSelectionTree.style.bottom = 0;
            LevelSelectionTree.style.right = 0;

            UIManager.Instance.RootElement.Add(LevelSelectionTree);

            _instance = this;

            levelLoader.PlayerPrefsSavingProcedure += SaveLevelListIndex;

            Initialize();
        }

        private void Update()
        {
            _textureUploadBudget = MaxTextureUploadsPerFrame;

            UpdateCoverLoadingSuspension();
            RecenterListsIfNeeded();

            SetStyle();

            if (_data == null || _listView.selectedIndex >= _data.Length || _listView.selectedIndex < 0)
                return;

            var selectedPair = _data[_listView.selectedIndex].MaidataReferenceCountPair;
            var maidata = selectedPair.Maidata;

            if (maidata.CoverDataLoaded && _largeSongCover != null && maidata.SongCoverDecodedImage != null &&
                (maidata.SongCoverDecodedImage.HasTexture || TryConsumeTextureUpload()))
            {
                var largeTex = maidata.SongCoverDecodedImage.GetTexture2D();
                if (!ReferenceEquals(_appliedLargeCoverTexture, largeTex))
                {
                    _largeSongCover.style.backgroundImage = largeTex;
                    _appliedLargeCoverTexture = largeTex;
                }
            }

            foreach (var pair in MaidataManager.MaidataList)
                if (!pair.Referenced && pair != selectedPair && pair.Maidata.CoverDataLoaded)
                    pair.Maidata.UnloadSongCover();

            if (maidata.SongLoaded && !_songPlaying && songPreviewing)
            {
                _songPlaying = true;

                ChangeVolume();

                maidata.SongAudioHandler.PlayOneShot();

                AudioHandler = maidata.SongAudioHandler;
            }

            if (_songPlaying && maidata.SongAudioHandler?.IsPlaying == false && songPreviewing)
            {
                ChangeVolume();

                maidata.SongAudioHandler.PlayOneShot();

                AudioHandler = maidata.SongAudioHandler;
            }
        }

        private void OnDestroy()
        {
            ExitConfirmEntry();
            if (levelLoader != null)
                levelLoader.PlayerPrefsSavingProcedure -= SaveLevelListIndex;
            _searchField?.UnregisterValueChangedCallback(OnSearchQueryCommitted);
            _searchHintLocalizedString?.Clear();
            SettingsManager.OnSettingsChanged -= InitializeGroupingRule;
            SettingsManager.OnSettingsChanged -= ChangeVolume;

            _scrollView.RemoveManipulator(_snapManipulator);
            UIManager.Instance.RootElement?.Remove(LevelSelectionTree);
        }

        private void OnApplicationQuit()
        {
            SaveLevelListIndex();
        }

        private void SaveLevelListIndex()
        {
            if (_rawData == null || _rawData.Length == 0 || _listView == null ||
                !IsValidSongIndex(_listView.selectedIndex))
                return;

            var index = ResolveUnfilteredRawIndex(_listView.selectedIndex);
            if (index >= 0)
                PlayerPrefs.SetInt("LevelListIndex", index);
        }

        private int ResolveUnfilteredRawIndex(int listIndex)
        {
            if (string.IsNullOrWhiteSpace(_searchQuery))
                return listIndex % _rawData.Length;

            var selected = _data[listIndex];
            var unfilteredItems = MaidataManager.GetLevelListItemData(groupByRule).Item1;

            return Array.FindIndex(unfilteredItems, item =>
                item.MaidataReferenceCountPair.Maidata == selected.MaidataReferenceCountPair.Maidata &&
                (groupByRule != SortingRules.Difficulty || item.DifficultyIndex == selected.DifficultyIndex));
        }

        public void StopSongPreview(Maidata enteringMaidata = null)
        {
            songPreviewing = false;
            _songPlaying = false;

            AudioHandler?.Stop();
            AudioHandler = null;

            if (_lastPreviewedMaidata == null)
                return;

            _lastPreviewedMaidata.SongAudioHandler?.Stop();
            if (_lastPreviewedMaidata != enteringMaidata)
                _lastPreviewedMaidata.UnloadSong();

            _lastPreviewedMaidata = null;
        }

        private void ChangeVolume()
        {
            var volume = SettingsPool.GetValue("volume.song") / 10f;

            if (_lastPreviewedMaidata?.SongAudioHandler != null)
                _lastPreviewedMaidata.SongAudioHandler.Volume = volume;
        }

        private void ChangeDifficultyInNumericalView(object sender, ScoreContentPanel.DifficultyChangeEventArgs e)
        {
            if (groupByRule != SortingRules.Difficulty || !IsValidSongIndex(_listView.selectedIndex))
                return;

            var currentMaidata = _data[_listView.selectedIndex].MaidataReferenceCountPair.Maidata;

            var targetChart = currentMaidata.Charts[e.TargetChartIndex];

            var targetDifficultyIndex = targetChart.DifficultyIndex;

            var rawDataList = _rawData.ToList();

            var targetItem = rawDataList.Find(x =>
                x.DifficultyIndex == targetDifficultyIndex && x.MaidataReferenceCountPair.Maidata == currentMaidata);

            var targetItemIndex = rawDataList.IndexOf(targetItem);

            if (targetItemIndex < 0)
                return;

            // e.Direction is the chart order (Basic -> Re:Master), NOT the order in the level-sorted list, so it must
            // not be used to search the list: doing so wraps a whole cycle whenever the two orders disagree, and
            // repeated clicks walk the list towards its ends. The jump is instant anyway, so just take the nearest.
            var previousIndex = _snapManipulator.ReferenceIndex;
            var previousCategory = IsValidSongIndex(previousIndex) ? _data[previousIndex].Category : null;

            var targetIndex = _snapManipulator.SnapToNearest(0, targetItemIndex, rawDataList.Count, false);

            TakeSyncAuthority(SyncList.Songs);

            var categoryManager = CategoryListManager.Instance;
            var targetCategory = _data[targetIndex].Category;
            if (targetCategory != categoryManager.TargetCategory)
                categoryManager.FollowCategory(targetCategory,
                    previousCategory == categoryManager.TargetCategory ? Math.Sign(targetIndex - previousIndex) : 0);
        }

        #region Infinite list recentering

        private void RecenterListsIfNeeded()
        {
            if (_data == null || _rawData == null || _rawData.Length == 0 || _snapManipulator == null ||
                _snapManipulator.IsLocked)
                return;

            var categoryManager = CategoryListManager.Instance;
            var categorySnap = categoryManager.SnapManipulator;

            if (categorySnap == null || !_snapManipulator.IsSettled || !categorySnap.IsSettled)
                return;

            var songIndex = _snapManipulator.CenteredIndex;

            if (Math.Abs(songIndex - VirtualCount / 2) > RecenterThreshold && IsValidSongIndex(songIndex))
            {
                var rawCount = _rawData.Length;
                var rawIndex = (songIndex % rawCount + rawCount) % rawCount;
                var targetIndex = SnapScrollManipulator.FindNearestIndex(VirtualCount / 2, rawIndex, rawCount, 0);

                Logger.LogInfo($"Recentering level list: {songIndex} -> {targetIndex}");

                _syncSuppressed = true;
                try
                {
                    _snapManipulator.SnapToItem(targetIndex, false);
                    _listView.selectedIndex = targetIndex;
                }
                finally
                {
                    _syncSuppressed = false;
                }
            }

            categoryManager.RecenterIfNeeded();
        }

        #endregion

        private void Initialize()
        {
            ScreenOrientationManager.Instance.DisablePortrait();

            var root = LevelSelectionTree;
            _listView = root.Q<VisualElement>("list-parent").Q<ListView>("list");
            _itemContainersQuery = _listView.Query<TemplateContainer>().Build();
            _itemContainersQueryInitialized = true;

            _scrollView = _listView.Q<ScrollView>();

            _scoreContentPanel = root.Q<ScoreContentPanel>();

            _scoreContentPanel.OnDifficultyTendsToChange += ChangeDifficultyInNumericalView;

            _listView.fixedItemHeight = ItemHeight;

            _listView.makeItem = () =>
            {
                var element = itemTemplate.Instantiate();
                var deleteButton = element.Q<Button>("delete-button");
                deleteButton.BringToFront();
                deleteButton.clicked += () => OnDeleteClicked(element);

                var coverButton = element.Q<Button>("cover-button");
                coverButton.clicked += () => OnItemClicked(element);

                var songItem = element.Q<VisualElement>("song-item");
                var informationElement = songItem.Q<VisualElement>("information");

                element.userData = new LevelItemUserData
                {
                    SongTitleWatermark = songItem.Q<Label>("song-title-watermark"),
                    SongTitleLabel = informationElement.Q<Label>("song-title"),
                    ArtistLabel = informationElement.Q<Label>("song-artist"),
                    BpmLabel = informationElement.Q<Label>("song-bpm"),
                    SongCover = songItem.Q<VisualElement>("song-cover"),
                    CoverButton = coverButton
                };

                return element;
            };

            _listView.bindItem = (element, index) =>
            {
                var userData = (LevelItemUserData)element.userData;
                var maidata = _data[index].MaidataReferenceCountPair;

                userData.SongTitleLabel.text = maidata.Maidata.Title;
                userData.SongTitleWatermark.text = maidata.Maidata.Title;
                userData.ArtistLabel.text = maidata.Maidata.Artist;
                userData.BpmLabel.text = maidata.Maidata.Bpm.ToString("", CultureInfo.InvariantCulture);

                userData.Index = index;
                userData.LastRelativeY = float.NaN;
                userData.AppliedCoverTexture = null;
                userData.SongCover.style.backgroundImage = null;

                if (!maidata.Maidata.CoverDataLoaded)
                    RequestCoverLoad(userData, index);

                SetSingleItemStyle(element);
                element.style.visibility = Visibility.Visible;

                element.RemoveFromClassList("enable-transition");
                element.RemoveFromClassList("show-cover");

                userData.CoverButton.SetEnabled(!LevelSelectionTree.ClassListContains("confirm-entry"));
            };

            _listView.unbindItem = (element, index) =>
            {
                if (_data != null && index >= 0 && index < _data.Length)
                    _data[index].MaidataReferenceCountPair.Referenced = false;

                if (element.userData is LevelItemUserData userData)
                {
                    userData.Index = -1;
                    userData.LastRelativeY = float.NaN;
                    userData.AppliedCoverTexture = null;
                    userData.SongCover.style.backgroundImage = null;
                }

                element.RemoveFromClassList("enable-transition");

                element.RemoveFromClassList("show-cover");

                element.style.visibility = Visibility.Hidden;
            };

            CategoryListManager.Instance.Initialize();

            _largeSongCover = root.Q<VisualElement>("song-cover").Q<VisualElement>("song-cover-image");

            _sortButton = root.Q<VisualElement>("control-panel").Q<Button>("sort-button");
            _sortButton.clicked += ChangeGroupingRule;
            SettingsManager.OnSettingsChanged += InitializeGroupingRule;
            SettingsManager.OnSettingsChanged += ChangeVolume;

            _themesButton = root.Q<VisualElement>("control-panel").Q<Button>("themes-button");
            _themesButton.clicked += () => UIManager.Instance.ShowThemeUiPanel();

            _settingsButton = root.Q<VisualElement>("control-panel").Q<Button>("settings-button");
            _settingsButton.clicked += UIManager.Instance.ShowSettingsPanel;

            var helpButton = root.Q<VisualElement>("control-panel").Q<Button>("help-button");
            helpButton.clicked += () => { Application.OpenURL("https://purimai.setchin.com"); };

            _refreshButton = root.Q<VisualElement>("control-panel").Q<Button>("refresh-button");
            _refreshButton.clicked += async () =>
            {
                UIManager.Instance.ShowChartMetaLoadingScreen();

                await Task.Delay(300);

                _data = null;

                await ChartMetadataLoadingScreenManager.Instance.Load(() =>
                {
                    if (MaidataManager.MaidataList.Count == 0)
                    {
                        LoadTitle();
                        return;
                    }

                    InitializeGroupingRuleCore();

                    LoadSong(_listView.selectedIndex);
                }, true);
            };

            _modsButton = root.Q<VisualElement>("control-panel").Q<Button>("mods-button");
            _modsButton.clicked += () => { UIManager.Instance.ShowModsPanel(); };

            InitializeSearchField(root);

            _snapManipulator = new SnapScrollManipulator(ItemHeight, 741);
            _scrollView.AddManipulator(_snapManipulator);
            InitializeListSync();
            _scrollView.verticalScroller.valueChanged += f =>
            {
                SetStyle();
                if (f == 0 && _data is { Length: > 0 })
                    StartCoroutine(WaitAndInitializeGroupingsAgain()); // Having no idea why f could be 0 though
            };

            _titleButton = LevelSelectionTree.Q<Button>("title-button");

            _titleButton.clicked += LoadTitle;

            _confirmEntryBackground = LevelSelectionTree.Q<VisualElement>("confirm-entry-background");

            LevelSelectionTree.Q<Button>("play-button").clicked += StartSelectedLevel;

            InitializeGroupingRule();

            LoadSong(_listView.selectedIndex);

            _listView.selectionChanged += _ =>
            {
                if (_data == null || _listView.selectedIndex < 0 || _listView.selectedIndex >= _data.Length)
                    return;

                foreach (var item in _itemContainersQuery)
                    if (!item.ClassListContains("enable-transition"))
                        item.AddToClassList("enable-transition");

                _scoreContentPanel.SetChartInformationData(
                    _data[_listView.selectedIndex].MaidataReferenceCountPair.Maidata,
                    groupByRule == SortingRules.Difficulty
                        ? _data[_listView.selectedIndex].DifficultyIndex
                        : _scoreContentPanel.AlphabeticallySelectedDifficultyIndex);
                _scoreContentPanel.SetScoreData(
                    ChartRankDataManager.GetChartRankData(_data[_listView.selectedIndex].MaidataReferenceCountPair
                        .Maidata.MaidataDirectoryName), groupByRule == SortingRules.Difficulty
                        ? _data[_listView.selectedIndex].DifficultyIndex
                        : _scoreContentPanel.AlphabeticallySelectedDifficultyIndex);
            };

            // Only loads the preview; cross-list synchronization happens live (see List synchronization).
            _snapManipulator.OnSnapToItem += (_, args) =>
            {
                if (IsValidSongIndex(args.TargetIndex))
                    LoadSong(args.TargetIndex);
            };

            return;

            IEnumerator WaitAndInitializeGroupingsAgain()
            {
                yield return new WaitForEndOfFrame();
                InitializeGroupingRuleCore();
            }
        }

        private void InitializeSearchField(VisualElement root)
        {
            _searchField = root.Q<VisualElement>("control-panel").Q<TextField>("search-textfield");
            if (_searchField == null)
                return;

            // Delayed mode commits only on Enter / mobile keyboard Done / focus loss, avoiding rebuilds per keystroke.
            _searchField.isDelayed = true;

            _searchHintLocalizedString = new LocalizedString("UI.LevelSelection", "search.hint");
            _searchHintLocalizedString.StringChanged += OnSearchHintChanged;
            _searchHintLocalizedString.RefreshString();

            _searchField.RegisterValueChangedCallback(OnSearchQueryCommitted);
        }

        private void OnSearchHintChanged(string localizedHint)
        {
            #if !UNITY_OPENHARMONY
            if (_searchField != null)
                _searchField.textEdition.placeholder = localizedHint;
            #endif
        }

        private void OnSearchQueryCommitted(ChangeEvent<string> evt)
        {
            var nextQuery = evt.newValue ?? string.Empty;
            if (string.Equals(_searchQuery, nextQuery, StringComparison.Ordinal))
                return;

            _searchQuery = nextQuery;
            ApplySearchQuery();
        }

        private void ApplySearchQuery()
        {
            InitializeGroupingRuleCore();
            _listView.RefreshItems();
            LoadSong(_listView.selectedIndex);
        }

        private void LoadTitle()
        {
            SaveLevelListIndex();

            StartCoroutine(ShowTitleAnimationRoutine());

            return;

            IEnumerator ShowTitleAnimationRoutine()
            {
                yield return new WaitForSeconds(0.1f);

                var tempAudioHandler = _lastPreviewedMaidata?.SongAudioHandler;
                if (tempAudioHandler != null)
                {
                    var volume = tempAudioHandler.Volume;

                    LMotion.Create(volume, 0, 0.5f).WithOnComplete(() =>
                    {
                        tempAudioHandler.Stop();
                        songPreviewing = false;
                    }).Bind(x => { tempAudioHandler.Volume = x; });
                }
                else
                {
                    songPreviewing = false;
                }

                LevelSelectionTree.styleSheets.Add(
                    Resources.Load<StyleSheet>("UI/USS/LevelSelection/LevelSelectionToGameInAnimated"));

                yield return new WaitForSeconds(0.5f);

                UIManager.Instance.ShowTitle();
                LevelSelectionTree.BringToFront();

                LevelSelectionTree.styleSheets.Add(
                    Resources.Load<StyleSheet>("UI/USS/LevelSelection/LevelSelectionToGameOutAnimated"));

                yield return new WaitForSeconds(0.5f);

                Destroy(gameObject);
            }
        }

        public void RefreshAfterImport()
        {
            if (MaidataManager.MaidataList.Count == 0)
            {
                LoadTitle();
                return;
            }

            InitializeGroupingRuleCore();
            _listView.RefreshItems();
            LoadSong(_listView.selectedIndex);
        }

        private void LoadSong(int index)
        {
            if (!IsValidSongIndex(index))
                return;

            if (_lastPreviewedMaidata != null && _lastPreviewedMaidata ==
                _data[index].MaidataReferenceCountPair.Maidata)
                return;

            _lastPreviewedMaidata?.UnloadSong();

            _data[index].MaidataReferenceCountPair.Maidata.LoadSongClip();
            _songPlaying = false;

            _lastPreviewedMaidata = _data[index].MaidataReferenceCountPair.Maidata;
        }

        private void InitializeGroupingRuleCore(int? preferredRawIndex = null)
        {
            // Rebuilding itemsSource moves both scrollers; that must never be mistaken for user scrolling.
            _syncSuppressed = true;
            try
            {
                _syncAuthority = SyncList.Songs;
                CategoryListManager.Instance.SnapManipulator.CancelPendingSnap();
                _snapManipulator.CancelPendingSnap();

                InitializeGroupingRuleCoreInternal(preferredRawIndex);
            }
            finally
            {
                _syncSuppressed = false;
            }
        }

        private void InitializeGroupingRuleCoreInternal(int? preferredRawIndex)
        {
            var currentData = !preferredRawIndex.HasValue &&
                              _data != null &&
                              _listView.selectedIndex >= 0 &&
                              _listView.selectedIndex < _data.Length
                ? _data[_listView.selectedIndex]
                : null;

            var pairedData = MaidataManager.GetLevelListItemData(groupByRule, _searchQuery);

            _rawData = pairedData.Item1;

            var dataList = new List<LevelListItemData>();

            Logger.LogInfo($"Grouped data count: {_rawData.Length}");

            if (_rawData.Length > 0)
                while (dataList.Count < VirtualCount)
                    dataList.AddRange(_rawData);

            _data = dataList.ToArray();

#if !UNITY_EDITOR
            try
            {
#endif
            _listView.itemsSource = _data;

            _sortButton.RemoveFromClassList("sort-button-difficulty");
            _sortButton.RemoveFromClassList("sort-button-alphabetically");

            _sortButton.AddToClassList(groupByRule is SortingRules.Alphabet
                ? "sort-button-alphabetically"
                : "sort-button-difficulty");

            CategoryListManager.Instance.ChangeData(pairedData.Item2);

            if (_data.Length == 0)
            {
                _listView.selectedIndex = -1;
                return;
            }

            var targetRawIndex = 0;

            if (currentData != null)
                switch (groupByRule)
                {
                    case SortingRules.Alphabet:
                    {
                        for (var i = 0; i < _rawData.Length; i++)
                        {
                            var maidata = _rawData[i];
                            if (maidata.MaidataReferenceCountPair.Maidata.Title ==
                                currentData.MaidataReferenceCountPair.Maidata.Title)
                            {
                                targetRawIndex = i;
                                break;
                            }
                        }

                        break;
                    }
                    case SortingRules.Difficulty:
                    {
                        for (var i = 0; i < _rawData.Length; i++)
                        {
                            var maidata = _rawData[i];
                            if (maidata.MaidataReferenceCountPair.Maidata.Title ==
                                currentData.MaidataReferenceCountPair.Maidata.Title && maidata.DifficultyIndex ==
                                _scoreContentPanel.AlphabeticallySelectedDifficultyIndex)
                            {
                                targetRawIndex = i;
                                break;
                            }
                        }

                        break;
                    }
                }

            if (preferredRawIndex.HasValue)
                targetRawIndex = Mathf.Clamp(preferredRawIndex.Value, 0, _rawData.Length - 1);
            else if (currentData == null && string.IsNullOrWhiteSpace(_searchQuery))
                targetRawIndex = Mathf.Clamp(PlayerPrefs.GetInt("LevelListIndex"), 0, _rawData.Length - 1);

            var targetIndex = _snapManipulator.SnapToNearest(1, targetRawIndex, _rawData.Length, false,
                VirtualCount / 2);

            _listView.selectedIndex = targetIndex;

            _scoreContentPanel.SetChartInformationData(
                _data[_listView.selectedIndex].MaidataReferenceCountPair.Maidata,
                groupByRule == SortingRules.Difficulty
                    ? _data[_listView.selectedIndex].DifficultyIndex
                    : _scoreContentPanel.AlphabeticallySelectedDifficultyIndex);
            _scoreContentPanel.SetScoreData(
                ChartRankDataManager.GetChartRankData(_data[_listView.selectedIndex].MaidataReferenceCountPair
                    .Maidata.MaidataDirectoryName), groupByRule == SortingRules.Difficulty
                    ? _data[_listView.selectedIndex].DifficultyIndex
                    : _scoreContentPanel.AlphabeticallySelectedDifficultyIndex);

            _syncAuthority = SyncList.Songs;
            CategoryListManager.Instance.FollowCategory(_data[targetIndex].Category, 0, false);
#if !UNITY_EDITOR
            }
            catch (Exception ex)
            {
                Logger.LogError($"{ex.Message} Stack Trace: {ex.StackTrace}");
            }
#endif
        }

        private void InitializeGroupingRule()
        {
            Logger.LogInfo("Initializing grouping rule.");

            var newGroupByRule = SettingsPool.GetValue("group_rule") switch
            {
                0 => SortingRules.Alphabet,
                1 => SortingRules.Difficulty,
                _ => SortingRules.Undefined
            };

            if (groupByRule == newGroupByRule)
                return;

            groupByRule = newGroupByRule;

            InitializeGroupingRuleCore();
        }

        private void ChangeGroupingRule()
        {
            groupByRule = SettingsPool.GetValue("group_rule") switch
            {
                0 => SortingRules.Alphabet,
                _ => SortingRules.Difficulty
            };

            SettingsPool.SetValue("group_rule", groupByRule is SortingRules.Alphabet ? 1 : 0);

            SettingsPool.Save();

            InitializeGroupingRule();
        }

        private void OnItemClicked(VisualElement element)
        {
            if (LevelSelectionTree.ClassListContains("confirm-entry"))
                return;

            var index = (element?.userData as LevelItemUserData)?.Index ?? 0;

            if (_listView.selectedIndex != index)
            {
                _snapManipulator.UserSnapToItem(index);
                return;
            }

            EnterConfirmEntry();
        }

        private void OnDeleteClicked(VisualElement element)
        {
            if (_data == null ||
                element?.userData is not LevelItemUserData { Index: var index } ||
                index < 0 ||
                index >= _data.Length)
                return;

            var targetMaidata = _data[index].MaidataReferenceCountPair.Maidata;
            var fallbackRawIndex = _rawData is { Length: > 0 } ? index % _rawData.Length : 0;

            DeleteLevel(targetMaidata, fallbackRawIndex);
        }

        private void DeleteLevel(Maidata targetMaidata, int fallbackRawIndex)
        {
            ExitConfirmEntry();

            if (targetMaidata.SongAudioHandler != null)
            {
                targetMaidata.SongAudioHandler.Stop();
                if (AudioHandler == targetMaidata.SongAudioHandler)
                    AudioHandler = null;
            }

            if (_lastPreviewedMaidata == targetMaidata)
            {
                _lastPreviewedMaidata = null;
                _songPlaying = false;
            }

            if (_largeSongCover != null)
            {
                _largeSongCover.style.backgroundImage = null;
                _appliedLargeCoverTexture = null;
            }

            if (_itemContainersQueryInitialized)
                foreach (var item in _itemContainersQuery)
                    if (item.userData is LevelItemUserData { Index: >= 0 and var itemIndex } userData &&
                        itemIndex < _data.Length &&
                        _data[itemIndex].MaidataReferenceCountPair.Maidata == targetMaidata)
                    {
                        userData.SongCover.style.backgroundImage = null;
                        userData.AppliedCoverTexture = null;
                        item.RemoveFromClassList("show-cover");
                    }

            targetMaidata.DisposeForDeletion();

            MaidataManager.MaidataList.RemoveAll(x => x.Maidata == targetMaidata);

            if (!string.IsNullOrEmpty(targetMaidata.DirectoryPath) && Directory.Exists(targetMaidata.DirectoryPath))
                try
                {
                    Directory.Delete(targetMaidata.DirectoryPath, true);
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Failed to delete chart directory '{targetMaidata.DirectoryPath}': {ex.Message}");
                }

            if (MaidataManager.MaidataList.Count == 0)
            {
                songPreviewing = false;
                _rawData = Array.Empty<LevelListItemData>();
                _data = Array.Empty<LevelListItemData>();
                _listView.itemsSource = _data;
                _listView.RefreshItems();
                LoadTitle();
                return;
            }

            InitializeGroupingRuleCore(fallbackRawIndex);
            _listView.RefreshItems();
            LoadSong(_listView.selectedIndex);
        }

        private void EnterConfirmEntry()
        {
            _searchField?.Blur();
            LevelSelectionTree.AddToClassList("confirm-entry");
            _snapManipulator.IsLocked = true;

            _scrollView.RegisterCallback<WheelEvent>(BlockScrollWheel, TrickleDown.TrickleDown);
            _scrollView.RegisterCallback<PointerMoveEvent>(BlockScrollDrag, TrickleDown.TrickleDown);
            _listView.Query<Button>("cover-button").ForEach(b => b.SetEnabled(false));

            _listView.RegisterCallback<PointerUpEvent>(OnConfirmEntryDismissPointerUp);
            _confirmEntryBackground?.RegisterCallback<PointerUpEvent>(OnConfirmEntryDismissPointerUp);
        }

        private void ExitConfirmEntry()
        {
            if (_listView == null || _scrollView == null)
                return;

            LevelSelectionTree?.RemoveFromClassList("confirm-entry");
            if (_snapManipulator != null)
                _snapManipulator.IsLocked = false;

            _scrollView.UnregisterCallback<WheelEvent>(BlockScrollWheel, TrickleDown.TrickleDown);
            _scrollView.UnregisterCallback<PointerMoveEvent>(BlockScrollDrag, TrickleDown.TrickleDown);
            _listView.Query<Button>("cover-button").ForEach(b => b.SetEnabled(true));

            _listView.UnregisterCallback<PointerUpEvent>(OnConfirmEntryDismissPointerUp);
            _confirmEntryBackground?.UnregisterCallback<PointerUpEvent>(OnConfirmEntryDismissPointerUp);
        }

        private void OnConfirmEntryDismissPointerUp(PointerUpEvent evt)
        {
            ExitConfirmEntry();
        }

        private static void BlockScrollWheel(WheelEvent evt)
        {
            evt.StopPropagation();
        }

        private static void BlockScrollDrag(PointerMoveEvent evt)
        {
            evt.StopPropagation();
        }

        private void StartSelectedLevel()
        {
            if (!LevelSelectionTree.ClassListContains("confirm-entry") ||
                _data == null ||
                _listView.selectedIndex < 0 ||
                _listView.selectedIndex >= _data.Length)
                return;

            LevelSelectionTree.styleSheets.Add(
                Resources.Load<StyleSheet>("UI/USS/LevelSelection/LevelSelectionToGameInAnimated"));
            StartCoroutine(EnterLevel());

            return;

            IEnumerator EnterLevel()
            {
                yield return new WaitForSeconds(0.5f);

                LevelLoader.Instance.SceneLoaded += () =>
                {
                    LevelLoader.Instance.SceneLoaded = null;

                    StartCoroutine(PlayWhiteOutAnimation());
                };

                CategoryListManager.Instance.enabled = false;
                _listView.unbindItem = null;

                _snapManipulator.OnSnapToItem = null;

                LevelLoader.Instance.EnterLevel(_data[_listView.selectedIndex].MaidataReferenceCountPair.Maidata,
                    groupByRule == SortingRules.Difficulty
                        ? _data[_listView.selectedIndex].DifficultyIndex
                        : _scoreContentPanel.AlphabeticallySelectedDifficultyIndex);
            }

            IEnumerator PlayWhiteOutAnimation()
            {
                yield return new WaitForSeconds(0.1f);

                LevelSelectionTree.styleSheets.Add(
                    Resources.Load<StyleSheet>("UI/USS/LevelSelection/LevelSelectionToGameOutAnimated"));

                yield return new WaitForSeconds(0.5f);

                RemoveThis();
            }
        }

        private void RemoveThis()
        {
            Destroy(gameObject);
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
            if (_data == null || _data.Length == 0 ||
                item.userData is not LevelItemUserData { Index: var index } userData ||
                index < 0 || index >= _data.Length)
                return;

            var relativeY = item.layout.y - _scrollView.verticalScroller.value;

            if (!relativeY.Equals(userData.LastRelativeY))
            {
                userData.LastRelativeY = relativeY;

                var normalized = relativeY / 1500 - 0.5f;

                item.style.left = normalized * normalized * 1050 - 100;

                var centerDist = Mathf.Abs(relativeY - 750);

                item.style.opacity = Mathf.Clamp01(1 - centerDist / 750 * 0.8f);

                if (relativeY is < 750 and > 730 && _listView.selectedIndex != index)
                    _listView.selectedIndex = index;
            }

            _data[index].MaidataReferenceCountPair.Referenced = true;

            var maidata = _data[index].MaidataReferenceCountPair.Maidata;

            var decodedCover = maidata.SongCoverDecodedImage;

            // Creating a texture is main-thread work: skip it while suspended and throttle it per frame otherwise.
            if (maidata.CoverDataLoaded && decodedCover != null &&
                (decodedCover.HasTexture || TryConsumeTextureUpload()))
            {
                var tex = decodedCover.GetTexture2D();
                if (!ReferenceEquals(userData.AppliedCoverTexture, tex))
                {
                    userData.SongCover.style.backgroundImage = new StyleBackground(tex);
                    userData.AppliedCoverTexture = tex;
                }

                if (!item.ClassListContains("show-cover"))
                    item.AddToClassList("show-cover");
            }
            else
            {
                if (!ReferenceEquals(userData.AppliedCoverTexture, null))
                {
                    userData.SongCover.style.backgroundImage = null;
                    userData.AppliedCoverTexture = null;
                }

                if (item.ClassListContains("show-cover"))
                    item.RemoveFromClassList("show-cover");

                if (!maidata.CoverDataLoaded)
                    RequestCoverLoad(userData, index);
            }
        }

        private sealed class LevelItemUserData
        {
            public Texture2D AppliedCoverTexture;
            public Label ArtistLabel;
            public Label BpmLabel;
            public Button CoverButton;
            public int Index = -1;
            public float LastRelativeY = float.NaN;
            public VisualElement SongCover;
            public Label SongTitleLabel;
            public Label SongTitleWatermark;
        }

        #region List synchronization

        private enum SyncList
        {
            Songs,
            Categories
        }

        private void InitializeListSync()
        {
            var categorySnap = CategoryListManager.Instance.SnapManipulator;

            _snapManipulator.OnUserInteractionStarted += () => TakeSyncAuthority(SyncList.Songs);
            categorySnap.OnUserInteractionStarted += () => TakeSyncAuthority(SyncList.Categories);

            _snapManipulator.OnPointerHeldChanged += UpdateListInputBlocking;
            categorySnap.OnPointerHeldChanged += UpdateListInputBlocking;

            _snapManipulator.OnCenteredIndexChanged += OnSongCenteredIndexChanged;
            categorySnap.OnCenteredIndexChanged += OnCategoryCenteredIndexChanged;

            _snapManipulator.ResolveSnapTarget = ResolveSongSnapTarget;
            categorySnap.ResolveSnapTarget = ResolveCategorySnapTarget;
        }

        private void TakeSyncAuthority(SyncList list)
        {
            _syncAuthority = list;

            // The other list's pending end-of-inertia snap must not drive anything anymore.
            var other = list == SyncList.Songs ? CategoryListManager.Instance.SnapManipulator : _snapManipulator;
            other.CancelPendingSnap();

            UpdateListInputBlocking();
        }

        private void UpdateListInputBlocking()
        {
            var categorySnap = CategoryListManager.Instance.SnapManipulator;

            _snapManipulator.IsInputBlocked = categorySnap.IsPointerHeld;
            categorySnap.IsInputBlocked = _snapManipulator.IsPointerHeld;
        }

        private bool IsValidSongIndex(int index)
        {
            return _data != null && index >= 0 && index < _data.Length;
        }

        private void OnSongCenteredIndexChanged(object sender, SnapScrollManipulator.CenteredIndexChangedEventArgs e)
        {
            if (_syncSuppressed || _syncAuthority != SyncList.Songs || !e.IsUserDriven ||
                !IsValidSongIndex(e.CurrentIndex))
                return;

            var category = _data[e.CurrentIndex].Category;
            var categoryManager = CategoryListManager.Instance;

            if (category == categoryManager.TargetCategory)
                return;

            // The scroll direction is only meaningful if the category list was in sync with where the song list came
            // from. Otherwise, searching "forward" may wrap around a whole cycle; fall back to the nearest match.
            var wasInSync = IsValidSongIndex(e.PreviousIndex) &&
                            _data[e.PreviousIndex].Category == categoryManager.TargetCategory;

            categoryManager.FollowCategory(category, wasInSync ? e.Direction : 0);
        }

        private void OnCategoryCenteredIndexChanged(object sender,
            SnapScrollManipulator.CenteredIndexChangedEventArgs e)
        {
            if (_syncSuppressed || _syncAuthority != SyncList.Categories || !e.IsUserDriven || _rawData == null ||
                _rawData.Length == 0)
                return;

            var category = CategoryListManager.Instance.GetCategoryAt(e.CurrentIndex);
            if (category == null)
                return;

            var songReference = _snapManipulator.ReferenceIndex;
            if (IsValidSongIndex(songReference) && _data[songReference].Category == category)
                return;

            // Same reasoning as above: only trust the direction if the song list matched the previous category.
            var previousCategory = CategoryListManager.Instance.GetCategoryAt(e.PreviousIndex);
            var wasInSync = IsValidSongIndex(songReference) && previousCategory != null &&
                            _data[songReference].Category == previousCategory;

            var targetRawIndex = Array.IndexOf(_rawData, category.FirstItem);
            if (targetRawIndex >= 0)
                _snapManipulator.SnapToNearest(wasInSync ? e.Direction : 0, targetRawIndex, _rawData.Length);
        }

        #endregion

        #region Cover loading suspension

        private CancellationTokenSource _coverLoadingCts = new();
        private bool _coverLoadingSuspended;
        private float _coverResumeTimer;
        private int _textureUploadBudget;

        private void UpdateCoverLoadingSuspension()
        {
            var categorySnap = CategoryListManager.Instance.SnapManipulator;
            if (_snapManipulator == null || categorySnap == null)
                return;

            var fast = _syncAuthority == SyncList.Categories &&
                       (Mathf.Abs(categorySnap.Velocity) > CategoryFastScrollVelocity ||
                        (_snapManipulator.IsAnimating &&
                         Mathf.Abs(_snapManipulator.Velocity) > SongFastFollowVelocity));

            if (fast)
            {
                _coverResumeTimer = CoverResumeDelay;

                if (!_coverLoadingSuspended)
                {
                    _coverLoadingSuspended = true;
                    _coverLoadingCts.Cancel();
                    _coverLoadingCts = new CancellationTokenSource();
                }

                return;
            }

            if (!_coverLoadingSuspended)
                return;

            _coverResumeTimer -= Time.unscaledDeltaTime;
            if (_coverResumeTimer > 0)
                return;

            _coverLoadingSuspended = false;

            if (!_itemContainersQueryInitialized)
                return;

            foreach (var item in _itemContainersQuery)
                if (item.userData is LevelItemUserData { Index: >= 0 } userData)
                    RequestCoverLoad(userData, userData.Index);
        }

        private void RequestCoverLoad(LevelItemUserData userData, int index)
        {
            if (_coverLoadingSuspended || !IsValidSongIndex(index))
                return;

            var maidata = _data[index].MaidataReferenceCountPair.Maidata;
            if (maidata.CoverDataLoaded || maidata.IsLoadingCover)
                return;

            var token = _coverLoadingCts.Token;

            Task.Run(() =>
            {
                // Skip if canceled meanwhile or the element was already recycled for another item.
                if (token.IsCancellationRequested || userData.Index != index)
                    return;

                maidata.LoadSongCover(token);
            }, token);
        }

        private bool TryConsumeTextureUpload()
        {
            if (_coverLoadingSuspended || _textureUploadBudget <= 0)
                return false;

            _textureUploadBudget--;
            return true;
        }

        private int ResolveSongSnapTarget(int physicalIndex)
        {
            if (_syncAuthority == SyncList.Songs || !IsValidSongIndex(physicalIndex))
                return physicalIndex;

            var category = CategoryListManager.Instance.TargetCategory;
            if (category == null || _data[physicalIndex].Category == category)
                return physicalIndex;

            var targetRawIndex = Array.IndexOf(_rawData, category.FirstItem);

            return targetRawIndex < 0
                ? physicalIndex
                : SnapScrollManipulator.FindNearestIndex(physicalIndex, targetRawIndex, _rawData.Length, 0);
        }

        private int ResolveCategorySnapTarget(int physicalIndex)
        {
            var songReference = _snapManipulator.ReferenceIndex;

            if (_syncAuthority == SyncList.Categories || !IsValidSongIndex(songReference))
                return physicalIndex;

            return CategoryListManager.Instance.ResolveIndexFor(_data[songReference].Category, physicalIndex);
        }

        #endregion
    }
}
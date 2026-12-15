using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Game;
using LitMotion;
using UI.ChartMetadataLoading;
using UI.Settings;
using UI.Settings.Managers;
using UnityEngine;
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

        private CategoryData _lastCategoryData;

        private Maidata _lastPreviewedMaidata;

        private ListView _listView;
        private Button _modsButton;
        private LevelListItemData[] _rawData;
        private Button _refreshButton;
        private ScoreContentPanel _scoreContentPanel;
        private ScrollView _scrollView;
        private Button _settingsButton;

        private SnapScrollManipulator _snapManipulator;
        private bool _songPlaying;

        private Button _sortButton;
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

            levelLoader.PlayerPrefsSavingProcedure += () =>
            {
                var index = _listView.selectedIndex % _rawData.Length;

                PlayerPrefs.SetInt("LevelListIndex", index);
            };

            Initialize();
        }

        private void Update()
        {
            SetStyle();

            if (_data == null || _listView.selectedIndex >= _data.Length || _listView.selectedIndex < 0)
                return;

            var maidata = _data[_listView.selectedIndex].MaidataReferenceCountPair.Maidata;

            if (maidata.CoverDataLoaded && _largeSongCover != null)
            {
                var largeTex = maidata.SongCoverDecodedImage.GetTexture2D();
                if (!ReferenceEquals(_appliedLargeCoverTexture, largeTex))
                {
                    _largeSongCover.style.backgroundImage = largeTex;
                    _appliedLargeCoverTexture = largeTex;
                }
            }

            foreach (var pair in MaidataManager.MaidataList)
                if (!pair.Referenced && pair.Maidata.CoverDataLoaded)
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
            SettingsManager.OnSettingsChanged -= InitializeGroupingRule;
            SettingsManager.OnSettingsChanged -= ChangeVolume;

            _scrollView.RemoveManipulator(_snapManipulator);
            UIManager.Instance.RootElement?.Remove(LevelSelectionTree);
        }

        private void OnApplicationQuit()
        {
            if (_rawData == null || _rawData.Length == 0)
                return;

            var index = _listView.selectedIndex % _rawData.Length;

            PlayerPrefs.SetInt("LevelListIndex", index);
        }

        private void ChangeVolume()
        {
            var volume = SettingsPool.GetValue("volume.song") / 10f;

            if (_lastPreviewedMaidata?.SongAudioHandler != null)
                _lastPreviewedMaidata.SongAudioHandler.Volume = volume;
        }

        private void ChangeDifficultyInNumericalView(object sender, ScoreContentPanel.DifficultyChangeEventArgs e)
        {
            if (groupByRule != SortingRules.Difficulty)
                return;

            var currentMaidata = _data[_listView.selectedIndex].MaidataReferenceCountPair.Maidata;

            var targetChart = currentMaidata.Charts[e.TargetChartIndex];

            var targetDifficultyIndex = targetChart.DifficultyIndex;

            var rawDataList = _rawData.ToList();

            var targetItem = rawDataList.Find(x =>
                x.DifficultyIndex == targetDifficultyIndex && x.MaidataReferenceCountPair.Maidata == currentMaidata);

            var targetItemIndex = rawDataList.IndexOf(targetItem);

            _snapManipulator.SnapToNearest(e.Direction, targetItemIndex, _listView.selectedIndex, rawDataList.Count,
                _scrollView, out _, true, false);
        }

        private void ChangeCategory(object sender, CategoryListManager.ChangeCategoryEventArgs e)
        {
            var targetItemIndex = _rawData.ToList().IndexOf(e.TargetItem);

            _snapManipulator.SnapToNearest(e.Direction, targetItemIndex, _listView.selectedIndex, _rawData.Length,
                _scrollView, out _, false, false);
        }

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
                    SongItem = songItem,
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
                userData.BpmLabel.text = maidata.Maidata.Bpm.ToString("");

                userData.Index = index;
                userData.LastRelativeY = float.NaN;
                userData.AppliedCoverTexture = null;

                if (!maidata.Maidata.CoverDataLoaded)
                {
                    userData.SongCover.style.backgroundImage = null;
                    Task.Run(() => { maidata.Maidata.LoadSongCover(); });
                }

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
                }

                element.RemoveFromClassList("enable-transition");

                element.RemoveFromClassList("show-cover");

                element.style.visibility = Visibility.Hidden;
            };

            CategoryListManager.Instance.Initialize();
            CategoryListManager.Instance.OnCategoryTendsToChange += ChangeCategory;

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
            helpButton.clicked += () =>
            {
                Application.OpenURL("https://purimai.setchin.com");
            };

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
            _modsButton.clicked += () =>
            {
                UIManager.Instance.ShowModsPanel();
                UIManager.Instance.modsManager.OnPanelClose += _scoreContentPanel.CheckDisplay;
            };
            
            _scoreContentPanel.CheckDisplay();

            _snapManipulator = new SnapScrollManipulator(ItemHeight, 741);
            _scrollView.AddManipulator(_snapManipulator);
            _scrollView.verticalScroller.valueChanged += f =>
            {
                SetStyle();
                if (f == 0) StartCoroutine(WaitAndInitializeGroupingsAgain()); // Having no idea why f could be 0 though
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

            _snapManipulator.OnSnapToItem += (_, args) =>
            {
                LoadSong(args.TargetIndex);

                if (!args.IsByHand)
                    return;

                if (_lastCategoryData != _data[args.TargetIndex].Category)
                    CategoryListManager.Instance.ChangeCategoryPassively(_data[args.TargetIndex].Category);

                _lastCategoryData = _data[args.TargetIndex].Category;
            };

            return;

            IEnumerator WaitAndInitializeGroupingsAgain()
            {
                yield return new WaitForEndOfFrame();
                InitializeGroupingRuleCore();
            }
        }

        private void LoadTitle()
        {
            if (_rawData != null && _rawData.Length > 0)
            {
                var index = _listView.selectedIndex % _rawData.Length;
                PlayerPrefs.SetInt("LevelListIndex", index);
            }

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
            var currentData = !preferredRawIndex.HasValue &&
                              _data != null &&
                              _listView.selectedIndex >= 0 &&
                              _listView.selectedIndex < _data.Length
                ? _data[_listView.selectedIndex]
                : null;

            var pairedData = MaidataManager.GetLevelListItemData(groupByRule);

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

            if (preferredRawIndex.HasValue && _rawData.Length > 0)
                targetRawIndex = Mathf.Clamp(preferredRawIndex.Value, 0, _rawData.Length - 1);
            else if (currentData == null)
                targetRawIndex = PlayerPrefs.GetInt("LevelListIndex");

            _snapManipulator.SnapToNearest(1, targetRawIndex, VirtualCount / 2, _rawData.Length, _scrollView,
                out var targetIndex, false, false);

            _sortButton.RemoveFromClassList("sort-button-difficulty");
            _sortButton.RemoveFromClassList("sort-button-alphabetically");

            _sortButton.AddToClassList(groupByRule is SortingRules.Alphabet
                ? "sort-button-alphabetically"
                : "sort-button-difficulty");

            CategoryListManager.Instance.ChangeData(pairedData.Item2);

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

            if (_lastCategoryData != _data[targetIndex].Category)
                CategoryListManager.Instance.ChangeCategoryPassively(_data[targetIndex].Category, false);

            _lastCategoryData = _data[targetIndex].Category;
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
                _snapManipulator.SnapToItem(index, _scrollView, true, true);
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
            var fallbackRawIndex = _rawData != null && _rawData.Length > 0 ? index % _rawData.Length : 0;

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
                    if (item.userData is LevelItemUserData { Index: var itemIndex } userData &&
                        itemIndex >= 0 &&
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

            if (maidata.CoverDataLoaded)
            {
                var tex = maidata.SongCoverDecodedImage.GetTexture2D();
                if (!ReferenceEquals(userData.AppliedCoverTexture, tex))
                {
                    userData.SongCover.style.backgroundImage = new StyleBackground(tex);
                    userData.AppliedCoverTexture = tex;
                }

                if (!item.ClassListContains("show-cover"))
                    item.AddToClassList("show-cover");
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
            public VisualElement SongItem;
            public Label SongTitleLabel;
            public Label SongTitleWatermark;
        }
    }
}
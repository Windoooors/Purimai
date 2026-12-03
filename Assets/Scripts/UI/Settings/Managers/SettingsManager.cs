using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace UI.Settings.Managers
{
    public class SettingsManager : SettingsManagerBase
    {
        private static SettingsManager _instance;

        public static Action OnSettingsChanged;

        public VisualTreeAsset settingsTreeAsset;
        private VisualElement _root;

        private VisualElement _settingsTree;
        private ListView _listView;

        public static SettingsManager Instance => _instance ??=
            FindAnyObjectByType<SettingsManager>();

        private void Awake()
        {
            _instance = this;

            LocalizationTableName = "UI.Settings";

            Initialize();
        }

        private void OnDestroy()
        {
            UIManager.Instance.RootElement?.Remove(_settingsTree);
        }

        private void Initialize()
        {
            _root = UIManager.Instance.RootElement;

            _settingsTree = settingsTreeAsset.Instantiate();

            _settingsTree.style.position = Position.Absolute;
            _settingsTree.style.left = 0;
            _settingsTree.style.right = 0;
            _settingsTree.style.top = 0;
            _settingsTree.style.bottom = 0;

            _root.Add(_settingsTree);
            
            var titleLabel = _settingsTree.Q<Label>("function-title-label");
            var functionTitleLocalizedString = new LocalizedString("UI.Settings", "settings.title");

            titleLabel.text = functionTitleLocalizedString.GetLocalizedString();

            _listView = _settingsTree.Q("transparent-panel").Q<ListView>();

            var clickablePanel = _settingsTree.Q("transparent-panel").Q("clickable-panel");

            clickablePanel.RegisterCallback<PointerUpEvent>(_ =>
            {
                SettingsPool.Save();

                OnSettingsChanged?.Invoke();

                ClosePanel();
            });

            var itemList = new List<ItemBase>();

            foreach (var category in SettingsItems.Settings)
            {
                var titleLocalizedString =
                    new LocalizedString(LocalizationTableName, $"settings.{category.Identifier}");

                var titleString = titleLocalizedString.GetLocalizedString();
                
                itemList.Add(new TitleItem(titleString));
                
                itemList.AddRange(category.Items);
            }
                            
            SetUpList(_listView, itemList.ToArray());

            _settingsTree.style.display = DisplayStyle.None;

            StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            yield return new WaitForSeconds(0.1f);
            _settingsTree.style.display = DisplayStyle.Flex;
            _settingsTree.AddToClassList("shown");
        }

        private void ClosePanel()
        {
            _settingsTree.RemoveFromClassList("shown");
            _settingsTree.AddToClassList("hidden");

            Invoke(nameof(DestroySelf), 0.5f);
        }

        private void DestroySelf()
        {
            Destroy(gameObject);
        }
    }
}
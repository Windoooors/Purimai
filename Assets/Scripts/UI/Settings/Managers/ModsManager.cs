using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace UI.Settings.Managers
{
    public class ModsManager : SettingsManagerBase
    {
        public static Action OnModsChanged;

        private static ModsManager _instance;

        public VisualTreeAsset modsTreeAsset;
        private VisualElement _modsTree;

        private VisualElement _root;
        public static ModsManager Instance => _instance ??= FindAnyObjectByType<ModsManager>();

        public Action OnPanelClose;

        private void Awake()
        {
            _instance = this;

            LocalizationTableName = "UI.Mods";

            Initialize();
        }

        private void OnDestroy()
        {
            UIManager.Instance.RootElement?.Remove(_modsTree);
        }

        private void Initialize()
        {
            _root = UIManager.Instance.RootElement;

            _modsTree = modsTreeAsset.Instantiate();

            _root.Add(_modsTree);

            var titleLabel = _modsTree.Q<Label>("function-title-label");
            var functionTitleLocalizedString = new LocalizedString("UI.Mods", "mods.title");

            titleLabel.text = functionTitleLocalizedString.GetLocalizedString();

            _modsTree.style.position = Position.Absolute;
            _modsTree.style.left = 0;
            _modsTree.style.right = 0;
            _modsTree.style.top = 0;
            _modsTree.style.bottom = 0;

            var clickablePanel = _modsTree.Q("transparent-panel").Q("clickable-panel");

            clickablePanel.RegisterCallback<PointerUpEvent>(_ =>
            {
                SettingsPool.Save();

                OnModsChanged?.Invoke();

                ClosePanel();
            });

            var listView = _modsTree.Q<ListView>();

            SetUpList(listView, SettingsItems.ModItems);

            StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            yield return new WaitForSeconds(0.1f);
            _modsTree.style.display = DisplayStyle.Flex;
            _modsTree.AddToClassList("shown");
        }

        private void DestroySelf()
        {
            Destroy(gameObject);
        }

        private void ClosePanel()
        {
            _modsTree.RemoveFromClassList("shown");
            _modsTree.AddToClassList("hidden");
            
            OnPanelClose?.Invoke();

            Invoke(nameof(DestroySelf), 0.5f);
        }
    }
}
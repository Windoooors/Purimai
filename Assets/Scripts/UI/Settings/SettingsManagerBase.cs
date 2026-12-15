using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace UI.Settings
{
    public class SettingsManagerBase : MonoBehaviour
    {
        public VisualTreeAsset numberBasedValueControllerTreeAsset;
        public VisualTreeAsset selectorBasedValueControllerTreeAsset;
        public VisualTreeAsset toggleBasedValueControllerTreeAsset;
        public VisualTreeAsset buttonBasedValueControllerTreeAsset;
        public VisualTreeAsset itemTitleControllerTreeAsset;
        public VisualTreeAsset itemTreeAsset;

        public float itemHeight = 65;

        protected string LocalizationTableName;

        protected void SetUpList(ListView listView, ItemBase[] items)
        {
            listView.fixedItemHeight = itemHeight;

            listView.makeItem += () =>
            {
                var itemElement = itemTreeAsset.Instantiate();
                itemElement.RegisterCallback<DetachFromPanelEvent>(_ =>
                {
                    if (itemElement.userData is ItemUserData detachedUserData)
                    {
                        detachedUserData.LocalizedString?.Clear();
                        detachedUserData.DescriptionLocalizedString?.Clear();
                    }
                });
                return itemElement;
            };

            listView.pickingMode = PickingMode.Ignore;

            listView.selectionType = SelectionType.None;

            var scrollView = listView.Q<ScrollView>();

            scrollView.verticalScrollerVisibility = ScrollerVisibility.Hidden;

            scrollView.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;

            var itemList = items.ToList();

            itemList.RemoveAll(x => x is SettingsItem settingsItem && !settingsItem.ShowInSettingsUi());

            items = itemList.ToArray();

            listView.bindItem += (element, i) =>
            {
                var userData = new ItemUserData();

                var itemBaseData = items[i];

                var elementRoot = element.Q<VisualElement>("settings-item");

                if (itemBaseData is SettingsItem itemData)
                {
                    var itemTitleLocalizedString =
                        new LocalizedString(LocalizationTableName, $"settings.{itemData.Identifier}");

                    itemTitleLocalizedString.StringChanged += value =>
                    {
                        var title = elementRoot.Q<Label>("item-title");
                        title.text = value;
                        title.AddToClassList("title-label");
                        title.RemoveFromClassList("category-title-label");

                        elementRoot.Q<Label>("item-name-watermark").text =
                            value;
                    };

                    var itemDescriptionLocalizedString = new LocalizedString($"{LocalizationTableName}.Descriptions",
                        $"settings.{itemData.Identifier}");

                    itemDescriptionLocalizedString.StringChanged += value =>
                    {
                        elementRoot.Q<Label>("item-description").text = value;
                    };

                    itemTitleLocalizedString.RefreshString();
                    itemDescriptionLocalizedString.RefreshString();

                    userData.LocalizedString = itemTitleLocalizedString;
                    userData.DescriptionLocalizedString = itemDescriptionLocalizedString;

                    VisualElement valuePanel = null;

                    switch (itemData.ValueSet)
                    {
                        case SeparatedValueSet set:
                            if (set.IsNumberBased)
                            {
                                valuePanel = numberBasedValueControllerTreeAsset.Instantiate();
                                elementRoot.Add(valuePanel);
                                userData.ValueManipulator =
                                    new SwitchBasedValueManipulator(itemData, LocalizationTableName);
                                valuePanel.Q("number-based-value-panel").AddManipulator(userData.ValueManipulator);
                            }
                            else
                            {
                                valuePanel = selectorBasedValueControllerTreeAsset.Instantiate();
                                elementRoot.Add(valuePanel);
                                userData.ValueManipulator =
                                    new SwitchBasedValueManipulator(itemData, LocalizationTableName);
                                valuePanel.Q("selector-based-value-panel").AddManipulator(userData.ValueManipulator);
                            }

                            break;
                        case SuccessiveIntegerValueSet:
                            valuePanel = numberBasedValueControllerTreeAsset.Instantiate();
                            elementRoot.Add(valuePanel);
                            userData.ValueManipulator =
                                new SwitchBasedValueManipulator(itemData, LocalizationTableName);
                            valuePanel.Q("number-based-value-panel").AddManipulator(userData.ValueManipulator);
                            break;
                        case BoolValueSet:
                            valuePanel = toggleBasedValueControllerTreeAsset.Instantiate();
                            elementRoot.Add(valuePanel);
                            userData.ValueManipulator =
                                new ToggleBasedValueManipulator(itemData, LocalizationTableName);
                            valuePanel.Q("toggle-based-value-panel").AddManipulator(userData.ValueManipulator);
                            break;
                        case ButtonValueSet:
                            valuePanel = buttonBasedValueControllerTreeAsset.Instantiate();
                            elementRoot.Add(valuePanel);
                            userData.ValueManipulator =
                                new ButtonBasedValueManipulator(itemData, LocalizationTableName);
                            valuePanel.Q("button-based-value-panel").AddManipulator(userData.ValueManipulator);
                            break;
                    }

                    userData.ValuePanel = valuePanel;

                    element.userData = userData;
                }
                else if (itemBaseData is TitleItem titleItem)
                {
                    var title = elementRoot.Q<Label>("item-title");
                    title.RemoveFromClassList("title-label");
                    title.AddToClassList("category-title-label");

                    elementRoot.Q<Label>("item-description").text = "";

                    if (!string.IsNullOrEmpty(titleItem.LocalizationKey))
                    {
                        var categoryTitleLocalizedString =
                            new LocalizedString(LocalizationTableName, titleItem.LocalizationKey);
                        categoryTitleLocalizedString.StringChanged += value => { title.text = value; };
                        categoryTitleLocalizedString.RefreshString();
                        userData.LocalizedString = categoryTitleLocalizedString;
                    }
                    else
                    {
                        title.text = titleItem.Title;
                    }

                    element.userData = userData;
                }
            };

            listView.unbindItem += (element, i) =>
            {
                var userData = element.userData as ItemUserData;
                if (userData == null)
                    return;

                var itemBaseData = items[i];

                if (itemBaseData is SettingsItem itemData)
                {
                    switch (itemData.ValueSet)
                    {
                        case SeparatedValueSet set:
                            userData.ValuePanel
                                .Q(set.IsNumberBased ? "number-based-value-panel" : "selector-based-value-panel")
                                .RemoveManipulator(userData.ValueManipulator);
                            break;
                        case SuccessiveIntegerValueSet:
                            userData.ValuePanel.Q("number-based-value-panel")
                                .RemoveManipulator(userData.ValueManipulator);
                            break;
                        case BoolValueSet:
                            userData.ValuePanel.Q("toggle-based-value-panel")
                                .RemoveManipulator(userData.ValueManipulator);
                            break;
                        case ButtonValueSet:
                            userData.ValuePanel.Q("button-based-value-panel")
                                .RemoveManipulator(userData.ValueManipulator);
                            break;
                    }

                    var elementRoot = element.Q<VisualElement>("settings-item");
                    elementRoot.Remove(userData.ValuePanel);
                    userData.LocalizedString?.Clear();
                    userData.DescriptionLocalizedString?.Clear();
                }
                else if (itemBaseData is TitleItem)
                {
                    userData.LocalizedString?.Clear();
                }
            };

            listView.itemsSource = items;
        }

        private class ItemUserData
        {
            public LocalizedString DescriptionLocalizedString;
            public LocalizedString LocalizedString;

            public Manipulator ValueManipulator;
            public VisualElement ValuePanel;
        }
    }
}
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace UI.Settings
{
    public class ButtonBasedValueManipulator : Manipulator
    {
        private readonly SettingsItem _settingsItem;
        private readonly string _tableName;
        private Button _button;
        private LocalizedString _buttonTitleLocalizer;

        public ButtonBasedValueManipulator(SettingsItem item, string localizationTableName)
        {
            _settingsItem = item;
            _tableName = localizationTableName;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            _button = target.Q<Button>("button");

            var valueSet = (ButtonValueSet)_settingsItem.ValueSet;
            _buttonTitleLocalizer = new LocalizedString(_tableName, valueSet.ButtonTextLocalizationEntry);

            _buttonTitleLocalizer.StringChanged += OnTitleChanged;
            _buttonTitleLocalizer.RefreshString();

            _button.clicked += valueSet.OnClick;
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            var valueSet = (ButtonValueSet)_settingsItem.ValueSet;
            _button.clicked -= valueSet.OnClick;

            if (_buttonTitleLocalizer != null)
            {
                _buttonTitleLocalizer.StringChanged -= OnTitleChanged;
                _buttonTitleLocalizer.Clear();
            }
        }

        private void OnTitleChanged(string value)
        {
            _button.text = value;
        }
    }
}
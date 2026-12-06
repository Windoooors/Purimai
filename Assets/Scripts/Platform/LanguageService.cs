using System;
using UI.Settings;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Scripting;

namespace Platform
{
    public enum LanguagePreference
    {
        Auto = 0,
        English = 1,
        SimplifiedChinese = 2
    }

    [Serializable]
    [Preserve]
    public class SettingsLocaleSelector : IStartupLocaleSelector
    {
        [Preserve]
        public SettingsLocaleSelector()
        {
        }

        public Locale GetStartupLocale(ILocalesProvider availableLocales)
        {
            if (!Application.isPlaying || availableLocales == null)
                return null;

            return LanguageService.GetConfiguredOverrideLocale(availableLocales);
        }
    }

    [Serializable]
    [Preserve]
    public class OpenHarmonySystemLocaleSelector : IStartupLocaleSelector
    {
        [Preserve]
        public OpenHarmonySystemLocaleSelector()
        {
        }

        public Locale GetStartupLocale(ILocalesProvider availableLocales)
        {
#if UNITY_OPENHARMONY && !UNITY_EDITOR
            if (availableLocales == null)
                return null;

            return LanguageService.GetOpenHarmonySystemLocale(availableLocales);
#else
            return null;
#endif
        }
    }

    public static class LanguageService
    {
        public const string SettingIdentifier = "language";

#if UNITY_OPENHARMONY && !UNITY_EDITOR
        private const string BridgeObjectName = "LocalizationBridge";
#endif

        private static bool _focusHookRegistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (!_focusHookRegistered)
            {
                Application.focusChanged += OnApplicationFocusChanged;
                _focusHookRegistered = true;
            }

            if (!LocalizationSettings.HasSettings)
                return;

            var inserted = EnsureSelectorsRegistered();
            if (inserted && LocalizationSettings.InitializationOperation.IsValid())
                ApplyFromSettings();
        }

        private static void OnApplicationFocusChanged(bool hasFocus)
        {
            if (!hasFocus || !LocalizationSettings.HasSettings)
                return;

            if (GetPreference() == LanguagePreference.Auto)
                ApplyFromSettings();
        }

        public static LanguagePreference GetPreference()
        {
            var raw = SettingsPool.GetValue(SettingIdentifier);
            return raw switch
            {
                (int)LanguagePreference.English => LanguagePreference.English,
                (int)LanguagePreference.SimplifiedChinese => LanguagePreference.SimplifiedChinese,
                _ => LanguagePreference.Auto
            };
        }

        public static void ApplyFromSettings(bool saveImmediately = false)
        {
            if (saveImmediately)
                SettingsPool.Save();

            if (!LocalizationSettings.HasSettings)
                return;

            EnsureSelectorsRegistered();

            var availableLocales = LocalizationSettings.AvailableLocales;
            if (availableLocales == null)
                return;

            foreach (var selector in LocalizationSettings.StartupLocaleSelectors)
            {
                if (selector == null)
                    continue;

                var locale = selector.GetStartupLocale(availableLocales);
                if (locale != null)
                {
                    LocalizationSettings.SelectedLocale = locale;
                    return;
                }
            }
        }

        internal static Locale GetConfiguredOverrideLocale(ILocalesProvider availableLocales)
        {
            return GetPreference() switch
            {
                LanguagePreference.English => FindLocaleByTag("en", availableLocales),
                LanguagePreference.SimplifiedChinese => FindLocaleByTag("zh-Hans", availableLocales),
                _ => null
            };
        }

#if UNITY_OPENHARMONY && !UNITY_EDITOR
        internal static Locale GetOpenHarmonySystemLocale(ILocalesProvider availableLocales)
        {
            try
            {
                var systemLanguageTag = OpenHarmonyJSClass.CallOnUIThread<string>(
                    BridgeObjectName,
                    "getSystemLanguage");

                var matched = FindLocaleByTag(systemLanguageTag, availableLocales);
                if (matched != null)
                    return matched;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Localization] Failed to query OpenHarmony system language: {ex.Message}");
            }

            var unitySystemLanguage = Application.systemLanguage;
            return unitySystemLanguage switch
            {
                SystemLanguage.Chinese => FindLocaleByTag("zh-Hans", availableLocales),
                SystemLanguage.ChineseSimplified => FindLocaleByTag("zh-Hans", availableLocales),
                SystemLanguage.ChineseTraditional => FindLocaleByTag("zh-Hant", availableLocales),
                SystemLanguage.Unknown => null,
                _ => availableLocales.GetLocale(unitySystemLanguage)
            };
        }
#endif

        internal static Locale FindLocaleByTag(string rawTag, ILocalesProvider availableLocales)
        {
            if (string.IsNullOrWhiteSpace(rawTag) || availableLocales == null)
                return null;

            var normalized = rawTag.Trim().Replace('_', '-');

            var exact = FindExactCode(normalized, availableLocales);
            if (exact != null)
                return exact;

            if (normalized.Equals("zh", StringComparison.OrdinalIgnoreCase) ||
                normalized.StartsWith("zh-", StringComparison.OrdinalIgnoreCase))
            {
                var isTraditional =
                    normalized.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    normalized.IndexOf("-TW", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    normalized.IndexOf("-HK", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    normalized.IndexOf("-MO", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    normalized.IndexOf("-CHT", StringComparison.OrdinalIgnoreCase) >= 0;

                if (normalized.IndexOf("Hans", StringComparison.OrdinalIgnoreCase) >= 0)
                    isTraditional = false;

                if (isTraditional)
                {
                    var traditional = FindExactCode("zh-Hant", availableLocales) ??
                                      availableLocales.GetLocale("zh-Hant");
                    if (traditional != null)
                        return traditional;
                }

                var simplified = FindExactCode("zh-Hans", availableLocales) ??
                                 availableLocales.GetLocale("zh-Hans");
                if (simplified != null)
                    return simplified;
            }

            var candidate = normalized;
            while (!string.IsNullOrEmpty(candidate))
            {
                var byExact = FindExactCode(candidate, availableLocales);
                if (byExact != null)
                    return byExact;

                var byCulture = availableLocales.GetLocale(candidate);
                if (byCulture != null)
                    return byCulture;

                var dashIndex = candidate.LastIndexOf('-');
                if (dashIndex <= 0)
                    break;

                candidate = candidate.Substring(0, dashIndex);
            }

            return null;
        }

        private static Locale FindExactCode(string code, ILocalesProvider availableLocales)
        {
            var locales = availableLocales.Locales;
            if (locales == null)
                return null;

            for (var i = 0; i < locales.Count; i++)
            {
                var locale = locales[i];
                if (locale != null &&
                    string.Equals(locale.Identifier.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return locale;
                }
            }

            return null;
        }

        private static bool EnsureSelectorsRegistered()
        {
            var selectors = LocalizationSettings.StartupLocaleSelectors;
            if (selectors == null)
                return false;

            var hasSettingsSelector = false;
            var hasOpenHarmonySelector = false;
            var insertIndex = 0;

            for (var i = 0; i < selectors.Count; i++)
            {
                var selector = selectors[i];
                if (selector is CommandLineLocaleSelector)
                    insertIndex = i + 1;
                else if (selector is SettingsLocaleSelector)
                    hasSettingsSelector = true;
                else if (selector is OpenHarmonySystemLocaleSelector)
                    hasOpenHarmonySelector = true;
            }

            var changed = false;

            if (!hasSettingsSelector)
            {
                selectors.Insert(insertIndex, new SettingsLocaleSelector());
                insertIndex++;
                changed = true;
            }
            else
            {
                for (var i = 0; i < selectors.Count; i++)
                {
                    if (selectors[i] is SettingsLocaleSelector)
                    {
                        insertIndex = i + 1;
                        break;
                    }
                }
            }

            if (!hasOpenHarmonySelector)
            {
                selectors.Insert(insertIndex, new OpenHarmonySystemLocaleSelector());
                changed = true;
            }

            return changed;
        }
    }
}

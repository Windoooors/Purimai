using UI.Settings;
using UnityEditor;
using UnityEngine;
#if UNITY_OPENHARMONY
using UnityEngine.Localization;
#endif

namespace Platform
{
    public static class PrivacyService
    {
        private const string FallbackPrivacyStatementUrl =
            "https://agreement-drcn.hispace.dbankcloud.cn/index.html?lang=zh&agreementId=2099011526416407296";

        public static string GetPrivacyStatementUrl()
        {
#if UNITY_OPENHARMONY && !UNITY_EDITOR
            var resolved = OpenHarmonyJSClass.CallOnUIThread<string>(
                BridgeObjectName,
                "getPrivacyStatementUrl",
                FallbackPrivacyStatementUrl);

            return string.IsNullOrEmpty(resolved) ? FallbackPrivacyStatementUrl : resolved;
#else
            return FallbackPrivacyStatementUrl;
#endif
        }

        public static void OpenPrivacyStatement()
        {
#if UNITY_OPENHARMONY && !UNITY_EDITOR
            OpenHarmonyJSClass.CallOnUIThread(
                BridgeObjectName,
                "openPrivacyStatement",
                FallbackPrivacyStatementUrl);
#else
            Application.OpenURL(FallbackPrivacyStatementUrl);
#endif
        }

        public static bool IsPrivacyAgreed()
        {
#if UNITY_OPENHARMONY && !UNITY_EDITOR
            return OpenHarmonyJSClass.CallOnUIThread<bool>(BridgeObjectName, "isPrivacyAgreed");
#else
            return true;
#endif
        }

        public static void RequestPrivacyConsent()
        {
#if UNITY_OPENHARMONY && !UNITY_EDITOR
            OpenHarmonyJSClass.CallOnUIThread(BridgeObjectName, "requestPrivacyConsent");
#endif
        }

        public static void ConfirmAndRevokeConsent()
        {
            SettingsPool.Save();

#if UNITY_OPENHARMONY && !UNITY_EDITOR
            var title = GetLocalizedString("settings.revoke_privacy_consent.confirm_title");
            var message = GetLocalizedString("settings.revoke_privacy_consent.confirm_message");
            var cancelText = GetLocalizedString("settings.cancel");
            var confirmText = GetLocalizedString("settings.confirm");

            OpenHarmonyJSClass.CallOnUIThread(
                BridgeObjectName,
                "confirmAndRevokeConsent",
                title,
                message,
                cancelText,
                confirmText);
#elif UNITY_EDITOR
            EditorApplication.isPlaying = false;
#endif
        }

#if UNITY_OPENHARMONY
        private static string GetLocalizedString(string entryKey)
        {
            return new LocalizedString(SettingsTableName, entryKey).GetLocalizedString();
        }
#endif

#if UNITY_OPENHARMONY
        private const string BridgeObjectName = "PrivacyBridge";
        private const string SettingsTableName = "UI.Settings";
#endif
    }
}
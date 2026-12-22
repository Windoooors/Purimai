using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_6000_0_OR_NEWER
using UnityEditor.Build.Profile;
#endif
#if UNITY_IOS
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
#endif

namespace Editor
{
    public class AutoIncrementBuildNumber : IPreprocessBuildWithReport
    {
        private const string EnabledPrefKey = "Purimai.AutoIncrementBuildNumber.Enabled";
        private const string ToggleMenuPath = "Tools/Build Number/Auto Increment on Build";
        private const string ManualIncrementMenuPath = "Tools/Build Number/Increment Active Target Now";
        private const int CiVersionCodeBase = 100;

        public int callbackOrder => -10000;

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(EnabledPrefKey, true);
            set => EditorPrefs.SetBool(EnabledPrefKey, value);
        }

        [MenuItem(ToggleMenuPath, priority = 100)]
        private static void ToggleAutoIncrement()
        {
            var next = !IsEnabled;
            IsEnabled = next;
            Menu.SetChecked(ToggleMenuPath, next);
            Debug.Log($"[AutoIncrementBuildNumber] Auto increment on build: {(next ? "Enabled" : "Disabled")}");
        }

        [MenuItem(ToggleMenuPath, true)]
        private static bool ValidateToggleAutoIncrement()
        {
            Menu.SetChecked(ToggleMenuPath, IsEnabled);
            return true;
        }

        [MenuItem(ManualIncrementMenuPath, priority = 101)]
        private static void ManualIncrementActiveTarget()
        {
            if (!IncrementForTarget(EditorUserBuildSettings.activeBuildTarget))
            {
                Debug.LogWarning(
                    $"[AutoIncrementBuildNumber] Unsupported build target: {EditorUserBuildSettings.activeBuildTarget}");
            }
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            try
            {
                var hasCiRunNumber = TryGetCiRunNumber(out var ciRunNumber);
                if (!hasCiRunNumber && !IsEnabled)
                    return;

                var tagVersionUpdated = TrySyncBundleVersionFromGitTag();
                var buildNumberUpdated = IncrementForTarget(report.summary.platform, hasCiRunNumber ? ciRunNumber : null);

                if (tagVersionUpdated && !buildNumberUpdated)
                    SavePlayerSettings();
            }
            finally
            {
                if (report.summary.platform == BuildTarget.Android)
                    TryConfigureAndroidKeystoreFromEnv();
            }
        }

        public static bool IncrementForTarget(BuildTarget target, int? ciRunNumber = null)
        {
            switch (target)
            {
                case BuildTarget.iOS:
                {
                    var previous = (PlayerSettings.iOS.buildNumber ?? string.Empty).Trim();
                    var next = ciRunNumber is int runNumber
                        ? ComputeCiDateBuildNumber(previous, DateTime.Now, runNumber)
                        : ComputeNextDateBuildNumber(previous, DateTime.Now);
                    PlayerSettings.iOS.buildNumber = next;
                    SavePlayerSettings();
                    Debug.Log(
                        $"[AutoIncrementBuildNumber] iOS buildNumber: {(string.IsNullOrEmpty(previous) ? "(empty)" : previous)} -> {next}");
                    return true;
                }

                case BuildTarget.Android:
                {
                    var previous = Math.Max(0, PlayerSettings.Android.bundleVersionCode);
                    var next = ComputeNextVersionCode(previous, ciRunNumber);
                    PlayerSettings.Android.bundleVersionCode = next;
                    SavePlayerSettings();
                    Debug.Log($"[AutoIncrementBuildNumber] Android bundleVersionCode: {previous} -> {next}");
                    return true;
                }

#if UNITY_OPENHARMONY
                case BuildTarget.OpenHarmony:
                {
                    var previous = Math.Max(0, PlayerSettings.OpenHarmony.bundleVersionCode);
                    var next = ComputeNextVersionCode(previous, ciRunNumber);
                    PlayerSettings.OpenHarmony.bundleVersionCode = next;
                    SavePlayerSettings();
                    Debug.Log($"[AutoIncrementBuildNumber] OpenHarmony bundleVersionCode: {previous} -> {next}");
                    return true;
                }
#endif

                default:
                    return false;
            }
        }

        public static int ComputeNextVersionCode(int current, int? ciRunNumber)
        {
            var normalized = Math.Max(0, current);
            return ciRunNumber is int runNumber
                ? Math.Max(CiVersionCodeBase, normalized) + runNumber
                : normalized + 1;
        }

        public static string ComputeNextDateBuildNumber(string current, DateTime now)
        {
            var todayPrefix = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var trimmed = (current ?? string.Empty).Trim();

            if (trimmed.Length >= 10 &&
                trimmed.StartsWith(todayPrefix, StringComparison.Ordinal) &&
                long.TryParse(trimmed.Substring(8), NumberStyles.None, CultureInfo.InvariantCulture, out var dailySeq))
            {
                var nextSeq = dailySeq + 1;
                return FormatDateSequence(todayPrefix, nextSeq);
            }

            var candidate = $"{todayPrefix}01";
            if (long.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var currentNumeric) &&
                long.TryParse(candidate, NumberStyles.None, CultureInfo.InvariantCulture, out var candidateNumeric) &&
                currentNumeric >= candidateNumeric)
            {
                return (currentNumeric + 1).ToString(CultureInfo.InvariantCulture);
            }

            return candidate;
        }

        public static string ComputeCiDateBuildNumber(string current, DateTime now, int ciRunNumber)
        {
            var todayPrefix = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var candidate = FormatDateSequence(todayPrefix, ciRunNumber);
            var trimmed = (current ?? string.Empty).Trim();

            if (long.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var currentNumeric) &&
                long.TryParse(candidate, NumberStyles.None, CultureInfo.InvariantCulture, out var candidateNumeric) &&
                currentNumeric >= candidateNumeric)
            {
                return (currentNumeric + ciRunNumber).ToString(CultureInfo.InvariantCulture);
            }

            return candidate;
        }

        private static string FormatDateSequence(string datePrefix, long sequence) =>
            sequence <= 99
                ? $"{datePrefix}{sequence:D2}"
                : $"{datePrefix}{sequence}";

        private static bool TryGetCiRunNumber(out int runNumber)
        {
            var raw = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
            if (!string.IsNullOrWhiteSpace(raw) &&
                int.TryParse(raw.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out runNumber) &&
                runNumber > 0)
            {
                return true;
            }

            runNumber = 0;
            return false;
        }

        private static bool TrySyncBundleVersionFromGitTag()
        {
            var refType = Environment.GetEnvironmentVariable("GITHUB_REF_TYPE");
            if (!string.Equals(refType, "tag", StringComparison.OrdinalIgnoreCase))
                return false;

            var refName = (Environment.GetEnvironmentVariable("GITHUB_REF_NAME") ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(refName))
                return false;

            var version = refName[0] is 'v' or 'V'
                ? refName.Substring(1).Trim()
                : refName;

            if (string.IsNullOrEmpty(version) || string.Equals(PlayerSettings.bundleVersion, version, StringComparison.Ordinal))
                return false;

            var previous = PlayerSettings.bundleVersion;
            PlayerSettings.bundleVersion = version;
            Debug.Log($"[AutoIncrementBuildNumber] Synced bundleVersion from Git tag '{refName}': {previous} -> {version}");
            return true;
        }

        private static void TryConfigureAndroidKeystoreFromEnv()
        {
            var keystorePath = (Environment.GetEnvironmentVariable("PURIMAI_ANDROID_KEYSTORE_PATH") ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(keystorePath) || !File.Exists(keystorePath))
                return;

            var keystorePass = Environment.GetEnvironmentVariable("PURIMAI_ANDROID_KEYSTORE_PASS") ?? string.Empty;
            var keyAlias = (Environment.GetEnvironmentVariable("PURIMAI_ANDROID_KEY_ALIAS") ?? string.Empty).Trim();
            var keyAliasPass = Environment.GetEnvironmentVariable("PURIMAI_ANDROID_KEY_ALIAS_PASS") ?? string.Empty;

            if (string.IsNullOrEmpty(keyAlias))
                return;

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = keyAlias;
            PlayerSettings.Android.keyaliasPass = keyAliasPass;
            Debug.Log($"[AutoIncrementBuildNumber] Configured Android release keystore (alias: {keyAlias}).");
        }

        private static void SavePlayerSettings()
        {
#if UNITY_6000_0_OR_NEWER
            var activePlayerSettings = BuildProfile.GetActiveComponent<PlayerSettings>();
            if (activePlayerSettings != null)
                EditorUtility.SetDirty(activePlayerSettings);

            var activeProfile = BuildProfile.GetActiveBuildProfile();
            if (activeProfile != null)
                EditorUtility.SetDirty(activeProfile);
#endif
            AssetDatabase.SaveAssets();
        }

#if UNITY_IOS
        [PostProcessBuild(999)]
        private static void SyncIosPlistBuildNumber(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS)
                return;

            var plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            if (!File.Exists(plistPath))
                return;

            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            var buildNumber = (PlayerSettings.iOS.buildNumber ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(buildNumber))
                plist.root.SetString("CFBundleVersion", buildNumber);

            var bundleVersion = (PlayerSettings.bundleVersion ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(bundleVersion))
                plist.root.SetString("CFBundleShortVersionString", bundleVersion);

            File.WriteAllText(plistPath, plist.WriteToString());
        }
#endif
    }
}

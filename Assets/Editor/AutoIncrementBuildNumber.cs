using System;
using System.Globalization;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_6000_0_OR_NEWER
using UnityEditor.Build.Profile;
#endif
#if UNITY_IOS
using System.IO;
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
            if (!IsEnabled)
                return;

            IncrementForTarget(report.summary.platform);
        }

        public static bool IncrementForTarget(BuildTarget target)
        {
            switch (target)
            {
                case BuildTarget.iOS:
                {
                    var previous = (PlayerSettings.iOS.buildNumber ?? string.Empty).Trim();
                    var next = ComputeNextDateBuildNumber(previous, DateTime.Now);
                    PlayerSettings.iOS.buildNumber = next;
                    SavePlayerSettings();
                    Debug.Log($"[AutoIncrementBuildNumber] iOS buildNumber: {(string.IsNullOrEmpty(previous) ? "(empty)" : previous)} -> {next}");
                    return true;
                }

                case BuildTarget.Android:
                {
                    var previous = Math.Max(0, PlayerSettings.Android.bundleVersionCode);
                    var next = previous + 1;
                    PlayerSettings.Android.bundleVersionCode = next;
                    SavePlayerSettings();
                    Debug.Log($"[AutoIncrementBuildNumber] Android bundleVersionCode: {previous} -> {next}");
                    return true;
                }

#if UNITY_OPENHARMONY
                case BuildTarget.OpenHarmony:
                {
                    var previous = Math.Max(0, PlayerSettings.OpenHarmony.bundleVersionCode);
                    var next = previous + 1;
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

        public static string ComputeNextDateBuildNumber(string current, DateTime now)
        {
            var todayPrefix = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var trimmed = (current ?? string.Empty).Trim();

            if (trimmed.Length >= 10 &&
                trimmed.StartsWith(todayPrefix, StringComparison.Ordinal) &&
                long.TryParse(trimmed.Substring(8), NumberStyles.None, CultureInfo.InvariantCulture, out var dailySeq))
            {
                var nextSeq = dailySeq + 1;
                return nextSeq <= 99
                    ? $"{todayPrefix}{nextSeq:D2}"
                    : $"{todayPrefix}{nextSeq}";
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

            var buildNumber = (PlayerSettings.iOS.buildNumber ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(buildNumber))
                return;

            var plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            if (!File.Exists(plistPath))
                return;

            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("CFBundleVersion", buildNumber);
            File.WriteAllText(plistPath, plist.WriteToString());
        }
#endif
    }
}

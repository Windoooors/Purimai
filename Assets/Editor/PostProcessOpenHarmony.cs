#if UNITY_OPENHARMONY
using System;
using System.IO;
using UnityEditor.OpenHarmony;
using UnityEngine;

namespace Editor
{
    public class PostProcessOpenHarmony : IPostGenerateOpenHarmonyProject
    {
        private const string UtdSourcePath = "Assets/Editor/OpenHarmony/utd.json5";

        // libtuanjie.so resolves the JS binding named "TuanjieOAID.GetOAID" and calls it,
        // which reaches @ohos.identifier.oaid before the user has agreed to the privacy policy.
        // The three instructions below are: adrp x0, "TuanjieOAID.GetOAID"; add x0, x0, #0xbbb; bl <lookup>.
        // The call is replaced by "mov w0, #0" so the failure branch is taken and the binding is never invoked.
        private static readonly byte[] OaidCallPattern =
        {
            0xA0, 0xD2, 0xFF, 0xB0, 0x00, 0xEC, 0x2E, 0x91, 0x59, 0xFB, 0xFF, 0x97
        };

        private static readonly byte[] OaidCallPatch = { 0x00, 0x00, 0x80, 0x52 };

        private static readonly byte[] OaidPatchedPattern =
        {
            0xA0, 0xD2, 0xFF, 0xB0, 0x00, 0xEC, 0x2E, 0x91, 0x00, 0x00, 0x80, 0x52
        };

        private const int OaidCallPatchOffset = 8;

        public int callbackOrder => 1000;

        public void OnPostGenerateOpenHarmonyProject(string path)
        {
            // Tuanjie 1.11.2 passes <ProjectRoot>/tuanjieLib as `path`.
            // Resolve the sibling `entry` module directory (with fallback if `path` is already <ProjectRoot>).
            var entryDir = Path.Combine(path, "entry");
            if (!Directory.Exists(entryDir))
            {
                var parent = Directory.GetParent(path);
                if (parent != null)
                    entryDir = Path.Combine(parent.FullName, "entry");
            }

            if (!Directory.Exists(entryDir))
            {
                Debug.LogError($"[PostProcessOpenHarmony] Could not locate 'entry' module from path: {path}");
                return;
            }

            if (!File.Exists(UtdSourcePath))
            {
                Debug.LogError($"[PostProcessOpenHarmony] Missing UTD template at: {UtdSourcePath}");
                return;
            }

            // HarmonyOS NEXT requires custom UTD declarations under entry/src/main/resources/rawfile/arkdata/utd/utd.json5
            var targetUtdDir = Path.Combine(entryDir, "src", "main", "resources", "rawfile", "arkdata", "utd");
            Directory.CreateDirectory(targetUtdDir);

            var targetUtdPath = Path.Combine(targetUtdDir, "utd.json5");
            File.Copy(UtdSourcePath, targetUtdPath, true);

            Debug.Log($"[PostProcessOpenHarmony] Copied utd.json5 to {targetUtdPath}");

            DisableOaidBinding(path);
        }

        private static void DisableOaidBinding(string tuanjieLibDir)
        {
            var libraryPath = Path.Combine(tuanjieLibDir, "libs", "arm64-v8a", "libtuanjie.so");
            if (!File.Exists(libraryPath))
                libraryPath = Path.Combine(tuanjieLibDir, "tuanjieLib", "libs", "arm64-v8a", "libtuanjie.so");

            if (!File.Exists(libraryPath))
                throw new Exception($"[PostProcessOpenHarmony] Missing engine library, expected at {libraryPath}");

            var bytes = File.ReadAllBytes(libraryPath);
            if (IndexOf(bytes, OaidPatchedPattern, 0) >= 0)
            {
                Debug.Log($"[PostProcessOpenHarmony] OAID binding already disabled in {libraryPath}");
                return;
            }

            var offset = IndexOf(bytes, OaidCallPattern, 0);
            if (offset < 0 || IndexOf(bytes, OaidCallPattern, offset + 1) >= 0)
                throw new Exception(
                    $"[PostProcessOpenHarmony] OAID call site not found or ambiguous in {libraryPath}. " +
                    "The engine binary changed; re-analyze before shipping.");

            Buffer.BlockCopy(OaidCallPatch, 0, bytes, offset + OaidCallPatchOffset, OaidCallPatch.Length);
            File.WriteAllBytes(libraryPath, bytes);

            Debug.Log($"[PostProcessOpenHarmony] Patched TuanjieOAID.GetOAID call at 0x{offset + OaidCallPatchOffset:X} in {libraryPath}");
        }

        private static int IndexOf(byte[] source, byte[] pattern, int start)
        {
            var last = source.Length - pattern.Length;
            for (var i = start; i <= last; i++)
            {
                var matched = true;
                for (var j = 0; j < pattern.Length; j++)
                {
                    if (source[i + j] == pattern[j])
                        continue;
                    matched = false;
                    break;
                }

                if (matched)
                    return i;
            }

            return -1;
        }
    }
}
#endif

#if UNITY_OPENHARMONY
using System.IO;
using UnityEditor.OpenHarmony;
using UnityEngine;

namespace Editor
{
    public class PostProcessOpenHarmony : IPostGenerateOpenHarmonyProject
    {
        private const string UtdSourcePath = "Assets/Editor/OpenHarmony/utd.json5";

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
        }
    }
}
#endif

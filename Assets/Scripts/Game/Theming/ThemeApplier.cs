using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace Game.Theming
{
    [JsonObject]
    public class SkinSettingsItem
    {
        public int AppliedModules;
        public string Path;
    }

    public class ThemeApplier : MonoBehaviour
    {
        public const int ModuleCount = SkinKeys.ModuleCount;

        private static ThemeApplier _instance;

        public static ThemeApplier Instance => _instance ??= FindAnyObjectByType<ThemeApplier>();

        private void Awake()
        {
            _instance = this;
            ThemeManager.Load();
            LoadTheme();
        }

        public void LoadTheme()
        {
            SkinApplier.LoadSkin();
            SfxApplier.LoadSfx();

            var savePath = Path.Combine(Application.persistentDataPath, "skin_settings.json");
            var settings = ThemeManager.SkinDataList
                .Select(x => new SkinSettingsItem
                {
                    Path = x.Path,
                    AppliedModules = x.AppliedModules
                })
                .ToArray();

            File.WriteAllText(savePath, JsonConvert.SerializeObject(settings));
        }
    }
}

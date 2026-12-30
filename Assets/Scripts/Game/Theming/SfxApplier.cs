using System.IO;

namespace Game.Theming
{
    public static class SfxApplier
    {
        public static void LoadSfx()
        {
            if (SfxManager.Instance == null)
                return;

            ThemeData owner = null;
            var sfxMask = 1 << (int)SkinModule.Sfx;
            for (var i = 0; i < ThemeManager.SkinDataList.Count; i++)
            {
                var candidate = ThemeManager.SkinDataList[i];
                if ((candidate.AppliedModules & sfxMask) != 0)
                {
                    owner = candidate;
                    break;
                }
            }

            owner ??= ThemeManager.DefaultTheme;
            ApplySfxFromTheme(owner);
        }

        private static void ApplySfxFromTheme(ThemeData themeData)
        {
            var soundDict = SfxManager.Instance.GameSoundNameData.audioSoundNameDataDict;

            for (var i = 0; i < SkinKeys.AllSfx.Count; i++)
            {
                var spec = SkinKeys.AllSfx[i];
                var entry = FindSfxEntry(themeData.themeDataDto.SfxData, spec.Key);
                var relPath = !string.IsNullOrWhiteSpace(entry?.Path) ? entry.Path : spec.DefaultRelativePath;

                if (themeData.InStreamingAssets)
                {
                    soundDict[spec.Key] = CreateDefaultStreamingSound(spec);
                    continue;
                }

                var fullPath = Path.Combine(themeData.Path, relPath);
                if (File.Exists(fullPath))
                {
                    soundDict[spec.Key] = new AudioSoundNameData(fullPath)
                    {
                        inStreamingAssets = false
                    };
                }
                else
                {
                    soundDict[spec.Key] = CreateDefaultStreamingSound(spec);
                }
            }

            SfxManager.Instance.AdaptToSettings();
        }

        private static AudioSoundNameData CreateDefaultStreamingSound(in SkinSfxSpec spec)
        {
            return new AudioSoundNameData(spec.DefaultRelativePath)
            {
                directoryRelativeToStreamingAssets = SkinKeys.DefaultSkinFolder + "/",
                inStreamingAssets = true
            };
        }

        private static SfxPieceDataDto FindSfxEntry(SfxPieceDataDto[] entries, string key)
        {
            if (entries == null)
                return null;

            for (var i = 0; i < entries.Length; i++)
                if (entries[i] != null && entries[i].Key == key)
                    return entries[i];

            return null;
        }
    }
}

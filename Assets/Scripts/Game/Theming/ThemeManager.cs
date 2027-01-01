using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using Logger = Logging.Logger;

namespace Game.Theming
{
    public static class ThemeManager
    {
        public static readonly List<ThemeData> SkinDataList = new();
        public static ThemeData DefaultTheme { get; private set; }
        public static bool HoldColorRelatedHoldEffect { get; set; }
        public static float HoldGlowMinIntensity { get; set; }
        public static float HoldGlowMaxIntensity { get; set; } = 1f;
        public static bool HasJudgeCircleColor { get; set; }

        public static void Load()
        {
            var skinsRoot = Path.Combine(Application.persistentDataPath, "Skins");
            if (!Directory.Exists(skinsRoot))
                Directory.CreateDirectory(skinsRoot);

            SkinDataList.Clear();

            DefaultTheme = LoadDefaultTheme();
            SkinDataList.Add(DefaultTheme);

            var skinDirectories = Directory.GetDirectories(skinsRoot);
            for (var i = 0; i < skinDirectories.Length; i++)
            {
                var skinPath = skinDirectories[i];
                var metaPath = Path.Combine(skinPath, SkinKeys.MetadataFileName);
                if (!File.Exists(metaPath))
                    continue;

                try
                {
                    var dto = JsonConvert.DeserializeObject<ThemeDataDto>(File.ReadAllText(metaPath));
                    if (dto == null)
                        continue;

                    NormalizeDto(dto);
                    Logger.LogInfo($"Found skin path {skinPath}.");

                    SkinDataList.Add(new ThemeData
                    {
                        Path = skinPath,
                        themeDataDto = dto,
                        InStreamingAssets = false
                    });
                }
                catch (Exception e)
                {
                    Logger.LogError($"Failed to load SkinData from '{skinPath}': {e.Message}\n{e.StackTrace}");
                }
            }

            var savePath = Path.Combine(Application.persistentDataPath, "skin_settings.json");
            var skinSettings = File.Exists(savePath)
                ? JsonConvert.DeserializeObject<SkinSettingsItem[]>(File.ReadAllText(savePath)) ??
                  Array.Empty<SkinSettingsItem>()
                : Array.Empty<SkinSettingsItem>();

            for (var i = 0; i < skinSettings.Length; i++)
            {
                var item = skinSettings[i];
                var match = SkinDataList.Find(x => x.Path == item.Path);
                if (match != null)
                    match.AppliedModules = item.AppliedModules;
            }

            var missingAnyModule = false;
            for (var m = 0; m < SkinKeys.ModuleCount; m++)
            {
                var mask = 1 << m;
                var assigned = false;
                for (var i = 0; i < SkinDataList.Count; i++)
                    if ((SkinDataList[i].AppliedModules & mask) != 0)
                    {
                        assigned = true;
                        break;
                    }

                if (!assigned)
                {
                    missingAnyModule = true;
                    break;
                }
            }

            if (SkinDataList.Count == 1 || skinSettings.Length == 0 || missingAnyModule)
                SkinDataList[0].AppliedModules = (1 << SkinKeys.ModuleCount) - 1;
        }

        private static ThemeData LoadDefaultTheme()
        {
            var defaultMetaPath = SkinRepository.CombineForwardSlash(
                SkinKeys.DefaultSkinFolder,
                SkinKeys.MetadataFileName);

            ThemeDataDto dto = null;
            if (BetterStreamingAssets.FileExists(defaultMetaPath))
                try
                {
                    var json = Encoding.UTF8.GetString(BetterStreamingAssets.ReadAllBytes(defaultMetaPath));
                    dto = JsonConvert.DeserializeObject<ThemeDataDto>(json);
                }
                catch (Exception e)
                {
                    Logger.LogError($"Failed to parse default_skin metadata.json: {e.Message}");
                }

            dto ??= new ThemeDataDto
            {
                DescriptionEn = "Purimai default theme",
                DescriptionZh = "Purimai 的默认主题",
                Author = "-",
                DisplayNameEn = "Default",
                DisplayNameZh = "默认",
                LoaderVersion = ThemeDataDto.CurrentLoaderVersion,
                Version = "2.0.0",
                HasJudgeCircleColor = true,
                HoldColorRelatedHoldEffect = false,
                HoldGlowIntensity = new[] { 0f, 1f }
            };

            NormalizeDto(dto);

            return new ThemeData
            {
                Path = SkinKeys.DefaultSkinFolder,
                AppliedModules = 0,
                themeDataDto = dto,
                InStreamingAssets = true
            };
        }

        private static void NormalizeDto(ThemeDataDto dto)
        {
            dto.Textures ??= Array.Empty<SkinTextureEntryDto>();
            dto.Effects ??= Array.Empty<SkinEffectEntryDto>();
            dto.SfxData ??= Array.Empty<SfxPieceDataDto>();

            if (dto.HoldGlowIntensity is not { Length: >= 2 } ||
                float.IsNaN(dto.HoldGlowIntensity[0]) ||
                float.IsInfinity(dto.HoldGlowIntensity[0]) ||
                float.IsNaN(dto.HoldGlowIntensity[1]) ||
                float.IsInfinity(dto.HoldGlowIntensity[1]))
                dto.HoldGlowIntensity = new[] { 0f, 1f };
        }
    }
}
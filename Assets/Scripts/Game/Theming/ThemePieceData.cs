using System;
using Newtonsoft.Json;

namespace Game.Theming
{
    [JsonObject]
    public class SkinTextureEntryDto
    {
        public float[] Border;
        public string Key;
        public string Path;
        public float[] Pivot;
        public float? PixelsPerUnit;
    }

    [JsonObject]
    public class SkinEffectEntryDto
    {
        public float? Fps;
        public string Key;
        public bool? Loop;
        public string Path;
        public float[] Pivot;
        public float[] WorldSize;
    }

    [JsonObject]
    public class SfxPieceDataDto
    {
        public string Key;
        public string Path;
    }

    [JsonObject]
    public class ThemeDataDto
    {
        public const string CurrentLoaderVersion = "2.0.0";
        public string Author = "-";
        public string DescriptionEn = "-";
        public string DescriptionZh = "-";
        public string DisplayNameEn = "Default";
        public string DisplayNameZh = "默认";
        public SkinEffectEntryDto[] Effects = Array.Empty<SkinEffectEntryDto>();

        public bool HasJudgeCircleColor = true;
        public bool HoldColorRelatedHoldEffect;
        public float[] HoldGlowIntensity = { 0f, 1f };

        public string LoaderVersion = CurrentLoaderVersion;
        public SfxPieceDataDto[] SfxData = Array.Empty<SfxPieceDataDto>();

        public SkinTextureEntryDto[] Textures = Array.Empty<SkinTextureEntryDto>();
        public string Version = "1.0.0";
    }

    public class ThemeData
    {
        [JsonProperty] public int AppliedModules;

        [NonSerialized] public bool InStreamingAssets;

        [JsonProperty] public string Path;

        [NonSerialized] public ThemeDataDto themeDataDto;
    }
}
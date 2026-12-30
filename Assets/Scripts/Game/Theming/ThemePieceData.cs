using System;
using Newtonsoft.Json;

namespace Game.Theming
{
    [JsonObject]
    public class SkinTextureEntryDto
    {
        public string Key;
        public string Path;
        public float? PixelsPerUnit;
        public float[] Pivot;
        public float[] Border;
    }

    [JsonObject]
    public class SkinEffectEntryDto
    {
        public string Key;
        public string Path;
        public float? Fps;
        public float[] WorldSize;
        public float[] Pivot;
        public bool? Loop;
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

        public string LoaderVersion = CurrentLoaderVersion;
        public string Version = "1.0.0";
        public string Author = "-";
        public string DisplayNameEn = "Default";
        public string DisplayNameZh = "默认";
        public string DescriptionEn = "-";
        public string DescriptionZh = "-";

        public bool HasJudgeCircleColor = true;
        public bool HoldColorRelatedHoldEffect;

        public SkinTextureEntryDto[] Textures = Array.Empty<SkinTextureEntryDto>();
        public SkinEffectEntryDto[] Effects = Array.Empty<SkinEffectEntryDto>();
        public SfxPieceDataDto[] SfxData = Array.Empty<SfxPieceDataDto>();
    }

    public class ThemeData
    {
        [JsonProperty] public int AppliedModules;

        [NonSerialized] public bool InStreamingAssets;

        [JsonProperty] public string Path;

        [NonSerialized] public ThemeDataDto themeDataDto;
    }
}

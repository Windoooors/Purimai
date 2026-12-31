using System.Collections.Generic;
using UnityEngine;

namespace Game.Theming
{
    public enum SkinModule
    {
        Tap = 0,
        Hold = 1,
        Touch = 2,
        TouchHold = 3,
        Star = 4,
        Slide = 5,
        Misc = 6,
        Sfx = 7
    }

    public readonly struct SkinTextureSpec
    {
        public readonly string Key;
        public readonly SkinModule Module;
        public readonly string DefaultRelativePath;
        public readonly int DefaultWidth;
        public readonly int DefaultHeight;
        public readonly float PixelsPerUnit;
        public readonly Vector2 Pivot;
        public readonly Vector4 Border;

        public SkinTextureSpec(string key, SkinModule module, int defaultWidth, int defaultHeight, float ppu)
            : this(key, module, defaultWidth, defaultHeight, ppu, new Vector2(0.5f, 0.5f), Vector4.zero)
        {
        }

        public SkinTextureSpec(
            string key,
            SkinModule module,
            int defaultWidth,
            int defaultHeight,
            float ppu,
            Vector2 pivot)
            : this(key, module, defaultWidth, defaultHeight, ppu, pivot, Vector4.zero)
        {
        }

        public SkinTextureSpec(
            string key,
            SkinModule module,
            int defaultWidth,
            int defaultHeight,
            float ppu,
            Vector2 pivot,
            Vector4 border)
        {
            Key = key;
            Module = module;
            DefaultRelativePath = "textures/" + key + ".png";
            DefaultWidth = defaultWidth;
            DefaultHeight = defaultHeight;
            PixelsPerUnit = ppu;
            Pivot = pivot;
            Border = border;
        }
    }

    public readonly struct SkinEffectSpec
    {
        public readonly string Key;
        public readonly SkinModule Module;
        public readonly string ConventionalRelativePath;
        public readonly string DefaultSharedRelativePath;
        public readonly float DefaultFps;
        public readonly Vector2 DefaultWorldSize;
        public readonly Vector2 DefaultPivot;
        public readonly bool DefaultLoop;

        public SkinEffectSpec(
            string key,
            SkinModule module,
            string defaultSharedRelativePath,
            float fps,
            Vector2 worldSize,
            Vector2 pivot,
            bool loop = false)
        {
            Key = key;
            Module = module;
            ConventionalRelativePath = "effects/" + key + ".pseq";
            DefaultSharedRelativePath = defaultSharedRelativePath;
            DefaultFps = fps;
            DefaultWorldSize = worldSize;
            DefaultPivot = pivot;
            DefaultLoop = loop;
        }
    }

    public readonly struct SkinSfxSpec
    {
        public readonly string Key;
        public readonly string DefaultRelativePath;

        public SkinSfxSpec(string key, string fileName)
        {
            Key = key;
            DefaultRelativePath = "sfx/" + fileName;
        }
    }

    public static class SkinKeys
    {
        public const int ModuleCount = 8;
        public const string DefaultSkinFolder = "default_skin";
        public const string MetadataFileName = "metadata.json";

        public const string Tap = "tap";
        public const string TapBreak = "tap_break";
        public const string TapBreakGlowing = "tap_break_glowing";
        public const string TapEach = "tap_each";
        public const string TapLine = "tap_line";
        public const string TapBreakLine = "tap_break_line";
        public const string TapEachLine = "tap_each_line";
        public const string TapEx = "tap_ex";
        public const string Hold = "hold";
        public const string HoldEach = "hold_each";
        public const string HoldEachGlowing = "hold_each_glowing";
        public const string HoldGlowing = "hold_glowing";
        public const string HoldEndGlow = "hold_end_glow";
        public const string HoldEachEndGlow = "hold_each_end_glow";
        public const string HoldEx = "hold_ex";
        public const string HoldBreak = "hold_break";
        public const string HoldBreakGlowing = "hold_break_glowing";
        public const string HoldBreakEndGlow = "hold_break_end_glow";
        public const string TouchClove = "touch_clove";
        public const string TouchCloveEach = "touch_clove_each";
        public const string TouchDot = "touch_dot";
        public const string TouchDotEach = "touch_dot_each";
        public const string TouchJustBorder = "touch_just_border";
        public const string TouchOverlapBorder = "touch_overlap_border";
        public const string TouchOverlapBorderLarge = "touch_overlap_border_large";
        public const string TouchOverlapBorderLargeEach = "touch_overlap_border_large_each";
        public const string TouchOverlapBorderEach = "touch_overlap_border_each";
        public const string TouchHoldClove0 = "touch_hold_clove_0";
        public const string TouchHoldClove1 = "touch_hold_clove_1";
        public const string TouchHoldClove2 = "touch_hold_clove_2";
        public const string TouchHoldClove3 = "touch_hold_clove_3";
        public const string TouchHoldProgressBorder = "touch_hold_progress_border";
        public const string Star = "star";
        public const string StarBreak = "star_break";
        public const string StarBreakGlowing = "star_break_glowing";
        public const string StarMultipleBreak = "star_multiple_break";
        public const string StarMultipleBreakGlowing = "star_multiple_break_glowing";
        public const string StarMultiple = "star_multiple";
        public const string StarMultipleEach = "star_multiple_each";
        public const string StarEach = "star_each";
        public const string StarLine = "star_line";
        public const string StarEx = "star_ex";
        public const string StarMultipleEx = "star_multiple_ex";
        public const string SlideArrow = "slide_arrow";
        public const string SlideArrowEach = "slide_arrow_each";
        public const string SlideWifiArrow0 = "slide_wifi_arrow_0";
        public const string SlideWifiArrow1 = "slide_wifi_arrow_1";
        public const string SlideWifiArrow2 = "slide_wifi_arrow_2";
        public const string SlideWifiArrow3 = "slide_wifi_arrow_3";
        public const string SlideWifiArrow4 = "slide_wifi_arrow_4";
        public const string SlideWifiArrow5 = "slide_wifi_arrow_5";
        public const string SlideWifiArrow6 = "slide_wifi_arrow_6";
        public const string SlideWifiArrow7 = "slide_wifi_arrow_7";
        public const string SlideWifiArrow8 = "slide_wifi_arrow_8";
        public const string SlideWifiArrow9 = "slide_wifi_arrow_9";
        public const string SlideWifiArrow10 = "slide_wifi_arrow_10";
        public const string SlideWifiArrowEach0 = "slide_wifi_arrow_each_0";
        public const string SlideWifiArrowEach1 = "slide_wifi_arrow_each_1";
        public const string SlideWifiArrowEach2 = "slide_wifi_arrow_each_2";
        public const string SlideWifiArrowEach3 = "slide_wifi_arrow_each_3";
        public const string SlideWifiArrowEach4 = "slide_wifi_arrow_each_4";
        public const string SlideWifiArrowEach5 = "slide_wifi_arrow_each_5";
        public const string SlideWifiArrowEach6 = "slide_wifi_arrow_each_6";
        public const string SlideWifiArrowEach7 = "slide_wifi_arrow_each_7";
        public const string SlideWifiArrowEach8 = "slide_wifi_arrow_each_8";
        public const string SlideWifiArrowEach9 = "slide_wifi_arrow_each_9";
        public const string SlideWifiArrowEach10 = "slide_wifi_arrow_each_10";
        public const string SlideWifiArrowBreak0 = "slide_wifi_arrow_break_0";
        public const string SlideWifiArrowBreak1 = "slide_wifi_arrow_break_1";
        public const string SlideWifiArrowBreak2 = "slide_wifi_arrow_break_2";
        public const string SlideWifiArrowBreak3 = "slide_wifi_arrow_break_3";
        public const string SlideWifiArrowBreak4 = "slide_wifi_arrow_break_4";
        public const string SlideWifiArrowBreak5 = "slide_wifi_arrow_break_5";
        public const string SlideWifiArrowBreak6 = "slide_wifi_arrow_break_6";
        public const string SlideWifiArrowBreak7 = "slide_wifi_arrow_break_7";
        public const string SlideWifiArrowBreak8 = "slide_wifi_arrow_break_8";
        public const string SlideWifiArrowBreak9 = "slide_wifi_arrow_break_9";
        public const string SlideWifiArrowBreak10 = "slide_wifi_arrow_break_10";
        public const string SlideArrowBreak = "slide_arrow_break";
        public const string JudgeSlidePerfectCircle0 = "judge_slide_perfect_circle_0";
        public const string JudgeSlidePerfectCircle1 = "judge_slide_perfect_circle_1";
        public const string JudgeSlidePerfectCircle2 = "judge_slide_perfect_circle_2";
        public const string JudgeSlidePerfectCircle3 = "judge_slide_perfect_circle_3";
        public const string JudgeSlidePerfectLine0 = "judge_slide_perfect_line_0";
        public const string JudgeSlidePerfectLine1 = "judge_slide_perfect_line_1";
        public const string JudgeSlidePerfectWifi0 = "judge_slide_perfect_wifi_0";
        public const string JudgeSlidePerfectWifi1 = "judge_slide_perfect_wifi_1";
        public const string JudgeSlideFastGoodCircle0 = "judge_slide_fast_good_circle_0";
        public const string JudgeSlideFastGoodCircle1 = "judge_slide_fast_good_circle_1";
        public const string JudgeSlideFastGoodCircle2 = "judge_slide_fast_good_circle_2";
        public const string JudgeSlideFastGoodCircle3 = "judge_slide_fast_good_circle_3";
        public const string JudgeSlideFastGoodLine0 = "judge_slide_fast_good_line_0";
        public const string JudgeSlideFastGoodLine1 = "judge_slide_fast_good_line_1";
        public const string JudgeSlideFastGoodWifi0 = "judge_slide_fast_good_wifi_0";
        public const string JudgeSlideFastGoodWifi1 = "judge_slide_fast_good_wifi_1";
        public const string JudgeSlideFastGreatCircle0 = "judge_slide_fast_great_circle_0";
        public const string JudgeSlideFastGreatCircle1 = "judge_slide_fast_great_circle_1";
        public const string JudgeSlideFastGreatCircle2 = "judge_slide_fast_great_circle_2";
        public const string JudgeSlideFastGreatCircle3 = "judge_slide_fast_great_circle_3";
        public const string JudgeSlideFastGreatLine0 = "judge_slide_fast_great_line_0";
        public const string JudgeSlideFastGreatLine1 = "judge_slide_fast_great_line_1";
        public const string JudgeSlideFastGreatWifi0 = "judge_slide_fast_great_wifi_0";
        public const string JudgeSlideFastGreatWifi1 = "judge_slide_fast_great_wifi_1";
        public const string JudgeSlideLateGoodCircle0 = "judge_slide_late_good_circle_0";
        public const string JudgeSlideLateGoodCircle1 = "judge_slide_late_good_circle_1";
        public const string JudgeSlideLateGoodCircle2 = "judge_slide_late_good_circle_2";
        public const string JudgeSlideLateGoodCircle3 = "judge_slide_late_good_circle_3";
        public const string JudgeSlideLateGoodLine0 = "judge_slide_late_good_line_0";
        public const string JudgeSlideLateGoodLine1 = "judge_slide_late_good_line_1";
        public const string JudgeSlideLateGoodWifi0 = "judge_slide_late_good_wifi_0";
        public const string JudgeSlideLateGoodWifi1 = "judge_slide_late_good_wifi_1";
        public const string JudgeSlideLateGreatCircle0 = "judge_slide_late_great_circle_0";
        public const string JudgeSlideLateGreatCircle1 = "judge_slide_late_great_circle_1";
        public const string JudgeSlideLateGreatCircle2 = "judge_slide_late_great_circle_2";
        public const string JudgeSlideLateGreatCircle3 = "judge_slide_late_great_circle_3";
        public const string JudgeSlideLateGreatLine0 = "judge_slide_late_great_line_0";
        public const string JudgeSlideLateGreatLine1 = "judge_slide_late_great_line_1";
        public const string JudgeSlideLateGreatWifi0 = "judge_slide_late_great_wifi_0";
        public const string JudgeSlideLateGreatWifi1 = "judge_slide_late_great_wifi_1";
        public const string JudgeSlideLateMissCircle0 = "judge_slide_late_miss_circle_0";
        public const string JudgeSlideLateMissCircle1 = "judge_slide_late_miss_circle_1";
        public const string JudgeSlideLateMissCircle2 = "judge_slide_late_miss_circle_2";
        public const string JudgeSlideLateMissCircle3 = "judge_slide_late_miss_circle_3";
        public const string JudgeSlideLateMissLine0 = "judge_slide_late_miss_line_0";
        public const string JudgeSlideLateMissLine1 = "judge_slide_late_miss_line_1";
        public const string JudgeSlideLateMissWifi0 = "judge_slide_late_miss_wifi_0";
        public const string JudgeSlideLateMissWifi1 = "judge_slide_late_miss_wifi_1";
        public const string JudgeSlidePerfectCircle0Glowing = "judge_slide_perfect_circle_0_glowing";
        public const string JudgeSlidePerfectCircle1Glowing = "judge_slide_perfect_circle_1_glowing";
        public const string JudgeSlidePerfectCircle2Glowing = "judge_slide_perfect_circle_2_glowing";
        public const string JudgeSlidePerfectCircle3Glowing = "judge_slide_perfect_circle_3_glowing";
        public const string JudgeSlidePerfectLine0Glowing = "judge_slide_perfect_line_0_glowing";
        public const string JudgeSlidePerfectLine1Glowing = "judge_slide_perfect_line_1_glowing";
        public const string JudgeSlidePerfectWifi0Glowing = "judge_slide_perfect_wifi_0_glowing";
        public const string JudgeSlidePerfectWifi1Glowing = "judge_slide_perfect_wifi_1_glowing";
        public const string JudgeSlideFastGoodCircle0Glowing = "judge_slide_fast_good_circle_0_glowing";
        public const string JudgeSlideFastGoodCircle1Glowing = "judge_slide_fast_good_circle_1_glowing";
        public const string JudgeSlideFastGoodCircle2Glowing = "judge_slide_fast_good_circle_2_glowing";
        public const string JudgeSlideFastGoodCircle3Glowing = "judge_slide_fast_good_circle_3_glowing";
        public const string JudgeSlideFastGoodLine0Glowing = "judge_slide_fast_good_line_0_glowing";
        public const string JudgeSlideFastGoodLine1Glowing = "judge_slide_fast_good_line_1_glowing";
        public const string JudgeSlideFastGoodWifi0Glowing = "judge_slide_fast_good_wifi_0_glowing";
        public const string JudgeSlideFastGoodWifi1Glowing = "judge_slide_fast_good_wifi_1_glowing";
        public const string JudgeSlideFastGreatCircle0Glowing = "judge_slide_fast_great_circle_0_glowing";
        public const string JudgeSlideFastGreatCircle1Glowing = "judge_slide_fast_great_circle_1_glowing";
        public const string JudgeSlideFastGreatCircle2Glowing = "judge_slide_fast_great_circle_2_glowing";
        public const string JudgeSlideFastGreatCircle3Glowing = "judge_slide_fast_great_circle_3_glowing";
        public const string JudgeSlideFastGreatLine0Glowing = "judge_slide_fast_great_line_0_glowing";
        public const string JudgeSlideFastGreatLine1Glowing = "judge_slide_fast_great_line_1_glowing";
        public const string JudgeSlideFastGreatWifi0Glowing = "judge_slide_fast_great_wifi_0_glowing";
        public const string JudgeSlideFastGreatWifi1Glowing = "judge_slide_fast_great_wifi_1_glowing";
        public const string JudgeSlideLateGoodCircle0Glowing = "judge_slide_late_good_circle_0_glowing";
        public const string JudgeSlideLateGoodCircle1Glowing = "judge_slide_late_good_circle_1_glowing";
        public const string JudgeSlideLateGoodCircle2Glowing = "judge_slide_late_good_circle_2_glowing";
        public const string JudgeSlideLateGoodCircle3Glowing = "judge_slide_late_good_circle_3_glowing";
        public const string JudgeSlideLateGoodLine0Glowing = "judge_slide_late_good_line_0_glowing";
        public const string JudgeSlideLateGoodLine1Glowing = "judge_slide_late_good_line_1_glowing";
        public const string JudgeSlideLateGoodWifi0Glowing = "judge_slide_late_good_wifi_0_glowing";
        public const string JudgeSlideLateGoodWifi1Glowing = "judge_slide_late_good_wifi_1_glowing";
        public const string JudgeSlideLateGreatCircle0Glowing = "judge_slide_late_great_circle_0_glowing";
        public const string JudgeSlideLateGreatCircle1Glowing = "judge_slide_late_great_circle_1_glowing";
        public const string JudgeSlideLateGreatCircle2Glowing = "judge_slide_late_great_circle_2_glowing";
        public const string JudgeSlideLateGreatCircle3Glowing = "judge_slide_late_great_circle_3_glowing";
        public const string JudgeSlideLateGreatLine0Glowing = "judge_slide_late_great_line_0_glowing";
        public const string JudgeSlideLateGreatLine1Glowing = "judge_slide_late_great_line_1_glowing";
        public const string JudgeSlideLateGreatWifi0Glowing = "judge_slide_late_great_wifi_0_glowing";
        public const string JudgeSlideLateGreatWifi1Glowing = "judge_slide_late_great_wifi_1_glowing";
        public const string JudgeSlideLateMissCircle0Glowing = "judge_slide_late_miss_circle_0_glowing";
        public const string JudgeSlideLateMissCircle1Glowing = "judge_slide_late_miss_circle_1_glowing";
        public const string JudgeSlideLateMissCircle2Glowing = "judge_slide_late_miss_circle_2_glowing";
        public const string JudgeSlideLateMissCircle3Glowing = "judge_slide_late_miss_circle_3_glowing";
        public const string JudgeSlideLateMissLine0Glowing = "judge_slide_late_miss_line_0_glowing";
        public const string JudgeSlideLateMissLine1Glowing = "judge_slide_late_miss_line_1_glowing";
        public const string JudgeSlideLateMissWifi0Glowing = "judge_slide_late_miss_wifi_0_glowing";
        public const string JudgeSlideLateMissWifi1Glowing = "judge_slide_late_miss_wifi_1_glowing";
        public const string JudgeCircle = "judge_circle";
        public const string JudgeCircleGlow = "judge_circle_glow";
        public const string EachLine0 = "each_line_0";
        public const string EachLine1 = "each_line_1";
        public const string EachLine2 = "each_line_2";
        public const string EachLine3 = "each_line_3";

        public const string TapBurstPerfect = "tap_burst_perfect";
        public const string TapBurstGreat = "tap_burst_great";
        public const string TapBurstGood = "tap_burst_good";
        public const string ExTapBurstPerfect = "ex_tap_burst_perfect";
        public const string ExTapBurstGreat = "ex_tap_burst_great";
        public const string ExTapBurstGood = "ex_tap_burst_good";
        public const string HoldBurstPerfect = "hold_burst_perfect";
        public const string HoldBurstGreat = "hold_burst_great";
        public const string HoldBurstGood = "hold_burst_good";
        public const string TapHoldRipplePerfect = "tap_hold_ripple_perfect";
        public const string TapHoldRippleGreat = "tap_hold_ripple_great";
        public const string TapHoldRippleGood = "tap_hold_ripple_good";
        public const string BreakBurstPerfect = "break_burst_perfect";
        public const string BreakBurstGreat = "break_burst_great";
        public const string BreakBurstGood = "break_burst_good";
        public const string TouchBurstPerfect = "touch_burst_perfect";
        public const string TouchBurstGreat = "touch_burst_great";
        public const string TouchBurstGood = "touch_burst_good";
        public const string TouchHoldBurstPerfect = "touch_hold_burst_perfect";
        public const string TouchHoldBurstGreat = "touch_hold_burst_great";
        public const string TouchHoldBurstGood = "touch_hold_burst_good";
        public const string TouchHoldRipplePerfect = "touch_hold_ripple_perfect";
        public const string TouchHoldRippleGreat = "touch_hold_ripple_great";
        public const string TouchHoldRippleGood = "touch_hold_ripple_good";
        public const string JudgeTextPerfect = "judge_text_perfect";
        public const string JudgeTextGreat = "judge_text_great";
        public const string JudgeTextGood = "judge_text_good";
        public const string JudgeTextMiss = "judge_text_miss";
        public const string JudgeTextBreak2600 = "judge_text_break_2600";
        public const string JudgeTextBreak2550 = "judge_text_break_2550";
        public const string JudgeTextBreak2500 = "judge_text_break_2500";
        public const string JudgeTextBreak2000 = "judge_text_break_2000";
        public const string JudgeTextBreak1500 = "judge_text_break_1500";
        public const string JudgeTextBreak1250 = "judge_text_break_1250";
        public const string JudgeTextBreak1000 = "judge_text_break_1000";
        public const string OffsetFast = "offset_fast";
        public const string OffsetLate = "offset_late";
        public const string AreaARipple = "area_a_ripple";
        public const string Fireworks = "fireworks";

        public const string SfxCue = "cue";
        public const string SfxPreparatoryBeat = "preparatory_beat";
        public const string SfxSlide = "slide";
        public const string SfxSlidedBreak = "slided_break";
        public const string SfxBreakExtra = "break_extra";
        public const string SfxBreakPerfect = "break_perfect";
        public const string SfxBreakGreat = "break_great";
        public const string SfxPerfect = "perfect";
        public const string SfxGreat = "great";
        public const string SfxGood = "good";
        public const string SfxEx = "ex";
        public const string SfxBreakSlideLaunch = "break_slide_launch";
        public const string SfxTouchFireworks = "touch_fireworks";
        public const string SfxTouch = "touch";
        public const string SfxTouchHold = "touch_hold";

        public static readonly IReadOnlyList<SkinTextureSpec> AllTextures = new[]
        {
            new SkinTextureSpec(Tap, SkinModule.Tap, 122, 122, 100f),
            new SkinTextureSpec(TapBreak, SkinModule.Tap, 122, 122, 100f),
            new SkinTextureSpec(TapBreakGlowing, SkinModule.Tap, 122, 122, 100f),
            new SkinTextureSpec(TapEach, SkinModule.Tap, 122, 122, 100f),
            new SkinTextureSpec(TapLine, SkinModule.Tap, 1080, 1080, 100f),
            new SkinTextureSpec(TapBreakLine, SkinModule.Tap, 1080, 1080, 100f),
            new SkinTextureSpec(TapEachLine, SkinModule.Tap, 1080, 1080, 100f),
            new SkinTextureSpec(TapEx, SkinModule.Tap, 128, 128, 100f),
            new SkinTextureSpec(Hold, SkinModule.Hold, 122, 200, 100f, new Vector2(0.5f, 0.5f), new Vector4(0f, 70f, 0f, 70f)),
            new SkinTextureSpec(HoldEach, SkinModule.Hold, 122, 200, 100f, new Vector2(0.5f, 0.5f), new Vector4(0f, 70f, 0f, 70f)),
            new SkinTextureSpec(HoldEachGlowing, SkinModule.Hold, 122, 200, 100f),
            new SkinTextureSpec(HoldGlowing, SkinModule.Hold, 122, 200, 100f),
            new SkinTextureSpec(HoldEndGlow, SkinModule.Hold, 64, 64, 100f),
            new SkinTextureSpec(HoldEachEndGlow, SkinModule.Hold, 64, 64, 100f),
            new SkinTextureSpec(HoldEx, SkinModule.Hold, 122, 200, 100f, new Vector2(0.5f, 0.5f), new Vector4(0f, 70f, 0f, 70f)),
            new SkinTextureSpec(HoldBreak, SkinModule.Hold, 122, 200, 100f, new Vector2(0.5f, 0.5f), new Vector4(0f, 70f, 0f, 70f)),
            new SkinTextureSpec(HoldBreakGlowing, SkinModule.Hold, 122, 200, 100f, new Vector2(0.5f, 0.5f), new Vector4(0f, 70f, 0f, 70f)),
            new SkinTextureSpec(HoldBreakEndGlow, SkinModule.Hold, 64, 64, 100f),
            new SkinTextureSpec(TouchClove, SkinModule.Touch, 112, 82, 100f, new Vector2(0.5f, 0.763889f)),
            new SkinTextureSpec(TouchCloveEach, SkinModule.Touch, 112, 82, 100f, new Vector2(0.5f, 0.763889f)),
            new SkinTextureSpec(TouchDot, SkinModule.Touch, 32, 32, 100f),
            new SkinTextureSpec(TouchDotEach, SkinModule.Touch, 32, 32, 100f),
            new SkinTextureSpec(TouchJustBorder, SkinModule.Touch, 128, 128, 100f),
            new SkinTextureSpec(TouchOverlapBorder, SkinModule.Touch, 228, 228, 100f),
            new SkinTextureSpec(TouchOverlapBorderLarge, SkinModule.Touch, 228, 228, 100f),
            new SkinTextureSpec(TouchOverlapBorderLargeEach, SkinModule.Touch, 228, 228, 100f),
            new SkinTextureSpec(TouchOverlapBorderEach, SkinModule.Touch, 228, 228, 100f),
            new SkinTextureSpec(TouchHoldClove0, SkinModule.TouchHold, 112, 82, 100f, new Vector2(0.5f, 0.76f)),
            new SkinTextureSpec(TouchHoldClove1, SkinModule.TouchHold, 112, 82, 100f, new Vector2(0.5f, 0.76f)),
            new SkinTextureSpec(TouchHoldClove2, SkinModule.TouchHold, 112, 82, 100f, new Vector2(0.5f, 0.76f)),
            new SkinTextureSpec(TouchHoldClove3, SkinModule.TouchHold, 112, 82, 100f, new Vector2(0.5f, 0.76f)),
            new SkinTextureSpec(TouchHoldProgressBorder, SkinModule.TouchHold, 211, 210, 100f),
            new SkinTextureSpec(Star, SkinModule.Star, 126, 126, 100f),
            new SkinTextureSpec(StarBreak, SkinModule.Star, 126, 126, 100f),
            new SkinTextureSpec(StarBreakGlowing, SkinModule.Star, 126, 126, 100f),
            new SkinTextureSpec(StarMultipleBreak, SkinModule.Star, 122, 126, 100f),
            new SkinTextureSpec(StarMultipleBreakGlowing, SkinModule.Star, 122, 126, 100f),
            new SkinTextureSpec(StarMultiple, SkinModule.Star, 122, 126, 100f),
            new SkinTextureSpec(StarMultipleEach, SkinModule.Star, 122, 126, 100f),
            new SkinTextureSpec(StarEach, SkinModule.Star, 126, 126, 100f),
            new SkinTextureSpec(StarLine, SkinModule.Star, 1080, 1080, 100f),
            new SkinTextureSpec(StarEx, SkinModule.Star, 126, 126, 100f),
            new SkinTextureSpec(StarMultipleEx, SkinModule.Star, 130, 134, 100f),
            new SkinTextureSpec(SlideArrow, SkinModule.Slide, 70, 94, 100f),
            new SkinTextureSpec(SlideArrowEach, SkinModule.Slide, 70, 94, 100f),
            new SkinTextureSpec(SlideWifiArrow0, SkinModule.Slide, 111, 68, 100f),
            new SkinTextureSpec(SlideWifiArrow1, SkinModule.Slide, 160, 90, 100f),
            new SkinTextureSpec(SlideWifiArrow2, SkinModule.Slide, 204, 110, 100f),
            new SkinTextureSpec(SlideWifiArrow3, SkinModule.Slide, 253, 136, 100f),
            new SkinTextureSpec(SlideWifiArrow4, SkinModule.Slide, 298, 154, 100f),
            new SkinTextureSpec(SlideWifiArrow5, SkinModule.Slide, 353, 179, 100f),
            new SkinTextureSpec(SlideWifiArrow6, SkinModule.Slide, 410, 205, 100f),
            new SkinTextureSpec(SlideWifiArrow7, SkinModule.Slide, 464, 226, 100f),
            new SkinTextureSpec(SlideWifiArrow8, SkinModule.Slide, 519, 251, 100f),
            new SkinTextureSpec(SlideWifiArrow9, SkinModule.Slide, 571, 271, 100f),
            new SkinTextureSpec(SlideWifiArrow10, SkinModule.Slide, 653, 313, 100f),
            new SkinTextureSpec(SlideWifiArrowEach0, SkinModule.Slide, 111, 68, 100f),
            new SkinTextureSpec(SlideWifiArrowEach1, SkinModule.Slide, 160, 90, 100f),
            new SkinTextureSpec(SlideWifiArrowEach2, SkinModule.Slide, 204, 110, 100f),
            new SkinTextureSpec(SlideWifiArrowEach3, SkinModule.Slide, 253, 136, 100f),
            new SkinTextureSpec(SlideWifiArrowEach4, SkinModule.Slide, 298, 154, 100f),
            new SkinTextureSpec(SlideWifiArrowEach5, SkinModule.Slide, 353, 179, 100f),
            new SkinTextureSpec(SlideWifiArrowEach6, SkinModule.Slide, 410, 205, 100f),
            new SkinTextureSpec(SlideWifiArrowEach7, SkinModule.Slide, 464, 226, 100f),
            new SkinTextureSpec(SlideWifiArrowEach8, SkinModule.Slide, 519, 251, 100f),
            new SkinTextureSpec(SlideWifiArrowEach9, SkinModule.Slide, 571, 271, 100f),
            new SkinTextureSpec(SlideWifiArrowEach10, SkinModule.Slide, 653, 313, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak0, SkinModule.Slide, 111, 68, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak1, SkinModule.Slide, 160, 90, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak2, SkinModule.Slide, 204, 110, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak3, SkinModule.Slide, 253, 136, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak4, SkinModule.Slide, 298, 154, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak5, SkinModule.Slide, 353, 179, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak6, SkinModule.Slide, 410, 205, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak7, SkinModule.Slide, 464, 226, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak8, SkinModule.Slide, 519, 251, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak9, SkinModule.Slide, 571, 271, 100f),
            new SkinTextureSpec(SlideWifiArrowBreak10, SkinModule.Slide, 653, 313, 100f),
            new SkinTextureSpec(SlideArrowBreak, SkinModule.Slide, 70, 94, 100f),
            new SkinTextureSpec(JudgeSlidePerfectCircle0, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.41173983f)),
            new SkinTextureSpec(JudgeSlidePerfectCircle1, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlidePerfectCircle2, SkinModule.Misc, 428, 140, 100f, new Vector2(0.9041823f, 0.42128146f)),
            new SkinTextureSpec(JudgeSlidePerfectCircle3, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11532462f, 0.5166979f)),
            new SkinTextureSpec(JudgeSlidePerfectLine0, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.639149f)),
            new SkinTextureSpec(JudgeSlidePerfectLine1, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.639149f)),
            new SkinTextureSpec(JudgeSlidePerfectWifi0, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlidePerfectWifi1, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideFastGoodCircle0, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11376407f, 0.41173983f)),
            new SkinTextureSpec(JudgeSlideFastGoodCircle1, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlideFastGoodCircle2, SkinModule.Misc, 428, 140, 100f, new Vector2(0.9041823f, 0.42128146f)),
            new SkinTextureSpec(JudgeSlideFastGoodCircle3, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11532462f, 0.5166979f)),
            new SkinTextureSpec(JudgeSlideFastGoodLine0, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.64224124f)),
            new SkinTextureSpec(JudgeSlideFastGoodLine1, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideFastGoodWifi0, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideFastGoodWifi1, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideFastGreatCircle0, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11376407f, 0.41651064f)),
            new SkinTextureSpec(JudgeSlideFastGreatCircle1, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.5190833f)),
            new SkinTextureSpec(JudgeSlideFastGreatCircle2, SkinModule.Misc, 428, 140, 100f, new Vector2(0.9041823f, 0.42128146f)),
            new SkinTextureSpec(JudgeSlideFastGreatCircle3, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlideFastGreatLine0, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideFastGreatLine1, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideFastGreatWifi0, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideFastGreatWifi1, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateGoodCircle0, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11376407f, 0.41412523f)),
            new SkinTextureSpec(JudgeSlideLateGoodCircle1, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90340203f, 0.51192707f)),
            new SkinTextureSpec(JudgeSlideLateGoodCircle2, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.41889605f)),
            new SkinTextureSpec(JudgeSlideLateGoodCircle3, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.5190833f)),
            new SkinTextureSpec(JudgeSlideLateGoodLine0, SkinModule.Misc, 428, 108, 100f, new Vector2(0.03729715f, 0.64224124f)),
            new SkinTextureSpec(JudgeSlideLateGoodLine1, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideLateGoodWifi0, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateGoodWifi1, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateGreatCircle0, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11376407f, 0.42366687f)),
            new SkinTextureSpec(JudgeSlideLateGreatCircle1, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.5166979f)),
            new SkinTextureSpec(JudgeSlideLateGreatCircle2, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.41889605f)),
            new SkinTextureSpec(JudgeSlideLateGreatCircle3, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11298379f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlideLateGreatLine0, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.64224124f)),
            new SkinTextureSpec(JudgeSlideLateGreatLine1, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideLateGreatWifi0, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateGreatWifi1, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateMissCircle0, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.41889605f)),
            new SkinTextureSpec(JudgeSlideLateMissCircle1, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlideLateMissCircle2, SkinModule.Misc, 428, 140, 100f, new Vector2(0.9041823f, 0.41651064f)),
            new SkinTextureSpec(JudgeSlideLateMissCircle3, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.5190833f)),
            new SkinTextureSpec(JudgeSlideLateMissLine0, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.6453334f)),
            new SkinTextureSpec(JudgeSlideLateMissLine1, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9439763f, 0.639149f)),
            new SkinTextureSpec(JudgeSlideLateMissWifi0, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateMissWifi1, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlidePerfectCircle0Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.41173983f)),
            new SkinTextureSpec(JudgeSlidePerfectCircle1Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlidePerfectCircle2Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.9041823f, 0.42128146f)),
            new SkinTextureSpec(JudgeSlidePerfectCircle3Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11532462f, 0.5166979f)),
            new SkinTextureSpec(JudgeSlidePerfectLine0Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.639149f)),
            new SkinTextureSpec(JudgeSlidePerfectLine1Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.639149f)),
            new SkinTextureSpec(JudgeSlidePerfectWifi0Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlidePerfectWifi1Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideFastGoodCircle0Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11376407f, 0.41173983f)),
            new SkinTextureSpec(JudgeSlideFastGoodCircle1Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlideFastGoodCircle2Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.9041823f, 0.42128146f)),
            new SkinTextureSpec(JudgeSlideFastGoodCircle3Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11532462f, 0.5166979f)),
            new SkinTextureSpec(JudgeSlideFastGoodLine0Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.64224124f)),
            new SkinTextureSpec(JudgeSlideFastGoodLine1Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideFastGoodWifi0Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideFastGoodWifi1Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideFastGreatCircle0Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11376407f, 0.41651064f)),
            new SkinTextureSpec(JudgeSlideFastGreatCircle1Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.5190833f)),
            new SkinTextureSpec(JudgeSlideFastGreatCircle2Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.9041823f, 0.42128146f)),
            new SkinTextureSpec(JudgeSlideFastGreatCircle3Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlideFastGreatLine0Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideFastGreatLine1Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideFastGreatWifi0Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideFastGreatWifi1Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateGoodCircle0Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11376407f, 0.41412523f)),
            new SkinTextureSpec(JudgeSlideLateGoodCircle1Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90340203f, 0.51192707f)),
            new SkinTextureSpec(JudgeSlideLateGoodCircle2Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.41889605f)),
            new SkinTextureSpec(JudgeSlideLateGoodCircle3Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.5190833f)),
            new SkinTextureSpec(JudgeSlideLateGoodLine0Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.03729715f, 0.64224124f)),
            new SkinTextureSpec(JudgeSlideLateGoodLine1Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideLateGoodWifi0Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateGoodWifi1Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateGreatCircle0Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11376407f, 0.42366687f)),
            new SkinTextureSpec(JudgeSlideLateGreatCircle1Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.5166979f)),
            new SkinTextureSpec(JudgeSlideLateGreatCircle2Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.41889605f)),
            new SkinTextureSpec(JudgeSlideLateGreatCircle3Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11298379f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlideLateGreatLine0Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.64224124f)),
            new SkinTextureSpec(JudgeSlideLateGreatLine1Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9424158f, 0.63605684f)),
            new SkinTextureSpec(JudgeSlideLateGreatWifi0Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateGreatWifi1Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateMissCircle0Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.41889605f)),
            new SkinTextureSpec(JudgeSlideLateMissCircle1Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.90496254f, 0.51431245f)),
            new SkinTextureSpec(JudgeSlideLateMissCircle2Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.9041823f, 0.41651064f)),
            new SkinTextureSpec(JudgeSlideLateMissCircle3Glowing, SkinModule.Misc, 428, 140, 100f, new Vector2(0.11454434f, 0.5190833f)),
            new SkinTextureSpec(JudgeSlideLateMissLine0Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.038077425f, 0.6453334f)),
            new SkinTextureSpec(JudgeSlideLateMissLine1Glowing, SkinModule.Misc, 428, 108, 100f, new Vector2(0.9439763f, 0.639149f)),
            new SkinTextureSpec(JudgeSlideLateMissWifi0Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeSlideLateMissWifi1Glowing, SkinModule.Misc, 668, 188, 100f),
            new SkinTextureSpec(JudgeCircle, SkinModule.Misc, 980, 980, 100f),
            new SkinTextureSpec(JudgeCircleGlow, SkinModule.Misc, 1100, 1100, 100f),
            new SkinTextureSpec(EachLine0, SkinModule.Misc, 980, 980, 100f),
            new SkinTextureSpec(EachLine1, SkinModule.Misc, 980, 980, 100f),
            new SkinTextureSpec(EachLine2, SkinModule.Misc, 980, 980, 100f),
            new SkinTextureSpec(EachLine3, SkinModule.Misc, 980, 980, 100f),
        };

        public static readonly IReadOnlyList<SkinEffectSpec> AllEffects = new[]
        {
            new SkinEffectSpec(TapBurstPerfect, SkinModule.Misc, "effects/burst_perfect.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TapBurstGreat, SkinModule.Misc, "effects/burst_great.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TapBurstGood, SkinModule.Misc, "effects/burst_good.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(ExTapBurstPerfect, SkinModule.Misc, "effects/burst_perfect.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(ExTapBurstGreat, SkinModule.Misc, "effects/burst_great.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(ExTapBurstGood, SkinModule.Misc, "effects/burst_good.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(HoldBurstPerfect, SkinModule.Misc, "effects/burst_perfect.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(HoldBurstGreat, SkinModule.Misc, "effects/burst_great.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(HoldBurstGood, SkinModule.Misc, "effects/burst_good.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TapHoldRipplePerfect, SkinModule.Misc, "effects/hold_ripple_perfect.pseq", 120f, new Vector2(3.072f, 3.072f), new Vector2(0.5f, 0.5f), true),
            new SkinEffectSpec(TapHoldRippleGreat, SkinModule.Misc, "effects/hold_ripple_great.pseq", 120f, new Vector2(3.072f, 3.072f), new Vector2(0.5f, 0.5f), true),
            new SkinEffectSpec(TapHoldRippleGood, SkinModule.Misc, "effects/hold_ripple_good.pseq", 120f, new Vector2(3.072f, 3.072f), new Vector2(0.5f, 0.5f), true),
            new SkinEffectSpec(BreakBurstPerfect, SkinModule.Misc, "effects/burst_break_perfect.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(BreakBurstGreat, SkinModule.Misc, "effects/burst_break_great.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(BreakBurstGood, SkinModule.Misc, "effects/burst_break_good.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TouchBurstPerfect, SkinModule.Misc, "effects/burst_perfect.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TouchBurstGreat, SkinModule.Misc, "effects/burst_great.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TouchBurstGood, SkinModule.Misc, "effects/burst_good.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TouchHoldBurstPerfect, SkinModule.Misc, "effects/burst_perfect.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TouchHoldBurstGreat, SkinModule.Misc, "effects/burst_great.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TouchHoldBurstGood, SkinModule.Misc, "effects/burst_good.pseq", 120f, new Vector2(3.6f, 3.6f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(TouchHoldRipplePerfect, SkinModule.Misc, "effects/hold_ripple_perfect.pseq", 120f, new Vector2(3.072f, 3.072f), new Vector2(0.5f, 0.5f), true),
            new SkinEffectSpec(TouchHoldRippleGreat, SkinModule.Misc, "effects/hold_ripple_great.pseq", 120f, new Vector2(3.072f, 3.072f), new Vector2(0.5f, 0.5f), true),
            new SkinEffectSpec(TouchHoldRippleGood, SkinModule.Misc, "effects/hold_ripple_good.pseq", 120f, new Vector2(3.072f, 3.072f), new Vector2(0.5f, 0.5f), true),
            new SkinEffectSpec(JudgeTextPerfect, SkinModule.Misc, "effects/judge_text_perfect.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextGreat, SkinModule.Misc, "effects/judge_text_great.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextGood, SkinModule.Misc, "effects/judge_text_good.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextMiss, SkinModule.Misc, "effects/judge_text_miss.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextBreak2600, SkinModule.Misc, "effects/judge_text_break_2600.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextBreak2550, SkinModule.Misc, "effects/judge_text_break_2550.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextBreak2500, SkinModule.Misc, "effects/judge_text_break_2500.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextBreak2000, SkinModule.Misc, "effects/judge_text_break_2000.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextBreak1500, SkinModule.Misc, "effects/judge_text_break_1500.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextBreak1250, SkinModule.Misc, "effects/judge_text_break_1250.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(JudgeTextBreak1000, SkinModule.Misc, "effects/judge_text_break_1000.pseq", 120f, new Vector2(3.125f, 1.5f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(OffsetFast, SkinModule.Misc, "effects/offset_fast.pseq", 120f, new Vector2(2.8225f, 1.3548f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(OffsetLate, SkinModule.Misc, "effects/offset_late.pseq", 120f, new Vector2(2.8225f, 1.3548f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(AreaARipple, SkinModule.Misc, "effects/area_a_ripple.pseq", 120f, new Vector2(3.2f, 3.2f), new Vector2(0.5f, 0.5f), false),
            new SkinEffectSpec(Fireworks, SkinModule.Misc, "effects/fireworks.pseq", 120f, new Vector2(11.892f, 11.892f), new Vector2(0.5f, 0.5f), false),
        };

        public static readonly IReadOnlyList<SkinSfxSpec> AllSfx = new[]
        {
            new SkinSfxSpec(SfxCue, "cue_sound.wav"),
            new SkinSfxSpec(SfxPreparatoryBeat, "preparatory_beat_sound.wav"),
            new SkinSfxSpec(SfxSlide, "slide_sound.wav"),
            new SkinSfxSpec(SfxSlidedBreak, "break_slide_slide_sound.wav"),
            new SkinSfxSpec(SfxBreakExtra, "break_extra_sound.wav"),
            new SkinSfxSpec(SfxBreakPerfect, "break_perfect_sound.wav"),
            new SkinSfxSpec(SfxBreakGreat, "break_great_sound.wav"),
            new SkinSfxSpec(SfxPerfect, "perfect_sound.wav"),
            new SkinSfxSpec(SfxGreat, "great_sound.wav"),
            new SkinSfxSpec(SfxGood, "good_sound.wav"),
            new SkinSfxSpec(SfxEx, "ex_sound.wav"),
            new SkinSfxSpec(SfxBreakSlideLaunch, "break_slide_launch_sound.wav"),
            new SkinSfxSpec(SfxTouchFireworks, "touch_fireworks.wav"),
            new SkinSfxSpec(SfxTouch, "touch.wav"),
            new SkinSfxSpec(SfxTouchHold, "touch_hold.wav"),
        };
    }
}

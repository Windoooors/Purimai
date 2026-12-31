using Game.Notes;
using Game.Notes.TapBasedNotes;
using UnityEngine;
using Touch = Game.Notes.TouchBasedNotes.Touch;
using TouchHold = Game.Notes.TouchBasedNotes.TouchHold;

namespace Game.Theming
{
    public static class SkinRuntimeBinder
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int GlowingTexId = Shader.PropertyToID("_GlowingTex");
        private static Material _fallbackSlideJudgeGlowMaterial;

        private static readonly string[] WifiNormalKeys =
        {
            SkinKeys.SlideWifiArrow0, SkinKeys.SlideWifiArrow1, SkinKeys.SlideWifiArrow2,
            SkinKeys.SlideWifiArrow3, SkinKeys.SlideWifiArrow4, SkinKeys.SlideWifiArrow5,
            SkinKeys.SlideWifiArrow6, SkinKeys.SlideWifiArrow7, SkinKeys.SlideWifiArrow8,
            SkinKeys.SlideWifiArrow9, SkinKeys.SlideWifiArrow10
        };

        private static readonly string[] WifiEachKeys =
        {
            SkinKeys.SlideWifiArrowEach0, SkinKeys.SlideWifiArrowEach1, SkinKeys.SlideWifiArrowEach2,
            SkinKeys.SlideWifiArrowEach3, SkinKeys.SlideWifiArrowEach4, SkinKeys.SlideWifiArrowEach5,
            SkinKeys.SlideWifiArrowEach6, SkinKeys.SlideWifiArrowEach7, SkinKeys.SlideWifiArrowEach8,
            SkinKeys.SlideWifiArrowEach9, SkinKeys.SlideWifiArrowEach10
        };

        private static readonly string[] WifiBreakKeys =
        {
            SkinKeys.SlideWifiArrowBreak0, SkinKeys.SlideWifiArrowBreak1, SkinKeys.SlideWifiArrowBreak2,
            SkinKeys.SlideWifiArrowBreak3, SkinKeys.SlideWifiArrowBreak4, SkinKeys.SlideWifiArrowBreak5,
            SkinKeys.SlideWifiArrowBreak6, SkinKeys.SlideWifiArrowBreak7, SkinKeys.SlideWifiArrowBreak8,
            SkinKeys.SlideWifiArrowBreak9, SkinKeys.SlideWifiArrowBreak10
        };

        private static readonly string[] TouchOverlapKeys =
        {
            SkinKeys.TouchOverlapBorder,
            SkinKeys.TouchOverlapBorderEach,
            SkinKeys.TouchOverlapBorderLarge,
            SkinKeys.TouchOverlapBorderLargeEach
        };

        private static readonly string[] TouchHoldCloveKeys =
        {
            SkinKeys.TouchHoldClove0,
            SkinKeys.TouchHoldClove1,
            SkinKeys.TouchHoldClove2,
            SkinKeys.TouchHoldClove3
        };

        private static readonly string[] EachLineKeys =
        {
            SkinKeys.EachLine0,
            SkinKeys.EachLine1,
            SkinKeys.EachLine2,
            SkinKeys.EachLine3
        };

        public static void EnsureSkinLoaded()
        {
            if (SkinRepository.IsInitialized)
                return;

            ThemeManager.Load();
            SkinRepository.ReloadActiveSkin();
        }

        public static void BindChartPlayer(ChartPlayer player)
        {
            if (player == null)
                return;

            EnsureSkinLoaded();

            if (player.judgeCircleSpriteRenderer != null)
                AssignSpritePreservingSize(
                    player.judgeCircleSpriteRenderer,
                    SkinRepository.GetSprite(SkinKeys.JudgeCircle));

            if (player.judgeCircleGlowSpriteRenderer != null)
            {
                var glowSprite = SkinRepository.GetSprite(SkinKeys.JudgeCircleGlow);
                AssignSpritePreservingSize(player.judgeCircleGlowSpriteRenderer, glowSprite);

                var mat = player.judgeCircleGlowSpriteRenderer.sharedMaterial;
                if (mat != null && glowSprite != null)
                    mat.SetTexture(MainTexId, glowSprite.texture);
            }
        }

        public static void BindNoteGenerator(NoteGenerator generator)
        {
            if (generator == null)
                return;

            EnsureSkinLoaded();

            generator.starSprite = SkinRepository.GetSprite(SkinKeys.Star);
            generator.eachStarSprite = SkinRepository.GetSprite(SkinKeys.StarEach);
            generator.breakStarSprite = SkinRepository.GetSprite(SkinKeys.StarBreak);
            generator.slideSprite = SkinRepository.GetSprite(SkinKeys.SlideArrow);
            generator.slideEachSprite = SkinRepository.GetSprite(SkinKeys.SlideArrowEach);
            generator.slideBreakSprite = SkinRepository.GetSprite(SkinKeys.SlideArrowBreak);

            generator.wifiSlideSprites = GetSprites(WifiNormalKeys);
            generator.wifiSlideEachSprites = GetSprites(WifiEachKeys);
            generator.wifiSlideBreakSprites = GetSprites(WifiBreakKeys);
            generator.touchOverlapBorderSprites = GetSprites(TouchOverlapKeys);
            generator.slideJudgeDisplaySprites = BuildSlideJudgeDisplayGroups();

            BindTapPrefabs(generator.tapPrefabs);
            BindHoldPrefabs(generator.holdPrefabs);
            BindEachLinePrefabs(generator.eachLinePrefabs);
            BindTouchPrefabs(generator.touchPrefabs);
            BindTouchHoldPrefabs(generator.touchHoldPrefabs);
            BindSlidePrefabs(generator);
        }

        public static void BindTapInstance(Tap tap, bool isEach, bool isStar, bool isDoubleStar)
        {
            if (tap == null)
                return;

            var lineKey = tap.isBreak
                ? SkinKeys.TapBreakLine
                : isEach
                    ? SkinKeys.TapEachLine
                    : isStar
                        ? SkinKeys.StarLine
                        : SkinKeys.TapLine;

            string bodyKey;
            string glowKey = null;
            if (isStar)
            {
                if (tap.isBreak)
                {
                    bodyKey = isDoubleStar ? SkinKeys.StarMultipleBreak : SkinKeys.StarBreak;
                    glowKey = isDoubleStar ? SkinKeys.StarMultipleBreakGlowing : SkinKeys.StarBreakGlowing;
                }
                else if (isEach)
                {
                    bodyKey = isDoubleStar ? SkinKeys.StarMultipleEach : SkinKeys.StarEach;
                }
                else
                {
                    bodyKey = isDoubleStar ? SkinKeys.StarMultiple : SkinKeys.Star;
                }
            }
            else
            {
                if (tap.isBreak)
                {
                    bodyKey = SkinKeys.TapBreak;
                    glowKey = SkinKeys.TapBreakGlowing;
                }
                else
                {
                    bodyKey = isEach ? SkinKeys.TapEach : SkinKeys.Tap;
                }
            }

            AssignSpritePreservingSize(tap.lineSpriteRenderer, SkinRepository.GetSprite(lineKey));
            AssignSpritePreservingSize(tap.tapSpriteRenderer, SkinRepository.GetSprite(bodyKey));

            if (glowKey != null && tap.tapSpriteRenderer != null && tap.tapSpriteRenderer.sharedMaterial != null)
            {
                var mat = tap.tapSpriteRenderer.sharedMaterial;
                mat.SetTexture(MainTexId, SkinRepository.GetTexture(bodyKey));
                mat.SetTexture(GlowingTexId, SkinRepository.GetTexture(glowKey));
            }

            if (tap.exSpriteRenderer != null)
            {
                var exKey = isStar
                    ? isDoubleStar ? SkinKeys.StarMultipleEx : SkinKeys.StarEx
                    : SkinKeys.TapEx;
                AssignSpritePreservingSize(tap.exSpriteRenderer, SkinRepository.GetSprite(exKey));
            }
        }

        public static void BindHoldInstance(Hold hold, bool isEach)
        {
            if (hold == null)
                return;

            string lineKey;
            string bodyKey;
            string glowKey;
            string endKey;

            if (hold.isBreak)
            {
                lineKey = SkinKeys.TapBreakLine;
                bodyKey = SkinKeys.HoldBreak;
                glowKey = SkinKeys.HoldBreakGlowing;
                endKey = SkinKeys.HoldBreakEndGlow;
            }
            else if (isEach)
            {
                lineKey = SkinKeys.TapEachLine;
                bodyKey = SkinKeys.HoldEach;
                glowKey = SkinKeys.HoldEachGlowing;
                endKey = SkinKeys.HoldEachEndGlow;
            }
            else
            {
                lineKey = SkinKeys.TapLine;
                bodyKey = SkinKeys.Hold;
                glowKey = SkinKeys.HoldGlowing;
                endKey = SkinKeys.HoldEndGlow;
            }

            AssignSpritePreservingSize(hold.lineSpriteRenderer, SkinRepository.GetSprite(lineKey));
            AssignSpritePreservingSize(hold.holdSpriteRenderer, SkinRepository.GetSprite(bodyKey));
            AssignSpritePreservingSize(hold.holdEndSpriteRenderer, SkinRepository.GetSprite(endKey));

            if (hold.holdSpriteRenderer != null && hold.holdSpriteRenderer.sharedMaterial != null)
            {
                var mat = hold.holdSpriteRenderer.sharedMaterial;
                mat.SetTexture(MainTexId, SkinRepository.GetTexture(bodyKey));
                mat.SetTexture(GlowingTexId, SkinRepository.GetTexture(glowKey));
            }

            if (hold.exSpriteRenderer != null)
                AssignSpritePreservingSize(hold.exSpriteRenderer, SkinRepository.GetSprite(SkinKeys.HoldEx));
        }

        public static void BindTouchInstance(Touch touch, bool isEach)
        {
            if (touch == null)
                return;

            var cloveSprite = SkinRepository.GetSprite(isEach ? SkinKeys.TouchCloveEach : SkinKeys.TouchClove);
            if (touch.touchSpriteRenderers != null)
                for (var i = 0; i < touch.touchSpriteRenderers.Length; i++)
                    AssignSpritePreservingSize(touch.touchSpriteRenderers[i], cloveSprite);

            AssignSpritePreservingSize(
                touch.dotSpriteRenderer,
                SkinRepository.GetSprite(isEach ? SkinKeys.TouchDotEach : SkinKeys.TouchDot));
            AssignSpritePreservingSize(
                touch.justBorder,
                SkinRepository.GetSprite(SkinKeys.TouchJustBorder));
            AssignSpritePreservingSize(
                touch.overlapIndicatingBorder,
                SkinRepository.GetSprite(SkinKeys.TouchOverlapBorder));
            AssignSpritePreservingSize(
                touch.overlapLargeIndicatingBorder,
                SkinRepository.GetSprite(SkinKeys.TouchOverlapBorderLarge));
        }

        public static void BindTouchHoldInstance(TouchHold touchHold, bool isEach)
        {
            if (touchHold == null)
                return;

            if (touchHold.touchSpriteRenderers != null)
                for (var i = 0; i < touchHold.touchSpriteRenderers.Length && i < TouchHoldCloveKeys.Length; i++)
                    AssignSpritePreservingSize(
                        touchHold.touchSpriteRenderers[i],
                        SkinRepository.GetSprite(TouchHoldCloveKeys[i]));

            AssignSpritePreservingSize(
                touchHold.dotSpriteRenderer,
                SkinRepository.GetSprite(isEach ? SkinKeys.TouchDotEach : SkinKeys.TouchDot));

            var borderSprite = SkinRepository.GetSprite(SkinKeys.TouchHoldProgressBorder);
            AssignSpritePreservingSize(touchHold.borderSpriteRenderer, borderSprite);
            if (touchHold.borderSpriteRenderer != null &&
                touchHold.borderSpriteRenderer.sharedMaterial != null &&
                borderSprite != null)
                touchHold.borderSpriteRenderer.sharedMaterial.SetTexture(MainTexId, borderSprite.texture);
        }

        private static void BindTapPrefabs(Tap[] prefabs)
        {
            if (prefabs == null)
                return;

            // Indices match NoteGenerator.GenerateTaps mapping:
            // 0: normal, 1: break, 2: star, 3: break star, 4: double star, 5: break double star,
            // 6: each, 7: each star, 8: each double star,
            // 9: normal ex, 10: each ex, 11: star ex, 12: each star ex, 13: double star ex, 14: each double star ex,
            // 15: break ex, 16: break star ex, 17: break double star ex
            bool[] eachFlags =
            {
                false, false, false, false, false, false,
                true, true, true,
                false, true, false, true, false, true,
                false, false, false
            };
            bool[] starFlags =
            {
                false, false, true, true, true, true,
                false, true, true,
                false, false, true, true, true, true,
                false, true, true
            };
            bool[] doubleFlags =
            {
                false, false, false, false, true, true,
                false, false, true,
                false, false, false, false, true, true,
                false, false, true
            };

            for (var i = 0; i < prefabs.Length && i < eachFlags.Length; i++)
                BindTapInstance(prefabs[i], eachFlags[i], starFlags[i], doubleFlags[i]);
        }

        private static void BindHoldPrefabs(Hold[] prefabs)
        {
            if (prefabs == null)
                return;

            // 0: normal, 1: each, 2: break, 3: normal ex, 4: each ex, 5: break ex
            bool[] eachFlags = { false, true, false, false, true, false };
            for (var i = 0; i < prefabs.Length && i < eachFlags.Length; i++)
                BindHoldInstance(prefabs[i], eachFlags[i]);
        }

        private static void BindEachLinePrefabs(EachLine[] prefabs)
        {
            if (prefabs == null)
                return;

            for (var i = 0; i < prefabs.Length && i < EachLineKeys.Length; i++)
            {
                if (prefabs[i] == null)
                    continue;

                var sr = prefabs[i].GetComponentInChildren<SpriteRenderer>(true);
                AssignSpritePreservingSize(sr, SkinRepository.GetSprite(EachLineKeys[i]));
            }
        }

        private static void BindTouchPrefabs(Touch[] prefabs)
        {
            if (prefabs == null)
                return;

            // 0: small normal, 1: small each, 2: large normal, 3: large each
            bool[] eachFlags = { false, true, false, true };
            for (var i = 0; i < prefabs.Length && i < eachFlags.Length; i++)
                BindTouchInstance(prefabs[i], eachFlags[i]);
        }

        private static void BindTouchHoldPrefabs(TouchHold[] prefabs)
        {
            if (prefabs == null)
                return;

            // 0: normal, 1: each
            bool[] eachFlags = { false, true };
            for (var i = 0; i < prefabs.Length && i < eachFlags.Length; i++)
                BindTouchHoldInstance(prefabs[i], eachFlags[i]);
        }

        private static void BindSlidePrefabs(NoteGenerator generator)
        {
            var glowShader = ResolveGlowWithTexturesShader(generator);

            if (generator.slideArrowPrefab != null)
            {
                var sr = generator.slideArrowPrefab.GetComponent<SpriteRenderer>();
                AssignSpritePreservingSize(sr, generator.slideSprite);
            }

            if (generator.breakSlideArrowPrefab != null)
            {
                var sr = generator.breakSlideArrowPrefab.GetComponent<SpriteRenderer>();
                AssignSpritePreservingSize(sr, generator.slideBreakSprite);
            }

            if (generator.wifiSlidePrefab != null)
            {
                EnsureGlowWithTexturesMaterial(generator.wifiSlidePrefab.judgeDisplaySpriteRenderer, glowShader);

                if (generator.wifiSlidePrefab.wifiStars != null)
                {
                    var star = generator.starSprite;
                    for (var i = 0; i < generator.wifiSlidePrefab.wifiStars.Length; i++)
                        if (generator.wifiSlidePrefab.wifiStars[i] != null)
                            AssignSpritePreservingSize(generator.wifiSlidePrefab.wifiStars[i].spriteRenderer, star);
                }
            }

            var data = generator.individualSlidePrefabs;
            if (data == null)
                return;

            BindIndividualSlideArray(data.cycleSlidePrefabs, generator.starSprite, glowShader);
            BindIndividualSlideArray(data.pqSlidePrefabs, generator.starSprite, glowShader);
            BindIndividualSlideArray(data.vSlidePrefabs, generator.starSprite, glowShader);
            BindIndividualSlideArray(data.lineSlidePrefabs, generator.starSprite, glowShader);
            BindIndividualSlideArray(data.bigVSlidePrefabs, generator.starSprite, glowShader);
            BindIndividualSlideArray(data.bigPqSlidePrefabs, generator.starSprite, glowShader);
            if (data.zsSlidePrefab != null)
            {
                EnsureGlowWithTexturesMaterial(data.zsSlidePrefab.judgeDisplaySpriteRenderer, glowShader);
                if (data.zsSlidePrefab.star != null)
                    AssignSpritePreservingSize(data.zsSlidePrefab.star.spriteRenderer, generator.starSprite);
            }
        }

        private static void BindIndividualSlideArray<T>(T[] slides, Sprite starSprite, Shader glowShader)
            where T : IndividualSlideBase
        {
            if (slides == null)
                return;

            for (var i = 0; i < slides.Length; i++)
            {
                if (slides[i] == null)
                    continue;

                EnsureGlowWithTexturesMaterial(slides[i].judgeDisplaySpriteRenderer, glowShader);
                if (slides[i].star != null)
                    AssignSpritePreservingSize(slides[i].star.spriteRenderer, starSprite);
            }
        }

        private static Shader ResolveGlowWithTexturesShader(NoteGenerator generator)
        {
            if (generator.holdPrefabs == null)
                return null;

            for (var i = 0; i < generator.holdPrefabs.Length; i++)
            {
                var hold = generator.holdPrefabs[i];
                if (hold != null &&
                    hold.holdSpriteRenderer != null &&
                    hold.holdSpriteRenderer.sharedMaterial != null)
                    return hold.holdSpriteRenderer.sharedMaterial.shader;
            }

            return null;
        }

        private static void EnsureGlowWithTexturesMaterial(SpriteRenderer renderer, Shader glowShader)
        {
            if (renderer == null || glowShader == null)
                return;

            if (renderer.sharedMaterial != null && renderer.sharedMaterial.shader == glowShader)
                return;

            if (_fallbackSlideJudgeGlowMaterial == null)
                _fallbackSlideJudgeGlowMaterial = new Material(glowShader)
                {
                    name = "SlideJudgeDisplayGlowRuntime"
                };

            renderer.sharedMaterial = _fallbackSlideJudgeGlowMaterial;
        }

        private static Sprite[] GetSprites(string[] keys)
        {
            var array = new Sprite[keys.Length];
            for (var i = 0; i < keys.Length; i++)
                array[i] = SkinRepository.GetSprite(keys[i]);
            return array;
        }

        private static NoteGenerator.SlideJudgeDisplayDataObject[] BuildSlideJudgeDisplayGroups()
        {
            return new[]
            {
                BuildSlideGroup("judge_slide_perfect"),
                BuildSlideGroup("judge_slide_fast_great"),
                BuildSlideGroup("judge_slide_fast_good"),
                BuildSlideGroup("judge_slide_late_great"),
                BuildSlideGroup("judge_slide_late_good"),
                BuildSlideGroup("judge_slide_late_miss")
            };
        }

        private static NoteGenerator.SlideJudgeDisplayDataObject BuildSlideGroup(string prefix)
        {
            return new NoteGenerator.SlideJudgeDisplayDataObject
            {
                normalSlideJudgeSprites = new[]
                {
                    SkinRepository.GetSprite(prefix + "_line_0"),
                    SkinRepository.GetSprite(prefix + "_line_1")
                },
                normalSlideJudgeGlowingTextures = new[]
                {
                    SkinRepository.GetTexture(prefix + "_line_0_glowing"),
                    SkinRepository.GetTexture(prefix + "_line_1_glowing")
                },
                circleSlideJudgeSprites = new[]
                {
                    SkinRepository.GetSprite(prefix + "_circle_0"),
                    SkinRepository.GetSprite(prefix + "_circle_1"),
                    SkinRepository.GetSprite(prefix + "_circle_2"),
                    SkinRepository.GetSprite(prefix + "_circle_3")
                },
                circleSlideJudgeGlowingTextures = new[]
                {
                    SkinRepository.GetTexture(prefix + "_circle_0_glowing"),
                    SkinRepository.GetTexture(prefix + "_circle_1_glowing"),
                    SkinRepository.GetTexture(prefix + "_circle_2_glowing"),
                    SkinRepository.GetTexture(prefix + "_circle_3_glowing")
                },
                wifiSlideJudgeSprites = new[]
                {
                    SkinRepository.GetSprite(prefix + "_wifi_0"),
                    SkinRepository.GetSprite(prefix + "_wifi_1")
                },
                wifiSlideJudgeGlowingTextures = new[]
                {
                    SkinRepository.GetTexture(prefix + "_wifi_0_glowing"),
                    SkinRepository.GetTexture(prefix + "_wifi_1_glowing")
                }
            };
        }

        private static void AssignSpritePreservingSize(SpriteRenderer renderer, Sprite sprite)
        {
            if (renderer == null || sprite == null)
                return;

            var savedSize = renderer.size;
            var isSimple = renderer.drawMode == SpriteDrawMode.Simple;
            renderer.sprite = sprite;
            if (!isSimple)
                renderer.size = savedSize;
        }
    }
}
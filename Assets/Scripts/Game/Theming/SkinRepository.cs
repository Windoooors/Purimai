using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Logger = Logging.Logger;
using Object = UnityEngine.Object;

namespace Game.Theming
{
    public sealed class RuntimeSkinSprite
    {
        public string SourceSignature;
        public Texture2D Texture;
        public Sprite Sprite;
    }

    public sealed class RuntimeSkinEffect
    {
        public string SourceSignature;
        public Texture2DArray Frames;
        public int FrameCount;
        public float Fps;
        public Vector2 WorldSize;
        public Vector2 Pivot;
        public bool Loop;
        public bool PremultipliedAlpha;

        public float Duration => Fps > 0f ? FrameCount / Fps : 0f;
    }

    public static class SkinRepository
    {
        private static readonly Dictionary<string, RuntimeSkinSprite> Sprites = new();
        private static readonly Dictionary<string, RuntimeSkinEffect> Effects = new();

        private static Sprite _unitQuadSprite;
        private static Texture2D _unitQuadTexture;
        private static Material _effectSharedMaterial;

        public static bool IsInitialized => Sprites.Count > 0;

        public static event Action OnSkinReloaded;

        public static Sprite GetSprite(string key)
        {
            return Sprites.TryGetValue(key, out var entry) ? entry.Sprite : null;
        }

        public static Texture2D GetTexture(string key)
        {
            return Sprites.TryGetValue(key, out var entry) ? entry.Texture : null;
        }

        public static RuntimeSkinEffect GetEffect(string key)
        {
            return Effects.TryGetValue(key, out var entry) ? entry : null;
        }

        public static Sprite GetUnitQuadSprite()
        {
            if (_unitQuadSprite != null)
                return _unitQuadSprite;

            _unitQuadTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "EffectUnitQuadTex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _unitQuadTexture.SetPixel(0, 0, Color.white);
            _unitQuadTexture.Apply(false, true);

            _unitQuadSprite = Sprite.Create(
                _unitQuadTexture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                1f,
                0,
                SpriteMeshType.FullRect);
            _unitQuadSprite.name = "EffectUnitQuadSprite";

            return _unitQuadSprite;
        }

        public static Material GetEffectSharedMaterial()
        {
            if (_effectSharedMaterial != null)
                return _effectSharedMaterial;

            var shader = Resources.Load<Shader>("Shaders/EffectSequenceArray");
            if (shader == null)
                shader = Shader.Find("Purimai/EffectSequenceArray");

            _effectSharedMaterial = new Material(shader)
            {
                name = "EffectSequenceSharedMaterial"
            };
            return _effectSharedMaterial;
        }

        public static void ReloadActiveSkin()
        {
            var moduleOwners = new ThemeData[SkinKeys.ModuleCount];
            for (var m = 0; m < SkinKeys.ModuleCount; m++)
            {
                var mask = 1 << m;
                ThemeData selected = null;
                for (var i = 0; i < ThemeManager.SkinDataList.Count; i++)
                {
                    var candidate = ThemeManager.SkinDataList[i];
                    if ((candidate.AppliedModules & mask) != 0)
                    {
                        selected = candidate;
                        break;
                    }
                }

                moduleOwners[m] = selected ?? ThemeManager.DefaultTheme;
            }

            ThemeManager.HoldColorRelatedHoldEffect =
                moduleOwners[(int)SkinModule.Hold].themeDataDto.HoldColorRelatedHoldEffect;
            ThemeManager.HasJudgeCircleColor =
                moduleOwners[(int)SkinModule.JudgeAndMisc].themeDataDto.HasJudgeCircleColor;

            var anyChanged = false;

            for (var i = 0; i < SkinKeys.AllTextures.Count; i++)
            {
                var spec = SkinKeys.AllTextures[i];
                var owner = moduleOwners[(int)spec.Module];
                if (LoadOrReuseSprite(spec, owner))
                    anyChanged = true;
            }

            for (var i = 0; i < SkinKeys.AllEffects.Count; i++)
            {
                var spec = SkinKeys.AllEffects[i];
                var owner = moduleOwners[(int)spec.Module];
                if (LoadOrReuseEffect(spec, owner))
                    anyChanged = true;
            }

            if (anyChanged)
                OnSkinReloaded?.Invoke();
        }

        private static bool LoadOrReuseSprite(in SkinTextureSpec spec, ThemeData owner)
        {
            var resolved = ResolveTextureSource(spec, owner);
            var signature = BuildSignature(resolved.Theme, resolved.RelativePath, resolved.Entry);

            if (Sprites.TryGetValue(spec.Key, out var existing) &&
                existing.Sprite != null &&
                existing.SourceSignature == signature)
                return false;

            var bytes = ReadSkinBytes(resolved.Theme, resolved.RelativePath);
            if (bytes == null && resolved.Theme != ThemeManager.DefaultTheme)
            {
                resolved = ResolveTextureSource(spec, ThemeManager.DefaultTheme);
                signature = BuildSignature(resolved.Theme, resolved.RelativePath, resolved.Entry);
                bytes = ReadSkinBytes(resolved.Theme, resolved.RelativePath);
            }

            if (bytes == null)
            {
                Logger.LogError($"Missing skin texture '{spec.Key}' at '{resolved.RelativePath}'.");
                return false;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "SkinTex_" + spec.Key,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            if (!texture.LoadImage(bytes, true))
            {
                Object.Destroy(texture);
                Logger.LogError($"Failed to decode PNG for skin texture '{spec.Key}'.");
                return false;
            }

            var entry = resolved.Entry;
            var scaleX = spec.DefaultWidth > 0 ? texture.width / (float)spec.DefaultWidth : 1f;
            var scaleY = spec.DefaultHeight > 0 ? texture.height / (float)spec.DefaultHeight : 1f;

            var ppu = entry?.PixelsPerUnit ?? spec.PixelsPerUnit * scaleX;
            var pivot = entry?.Pivot is { Length: >= 2 }
                ? new Vector2(entry.Pivot[0], entry.Pivot[1])
                : spec.Pivot;
            var border = entry?.Border is { Length: >= 4 }
                ? new Vector4(entry.Border[0], entry.Border[1], entry.Border[2], entry.Border[3])
                : new Vector4(
                    spec.Border.x * scaleX,
                    spec.Border.y * scaleY,
                    spec.Border.z * scaleX,
                    spec.Border.w * scaleY);

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                pivot,
                ppu,
                0,
                SpriteMeshType.FullRect,
                border);
            sprite.name = "SkinSprite_" + spec.Key;

            if (existing != null)
            {
                if (existing.Sprite != null)
                    Object.Destroy(existing.Sprite);
                if (existing.Texture != null)
                    Object.Destroy(existing.Texture);
            }

            Sprites[spec.Key] = new RuntimeSkinSprite
            {
                SourceSignature = signature,
                Texture = texture,
                Sprite = sprite
            };

            return true;
        }

        private static bool LoadOrReuseEffect(in SkinEffectSpec spec, ThemeData owner)
        {
            var resolved = ResolveEffectSource(spec, owner);
            var signature = BuildEffectSignature(resolved.Theme, resolved.RelativePath, resolved.Entry);

            if (Effects.TryGetValue(spec.Key, out var existing) &&
                existing.Frames != null &&
                existing.SourceSignature == signature)
                return false;

            var bytes = ReadSkinBytes(resolved.Theme, resolved.RelativePath);
            if (bytes == null && resolved.Theme != ThemeManager.DefaultTheme)
            {
                resolved = ResolveEffectSource(spec, ThemeManager.DefaultTheme);
                signature = BuildEffectSignature(resolved.Theme, resolved.RelativePath, resolved.Entry);
                bytes = ReadSkinBytes(resolved.Theme, resolved.RelativePath);
            }

            if (bytes == null)
            {
                Logger.LogError($"Missing PSEQ effect '{spec.Key}' at '{resolved.RelativePath}'.");
                return false;
            }

            Texture2DArray textureArray;
            PseqHeader header;
            try
            {
                textureArray = PseqFile.LoadTextureArray(bytes, "SkinPseq_" + spec.Key, out header);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to load PSEQ effect '{spec.Key}': {ex.Message}");
                if (resolved.Theme == ThemeManager.DefaultTheme)
                    return false;

                resolved = ResolveEffectSource(spec, ThemeManager.DefaultTheme);
                signature = BuildEffectSignature(resolved.Theme, resolved.RelativePath, resolved.Entry);
                bytes = ReadSkinBytes(resolved.Theme, resolved.RelativePath);
                if (bytes == null)
                    return false;

                textureArray = PseqFile.LoadTextureArray(bytes, "SkinPseq_" + spec.Key, out header);
            }

            var entry = resolved.Entry;
            var fps = entry?.Fps is > 0f ? entry.Fps.Value : spec.DefaultFps;
            var worldSize = entry?.WorldSize is { Length: >= 2 }
                ? new Vector2(entry.WorldSize[0], entry.WorldSize[1])
                : spec.DefaultWorldSize;
            var pivot = entry?.Pivot is { Length: >= 2 }
                ? new Vector2(entry.Pivot[0], entry.Pivot[1])
                : spec.DefaultPivot;
            var loop = entry?.Loop ?? spec.DefaultLoop;

            if (existing?.Frames != null)
                Object.Destroy(existing.Frames);

            Effects[spec.Key] = new RuntimeSkinEffect
            {
                SourceSignature = signature,
                Frames = textureArray,
                FrameCount = header.FrameCount,
                Fps = fps,
                WorldSize = worldSize,
                Pivot = pivot,
                Loop = loop,
                PremultipliedAlpha = header.IsPremultipliedAlpha
            };

            return true;
        }

        private static (ThemeData Theme, string RelativePath, SkinTextureEntryDto Entry) ResolveTextureSource(
            in SkinTextureSpec spec,
            ThemeData owner)
        {
            var entry = FindTextureEntry(owner.themeDataDto.Textures, spec.Key);
            var relPath = !string.IsNullOrWhiteSpace(entry?.Path) ? entry.Path : spec.DefaultRelativePath;

            if (SkinFileExists(owner, relPath))
                return (owner, relPath, entry);

            if (owner != ThemeManager.DefaultTheme)
            {
                var defaultEntry = FindTextureEntry(ThemeManager.DefaultTheme.themeDataDto.Textures, spec.Key);
                var defaultRel = !string.IsNullOrWhiteSpace(defaultEntry?.Path)
                    ? defaultEntry.Path
                    : spec.DefaultRelativePath;
                return (ThemeManager.DefaultTheme, defaultRel, defaultEntry);
            }

            return (owner, relPath, entry);
        }

        private static (ThemeData Theme, string RelativePath, SkinEffectEntryDto Entry) ResolveEffectSource(
            in SkinEffectSpec spec,
            ThemeData owner)
        {
            var entry = FindEffectEntry(owner.themeDataDto.Effects, spec.Key);
            var relPath = !string.IsNullOrWhiteSpace(entry?.Path) ? entry.Path : spec.DefaultRelativePath;

            if (SkinFileExists(owner, relPath))
                return (owner, relPath, entry);

            if (owner != ThemeManager.DefaultTheme)
            {
                var defaultEntry = FindEffectEntry(ThemeManager.DefaultTheme.themeDataDto.Effects, spec.Key);
                var defaultRel = !string.IsNullOrWhiteSpace(defaultEntry?.Path)
                    ? defaultEntry.Path
                    : spec.DefaultRelativePath;
                return (ThemeManager.DefaultTheme, defaultRel, defaultEntry);
            }

            return (owner, relPath, entry);
        }

        private static SkinTextureEntryDto FindTextureEntry(SkinTextureEntryDto[] entries, string key)
        {
            if (entries == null)
                return null;

            for (var i = 0; i < entries.Length; i++)
                if (entries[i] != null && entries[i].Key == key)
                    return entries[i];

            return null;
        }

        private static SkinEffectEntryDto FindEffectEntry(SkinEffectEntryDto[] entries, string key)
        {
            if (entries == null)
                return null;

            for (var i = 0; i < entries.Length; i++)
                if (entries[i] != null && entries[i].Key == key)
                    return entries[i];

            return null;
        }

        internal static bool SkinFileExists(ThemeData theme, string relativePath)
        {
            if (theme == null || string.IsNullOrWhiteSpace(relativePath))
                return false;

            if (theme.InStreamingAssets)
            {
                var streamingPath = CombineForwardSlash(theme.Path, relativePath);
                return BetterStreamingAssets.FileExists(streamingPath);
            }

            var fullPath = Path.Combine(theme.Path, relativePath);
            return File.Exists(fullPath);
        }

        internal static byte[] ReadSkinBytes(ThemeData theme, string relativePath)
        {
            if (!SkinFileExists(theme, relativePath))
                return null;

            if (theme.InStreamingAssets)
                return BetterStreamingAssets.ReadAllBytes(CombineForwardSlash(theme.Path, relativePath));

            return File.ReadAllBytes(Path.Combine(theme.Path, relativePath));
        }

        internal static string CombineForwardSlash(string left, string right)
        {
            var a = (left ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            var b = (right ?? string.Empty).Replace('\\', '/').TrimStart('/');
            return string.IsNullOrEmpty(a) ? b : a + "/" + b;
        }

        private static string BuildSignature(ThemeData theme, string relPath, SkinTextureEntryDto entry)
        {
            var ppu = entry?.PixelsPerUnit?.ToString("R") ?? "-";
            return $"{theme.InStreamingAssets}|{theme.Path}|{relPath}|{ppu}";
        }

        private static string BuildEffectSignature(ThemeData theme, string relPath, SkinEffectEntryDto entry)
        {
            var fps = entry?.Fps?.ToString("R") ?? "-";
            var ws = entry?.WorldSize is { Length: >= 2 } ? $"{entry.WorldSize[0]:R}x{entry.WorldSize[1]:R}" : "-";
            return $"{theme.InStreamingAssets}|{theme.Path}|{relPath}|{fps}|{ws}|{entry?.Loop}";
        }
    }
}

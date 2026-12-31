using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Game;
using MajSimai;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using UI.Settings;
using Logger = Logging.Logger;

namespace UI
{
    public class Maidata
    {
        public const int DefaultClockCount = 4;

        public static readonly HashSet<char> UsedCharacters = new();

        public readonly string Artist;
        public readonly float Bpm;
        public readonly Chart[] Charts;
        public readonly int ClockCount;
        public readonly string DirectoryPath;
        public readonly float FirstNoteTime;
        public readonly string Genre;
        public readonly bool IsUtage;
        public readonly string MaidataDirectoryName;
        public readonly string MaidataPath;
        public readonly string PvPath;
        public readonly string Title;

        private readonly string _songCoverPath;
        private readonly string _songPath;

        public DecodedImage BlurredSongCoverAsBackgroundDecodedImage;
        public DecodedImage BlurredSongCoverDecodedImage;
        public bool BlurredSongCoverGenerated;

        public DecodedImage BlurredSongCoverWithConstantRadiusDecodedImage;
        public bool CoverDataLoaded;
        public AudioHandlerBase SongAudioHandler;
        public DecodedImage SongCoverDecodedImage;
        public bool SongLoaded;

        private bool _generatingBlurredCover;
        private bool _isDisposed;

        public Maidata(string maidataPath, string songPath, string pvPath, string songCoverPath)
        {
            MaidataPath = maidataPath;
            DirectoryPath = Path.GetDirectoryName(maidataPath);
            MaidataDirectoryName = Path.GetFileNameWithoutExtension(DirectoryPath);
            _songPath = songPath;
            PvPath = pvPath;
            _songCoverPath = songCoverPath;

            using var stream = File.OpenRead(maidataPath);
            var metadata = SimaiParser.ParseMetadata(stream, SimaiParserOptions.Lenient);

            Title = !string.IsNullOrWhiteSpace(metadata.Title) ? metadata.Title.Trim() : "Unknown";
            Artist = !string.IsNullOrWhiteSpace(metadata.Artist) ? metadata.Artist.Trim() : "Unknown";
            var mainChartDesigner = !string.IsNullOrWhiteSpace(metadata.FinalDesigner)
                ? metadata.FinalDesigner.Trim()
                : "Unknown";
            Genre = TryGetCommandValue(metadata.Commands, "genre", out var genreValue) &&
                    !string.IsNullOrWhiteSpace(genreValue)
                ? genreValue.Trim()
                : "Unknown";

            var parsedWholeBpm = 0f;
            var hasWholeBpm = TryGetCommandValue(metadata.Commands, "wholebpm", out var wholeBpmValue) &&
                              float.TryParse(wholeBpmValue, NumberStyles.Float, CultureInfo.InvariantCulture,
                                  out parsedWholeBpm);
            Bpm = hasWholeBpm ? parsedWholeBpm : -1f;
            FirstNoteTime = metadata.Offset;
            ClockCount = TryGetCommandValue(metadata.Commands, "clock_count", out var clockCountValue) &&
                         int.TryParse(clockCountValue, NumberStyles.Integer, CultureInfo.InvariantCulture,
                             out var parsedClockCount)
                ? Math.Max(0, parsedClockCount)
                : DefaultClockCount;

            AddUsedCharacters(Title);
            AddUsedCharacters(Artist);
            AddUsedCharacters(mainChartDesigner);
            AddUsedCharacters(Genre);

            var chartList = new List<Chart>();
            var fumens = metadata.Fumens;
            var designers = metadata.Designers;
            var levels = metadata.Levels;

            for (var i = 0; i < fumens.Length; i++)
            {
                if (!HasChartContent(fumens[i]))
                    continue;

                var difficultyIndex = i + 1;
                var designer = !string.IsNullOrWhiteSpace(designers[i])
                    ? designers[i].Trim()
                    : mainChartDesigner;
                var level = !string.IsNullOrWhiteSpace(levels[i])
                    ? levels[i].Trim()
                    : "NaN";

                var chart = new Chart
                {
                    Designer = designer,
                    DifficultyString = level,
                    DifficultyIndex = difficultyIndex
                };

                if (i >= 6)
                    IsUtage = true;

                AddUsedCharacters(level);
                AddUsedCharacters(designer);

                chartList.Add(chart);
            }

            if (chartList.Count == 0)
            {
                Charts = Array.Empty<Chart>();
                return;
            }

            Charts = chartList.ToArray();

            if (!hasWholeBpm)
            {
                var foundBpm = 0f;
                for (var i = Charts.Length - 1; i >= 0; i--)
                {
                    var chartIndex = Charts[i].DifficultyIndex - 1;
                    if (TryReadInitialBpm(fumens[chartIndex], out var initialBpm))
                    {
                        foundBpm = initialBpm;
                        break;
                    }
                }

                Bpm = foundBpm;
            }
        }

        public bool IsLoadingCover { get; private set; }

        public SimaiChart ParseChart(int difficultyIndex)
        {
            if (string.IsNullOrEmpty(MaidataPath) || !File.Exists(MaidataPath))
                return SimaiChart.Empty;

            using var stream = File.OpenRead(MaidataPath);
            var metadata = SimaiParser.ParseMetadata(stream, SimaiParserOptions.Lenient);

            var chartIndex = difficultyIndex - 1;
            if ((uint)chartIndex >= (uint)metadata.Fumens.Length)
                return SimaiChart.Empty;

            var fumen = metadata.Fumens[chartIndex];
            if (!HasChartContent(fumen))
                return SimaiChart.Empty;

            var chartInfo = Charts.FirstOrDefault(x => x.DifficultyIndex == difficultyIndex);
            var level = chartInfo?.DifficultyString ?? metadata.Levels[chartIndex] ?? string.Empty;
            var designer = chartInfo?.Designer ?? metadata.Designers[chartIndex] ?? string.Empty;

            try
            {
                return SimaiParser.ParseChart(level, designer, fumen, SimaiParserOptions.Lenient);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to parse chart {difficultyIndex} of '{MaidataPath}': {ex.Message}");
                return SimaiChart.Empty;
            }
        }

        private static bool TryGetCommandValue(ReadOnlySpan<SimaiCommand> commands, string prefix, out string value)
        {
            value = string.Empty;

            for (var i = 0; i < commands.Length; i++)
            {
                var command = commands[i];
                if (!string.Equals(command.Prefix, prefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.IsNullOrWhiteSpace(command.Value))
                    continue;

                value = command.Value;
                return true;
            }

            return false;
        }

        private static bool HasChartContent(string fumen)
        {
            if (string.IsNullOrWhiteSpace(fumen))
                return false;

            var span = fumen.AsSpan();
            var i = 0;

            while (i < span.Length)
            {
                var c = span[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (c == '|' && i + 1 < span.Length && span[i + 1] == '|')
                {
                    var lineEnd = span.Slice(i + 2).IndexOf('\n');
                    if (lineEnd == -1)
                        return false;

                    i += lineEnd + 3;
                    continue;
                }

                if (c == 'E')
                {
                    var next = i + 1;
                    while (next < span.Length && char.IsWhiteSpace(span[next]))
                        next++;

                    if (next >= span.Length || span[next] < '0' || span[next] > '9')
                        return false;
                }

                return true;
            }

            return false;
        }

        private static bool TryReadInitialBpm(string fumen, out float bpm)
        {
            bpm = 0f;
            if (string.IsNullOrWhiteSpace(fumen))
                return false;

            var span = fumen.AsSpan();
            var i = 0;

            while (i < span.Length)
            {
                var c = span[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (c == '|' && i + 1 < span.Length && span[i + 1] == '|')
                {
                    var lineEnd = span.Slice(i + 2).IndexOf('\n');
                    if (lineEnd == -1)
                        return false;

                    i += lineEnd + 3;
                    continue;
                }

                if (c == '(')
                {
                    var closeIndex = span.Slice(i + 1).IndexOf(')');
                    if (closeIndex == -1)
                        return false;

                    var bpmSpan = span.Slice(i + 1, closeIndex).Trim();
                    return float.TryParse(bpmSpan, NumberStyles.Float, CultureInfo.InvariantCulture, out bpm);
                }

                if (c == '{')
                {
                    var closeIndex = span.Slice(i + 1).IndexOf('}');
                    if (closeIndex == -1)
                        return false;

                    i += closeIndex + 2;
                    continue;
                }

                if (c == '<')
                {
                    var closeIndex = span.Slice(i + 1).IndexOf('>');
                    if (closeIndex == -1)
                        return false;

                    i += closeIndex + 2;
                    continue;
                }

                break;
            }

            return false;
        }

        public void UnloadSongCover()
        {
            if (SongCoverDecodedImage == null)
            {
                CoverDataLoaded = false;
                return;
            }

            SongCoverDecodedImage.Dispose();
            SongCoverDecodedImage = null;
            CoverDataLoaded = false;
        }

        public void UnloadSong()
        {
            SongAudioHandler?.Dispose();

            SongAudioHandler = null;
            SongLoaded = false;
        }

        public void UnloadResources(bool keepSongCover = false)
        {
            SongAudioHandler?.Dispose();

            BlurredSongCoverAsBackgroundDecodedImage?.Dispose();
            BlurredSongCoverWithConstantRadiusDecodedImage?.Dispose();

            BlurredSongCoverDecodedImage?.Dispose();

            BlurredSongCoverWithConstantRadiusDecodedImage = null;
            BlurredSongCoverAsBackgroundDecodedImage = null;
            BlurredSongCoverDecodedImage = null;
            SongAudioHandler = null;

            BlurredSongCoverGenerated = false;
            SongLoaded = false;

            if (!keepSongCover)
                UnloadSongCover();
        }

        public void DisposeForDeletion()
        {
            _isDisposed = true;
            UnloadResources();
        }

        private static void AddUsedCharacters(string usedCharacters)
        {
            foreach (var character in usedCharacters) UsedCharacters.Add(character);
        }

        public void LoadSongCover(CancellationToken cancellationToken = default)
        {
            if (IsLoadingCover || _isDisposed || cancellationToken.IsCancellationRequested)
                return;

            IsLoadingCover = true;
            try
            {
                if (_isDisposed)
                    return;

                using var image = File.Exists(_songCoverPath)
                    ? Image.Load<Rgba32>(_songCoverPath)
                    : new Image<Rgba32>(50, 50, new Rgba32(0.5f, 0.5f, 0.5f));

                if (_isDisposed)
                    return;

                SongCoverDecodedImage = new DecodedImage(image);
                CoverDataLoaded = true;
            }
            finally
            {
                IsLoadingCover = false;
            }
        }

        public void LoadSongClip()
        {
            if (SongLoaded)
                return;

            SongAudioHandler = AudioHandlerBase.Create(_songPath);

            SongLoaded = true;
        }

        public AudioHandlerBase CreateSongAudioHandler(float speed = 1)
        {
            return AudioHandlerBase.Create(_songPath, speed);
        }

        public void GenerateBlurredCover()
        {
            if (_generatingBlurredCover || _isDisposed)
                return;

            if (BlurredSongCoverDecodedImage != null && BlurredSongCoverAsBackgroundDecodedImage != null)
                return;

            _generatingBlurredCover = true;

            using var image = File.Exists(_songCoverPath)
                ? Image.Load<Rgba32>(_songCoverPath)
                : new Image<Rgba32>(50, 50, new Rgba32(0.5f, 0.5f, 0.5f));
            using var transparentImage = new Image<Rgba32>(75, 75,
                new Rgba32(0, 0, 0, 0));

            image.Mutate(x => { x.Resize(50, 50); });

            var blurringLevel = SettingsPool.GetValue("blurred_cover");

            transparentImage.Mutate(x =>
            {
                x.DrawImage(image, new Point(
                    12, 12
                ), 1f);
                x.GaussianBlur(2);
            });

            BlurredSongCoverDecodedImage = new DecodedImage(transparentImage);

            using var copiedImage = image.Clone();

            image.Mutate(x => x.GaussianBlur(blurringLevel
                switch
                {
                    1 => 2,
                    2 => 5,
                    _ => 2
                }));

            copiedImage.Mutate(x => x.GaussianBlur(5));

            BlurredSongCoverAsBackgroundDecodedImage = new DecodedImage(image);
            BlurredSongCoverWithConstantRadiusDecodedImage = new DecodedImage(copiedImage);
            BlurredSongCoverGenerated = true;

            _generatingBlurredCover = false;
        }

        public class Chart
        {
            public string Designer;
            public int DifficultyIndex;
            public string DifficultyString;
        }
    }
}
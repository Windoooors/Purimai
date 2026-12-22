using System;
using System.Collections.Generic;
using MajSimai;
using UI.Settings;
using UnityEngine;

namespace Game.ChartManagement
{
    public class ChartLoader : MonoBehaviour
    {
        public static ChartLoader Instance;

        private void Awake()
        {
            Instance = this;
        }

        public NoteDataObject[] Parse(SimaiChart simaiChart, float firstNoteTime, float speed)
        {
            return ParseChart(simaiChart, firstNoteTime, speed);
        }

        public NoteDataObject[] Parse(string chartString, float firstNoteTime, float speed)
        {
            if (string.IsNullOrWhiteSpace(chartString))
                return Array.Empty<NoteDataObject>();

            SimaiChart simaiChart;
            try
            {
                simaiChart = SimaiParser.ParseChart(chartString, SimaiParserOptions.Lenient);
            }
            catch (Exception)
            {
                return Array.Empty<NoteDataObject>();
            }

            return ParseChart(simaiChart, firstNoteTime, speed);
        }

        public static NoteDataObject[] ParseChart(SimaiChart simaiChart, float firstNoteTime, float speed)
        {
            if (simaiChart == null || simaiChart.IsEmpty)
                return Array.Empty<NoteDataObject>();

            var firstNoteOffset = firstNoteTime + SettingsPool.GetValue("audio_delay") / 1000f;
            var noteTimings = simaiChart.NoteTimings;
            var noteList = new List<NoteDataObject>(noteTimings.Length);

            foreach (var timingPoint in noteTimings)
            {
                if (timingPoint.IsEmpty)
                    continue;

                var timingInSeconds = timingPoint.Timing + firstNoteOffset;
                var timing = (int)(timingInSeconds * 1000);
                var noteDataObject = new NoteDataObject(timingPoint, timing, timingInSeconds, speed);

                if (noteDataObject.HasNotes)
                    noteList.Add(noteDataObject);
            }

            return noteList.ToArray();
        }
    }

    public class NoteDataObject
    {
        public enum SlideType
        {
            RotateRight,
            RotateLeft,
            RotateMinorArc,
            Line,
            LittleV,
            BigV,
            S,
            Z,
            P,
            Q,
            BigP,
            BigQ,
            Wifi
        }

        public readonly HoldDataObject[] HoldDataObjects;
        public readonly SlideDataObject[] SlideDataObjects;
        public readonly TapDataObject[] TapDataObjects;
        public readonly int Timing;
        public readonly double TimingInSeconds;
        public readonly TouchDataObject[] TouchDataObjects;
        public readonly TouchHoldDataObject[] TouchHoldDataObjects;

        public NoteDataObject(SimaiTimingPoint timingPoint, int timing, double timingInSeconds, float speed)
        {
            Timing = (int)(timing / speed);
            TimingInSeconds = timingInSeconds / speed;

            var simaiNotes = timingPoint.Notes;
            var taps = new List<TapDataObject>();
            var slides = new List<SlideDataObject>();
            var holds = new List<HoldDataObject>();
            var touches = new List<TouchDataObject>();
            var touchHolds = new List<TouchHoldDataObject>();

            List<bool> suddenSlideFlags = null;
            if (!string.IsNullOrEmpty(timingPoint.RawContent) && timingPoint.RawContent.IndexOf('!') != -1)
                suddenSlideFlags = ExtractSuddenSlideFlags(timingPoint.RawContent);

            var slideByNoteIndex = new SlideDataObject[simaiNotes.Length];
            var slideOccurrenceIndex = 0;

            for (var i = 0; i < simaiNotes.Length; i++)
            {
                var note = simaiNotes[i];
                if (note.Type != SimaiNoteType.Slide)
                    continue;

                var currentSlideOccurrence = slideOccurrenceIndex++;
                if (note.IsMine)
                    continue;

                if (!IsValidButton(note.StartPosition))
                    continue;

                if (!TryParseSlideSegments(note.RawContent, note.StartPosition, out var individualSlides))
                    continue;

                var waitSeconds = note.SlideStartTime - timingPoint.Timing;
                if (!double.IsFinite(waitSeconds) || waitSeconds < 0)
                    waitSeconds = 0;

                var slideSeconds = note.SlideTime;
                if (!double.IsFinite(slideSeconds) || slideSeconds < 0)
                    slideSeconds = 0;

                var suddenlyAppears = suddenSlideFlags != null &&
                                      currentSlideOccurrence < suddenSlideFlags.Count &&
                                      suddenSlideFlags[currentSlideOccurrence];

                var slideDataObject = new SlideDataObject
                {
                    SuddenlyAppears = suddenlyAppears,
                    WaitDuration = (int)(waitSeconds * 1000 / speed),
                    SlideDuration = (int)(slideSeconds * 1000 / speed),
                    IsBreak = note.IsBreak,
                    IndividualSlides = individualSlides
                };

                slides.Add(slideDataObject);
                slideByNoteIndex[i] = slideDataObject;
            }

            foreach (var note in simaiNotes)
            {
                if (note.IsMine)
                    continue;

                switch (note.Type)
                {
                    case SimaiNoteType.Tap:
                    {
                        if (!IsValidButton(note.StartPosition))
                            break;

                        SlideDataObject lastRelatedSlide = null;
                        var relatedNotes = note.RelatedNotes;
                        if (relatedNotes.Length > 0)
                            for (var r = 0; r < relatedNotes.Length; r++)
                            {
                                var related = relatedNotes[r];
                                for (var s = 0; s < simaiNotes.Length; s++)
                                    if (ReferenceEquals(simaiNotes[s], related) && slideByNoteIndex[s] != null)
                                    {
                                        lastRelatedSlide = slideByNoteIndex[s];
                                        break;
                                    }
                            }

                        var sameHeadValidSlideCount = 0;
                        for (var s = 0; s < slides.Count; s++)
                            if (slides[s].IndividualSlides[0].From == note.StartPosition)
                                sameHeadValidSlideCount++;

                        var hasRelatedValidSlide = relatedNotes.Length > 0 && sameHeadValidSlideCount > 0;
                        var isStarHead = !note.IsTapHeadSlide && (note.IsForceStar || hasRelatedValidSlide);
                        var isNoSpinningStarHead = !note.IsTapHeadSlide && note.IsForceStar && !note.IsFakeRotate;
                        var isDoubleStarHead = isStarHead && hasRelatedValidSlide && sameHeadValidSlideCount > 1;
                        var rotateSpeed = lastRelatedSlide != null && lastRelatedSlide.SlideDuration > 0
                            ? 1000f / lastRelatedSlide.SlideDuration
                            : 0f;

                        taps.Add(new TapDataObject
                        {
                            IsBreak = note.IsBreak,
                            IsEx = note.IsEx,
                            Lane = note.StartPosition,
                            IsStarHead = isStarHead,
                            IsNoSpinningStarHead = isNoSpinningStarHead,
                            IsDoubleStarHead = isDoubleStarHead,
                            RotateSpeed = rotateSpeed
                        });
                        break;
                    }
                    case SimaiNoteType.Hold:
                    {
                        if (!IsValidButton(note.StartPosition))
                            break;

                        var holdSeconds = double.IsFinite(note.HoldTime) && note.HoldTime > 0 ? note.HoldTime : 0.0;
                        holds.Add(new HoldDataObject
                        {
                            HoldDuration = (int)(holdSeconds * 1000 / speed),
                            HoldDurationInSeconds = holdSeconds / speed,
                            Lane = note.StartPosition,
                            IsBreak = note.IsBreak,
                            IsEx = note.IsEx
                        });
                        break;
                    }
                    case SimaiNoteType.Touch:
                    {
                        if (!TryFormatTouchSensor(note.TouchArea, note.StartPosition, out var sensor))
                            break;

                        touches.Add(new TouchDataObject
                        {
                            Sensor = sensor,
                            WithFireworks = note.IsHanabi
                        });
                        break;
                    }
                    case SimaiNoteType.TouchHold:
                    {
                        if (!TryFormatTouchSensor(note.TouchArea, note.StartPosition, out var sensor))
                            break;

                        var holdSeconds = double.IsFinite(note.HoldTime) && note.HoldTime > 0 ? note.HoldTime : 0.0;
                        touchHolds.Add(new TouchHoldDataObject
                        {
                            HoldDuration = (int)(holdSeconds * 1000 / speed),
                            HoldDurationInSeconds = holdSeconds / speed,
                            Sensor = sensor,
                            WithFireworks = note.IsHanabi
                        });
                        break;
                    }
                }
            }

            TapDataObjects = taps.ToArray();
            SlideDataObjects = slides.ToArray();
            HoldDataObjects = holds.ToArray();
            TouchHoldDataObjects = touchHolds.ToArray();
            TouchDataObjects = touches.ToArray();
        }

        public bool HasNotes =>
            TapDataObjects.Length + HoldDataObjects.Length + SlideDataObjects.Length +
            TouchDataObjects.Length + TouchHoldDataObjects.Length > 0;

        private static bool IsValidButton(int button)
        {
            return button >= 1 && button <= 8;
        }

        private static bool TryFormatTouchSensor(char touchArea, int startPosition, out string sensor)
        {
            if (touchArea == 'C')
            {
                sensor = "C";
                return true;
            }

            if ((touchArea == 'A' || touchArea == 'B' || touchArea == 'D' || touchArea == 'E') &&
                IsValidButton(startPosition))
            {
                sensor = string.Concat(touchArea.ToString(), startPosition.ToString());
                return true;
            }

            sensor = string.Empty;
            return false;
        }

        private static bool TryParseSlideSegments(string rawContent, int startLane,
            out IndividualSlideDataObject[] segments)
        {
            segments = Array.Empty<IndividualSlideDataObject>();
            if (string.IsNullOrEmpty(rawContent) || rawContent.Length < 3 || !IsValidButton(startLane))
                return false;

            var index = 1;
            while (index < rawContent.Length && (rawContent[index] == 'f' || rawContent[index] == 'h'))
                index++;

            var list = new List<IndividualSlideDataObject>(2);
            var currentFrom = startLane;

            while (index < rawContent.Length)
            {
                if (rawContent[index] == '[')
                {
                    var closeBracket = rawContent.IndexOf(']', index + 1);
                    if (closeBracket == -1)
                        return false;

                    index = closeBracket + 1;
                    continue;
                }

                if (!TryReadSlideType(rawContent, ref index, out var slideType))
                    return false;

                if (slideType == SlideType.BigV)
                {
                    if (index + 1 >= rawContent.Length)
                        return false;

                    var mid = rawContent[index] - '0';
                    var end = rawContent[index + 1] - '0';
                    if (!IsValidButton(mid) || !IsValidButton(end))
                        return false;

                    list.Add(new IndividualSlideDataObject
                    {
                        Type = slideType,
                        From = currentFrom,
                        To = new[] { mid, end }
                    });

                    currentFrom = end;
                    index += 2;
                }
                else
                {
                    if (index >= rawContent.Length)
                        return false;

                    var end = rawContent[index] - '0';
                    if (!IsValidButton(end))
                        return false;

                    list.Add(new IndividualSlideDataObject
                    {
                        Type = slideType,
                        From = currentFrom,
                        To = new[] { end }
                    });

                    currentFrom = end;
                    index += 1;
                }
            }

            if (list.Count == 0)
                return false;

            segments = list.ToArray();
            return true;
        }

        private static bool TryReadSlideType(string text, ref int index, out SlideType slideType)
        {
            var c = text[index];
            if (index + 1 < text.Length)
            {
                var next = text[index + 1];
                if (c == 'p' && next == 'p')
                {
                    slideType = SlideType.BigP;
                    index += 2;
                    return true;
                }

                if (c == 'q' && next == 'q')
                {
                    slideType = SlideType.BigQ;
                    index += 2;
                    return true;
                }
            }

            switch (c)
            {
                case '<':
                    slideType = SlideType.RotateLeft;
                    index++;
                    return true;
                case '>':
                    slideType = SlideType.RotateRight;
                    index++;
                    return true;
                case '^':
                    slideType = SlideType.RotateMinorArc;
                    index++;
                    return true;
                case '-':
                    slideType = SlideType.Line;
                    index++;
                    return true;
                case 'v':
                    slideType = SlideType.LittleV;
                    index++;
                    return true;
                case 'V':
                    slideType = SlideType.BigV;
                    index++;
                    return true;
                case 's':
                    slideType = SlideType.S;
                    index++;
                    return true;
                case 'z':
                    slideType = SlideType.Z;
                    index++;
                    return true;
                case 'p':
                    slideType = SlideType.P;
                    index++;
                    return true;
                case 'q':
                    slideType = SlideType.Q;
                    index++;
                    return true;
                case 'w':
                case 'W':
                    slideType = SlideType.Wifi;
                    index++;
                    return true;
                default:
                    slideType = default;
                    return false;
            }
        }

        private static List<bool> ExtractSuddenSlideFlags(string rawTimingContent)
        {
            var result = new List<bool>();
            var span = rawTimingContent.AsSpan();

            while (true)
            {
                var slashIndex = span.IndexOf('/');
                var part = slashIndex == -1 ? span : span.Slice(0, slashIndex);

                if (!part.IsEmpty)
                {
                    var starIndex = part.IndexOf('*');
                    if (starIndex == -1)
                    {
                        if (LooksLikeAcceptedSlidePart(part, out var hasBang))
                            result.Add(hasBang);
                    }
                    else if (starIndex > 0)
                    {
                        var firstSubPart = part.Slice(0, starIndex);
                        if (LooksLikeAcceptedSlidePart(firstSubPart, out var groupHasBang))
                        {
                            result.Add(groupHasBang);

                            var rest = part.Slice(starIndex + 1);
                            while (true)
                            {
                                var nextStar = rest.IndexOf('*');
                                var subPart = nextStar == -1 ? rest : rest.Slice(0, nextStar);
                                if (!subPart.IsEmpty && LooksLikeContinuationSlidePart(subPart, out var subHasBang))
                                    result.Add(groupHasBang || subHasBang);

                                if (nextStar == -1)
                                    break;

                                rest = rest.Slice(nextStar + 1);
                            }
                        }
                    }
                }

                if (slashIndex == -1)
                    break;

                span = span.Slice(slashIndex + 1);
            }

            return result;
        }

        private static bool LooksLikeAcceptedSlidePart(ReadOnlySpan<char> noteSpan, out bool hasBang)
        {
            hasBang = false;
            var openBracket = noteSpan.IndexOf('[');
            var closeBracket = noteSpan.IndexOf(']');
            if (openBracket == -1 || closeBracket <= openBracket)
                return false;

            var hasSlideCodeEnd = noteSpan.IndexOf('K') != -1;
            var hasDigitStart = false;
            var slideStarted = false;

            for (var i = 0; i < noteSpan.Length; i++)
            {
                var c = noteSpan[i];
                if (!slideStarted && c == '!')
                {
                    hasBang = true;
                    continue;
                }

                if (c is 'x' or 'c' or '?' or '@' or '$' or 'b' or 'm')
                    continue;

                if (!hasDigitStart)
                {
                    if (c < '0' || c > '9')
                        return false;

                    hasDigitStart = true;
                    continue;
                }

                if (IsSlideMarkChar(c, hasSlideCodeEnd))
                    slideStarted = true;
            }

            return hasDigitStart && slideStarted;
        }

        private static bool LooksLikeContinuationSlidePart(ReadOnlySpan<char> subSpan, out bool hasBang)
        {
            hasBang = false;
            var openBracket = subSpan.IndexOf('[');
            var closeBracket = subSpan.IndexOf(']');
            if (openBracket == -1 || closeBracket <= openBracket)
                return false;

            var hasSlideCodeEnd = subSpan.IndexOf('K') != -1;
            var slideStarted = false;

            for (var i = 0; i < subSpan.Length; i++)
            {
                var c = subSpan[i];
                if (!slideStarted && c == '!')
                {
                    hasBang = true;
                    continue;
                }

                if (IsSlideMarkChar(c, hasSlideCodeEnd))
                    slideStarted = true;
            }

            return slideStarted;
        }

        private static bool IsSlideMarkChar(char c, bool hasSlideCodeEnd)
        {
            return c is '-' or '<' or '>' or 'K' or 'V' or '^' or 'p' or 'q' or 's' or 'v' or 'w' or 'z' ||
                   (hasSlideCodeEnd && c is 'A' or 'B' or 'C' or 'P' or 'Q');
        }

        public abstract class TapDataObjectBase
        {
            public bool IsBreak;
            public bool IsEx;
            public int Lane;
        }

        public abstract class TouchDataObjectBase
        {
            public string Sensor { get; set; }
            public bool WithFireworks { get; set; }
        }

        public class TapDataObject : TapDataObjectBase
        {
            public bool IsDoubleStarHead;
            public bool IsNoSpinningStarHead;
            public bool IsStarHead;

            public float RotateSpeed;
        }

        public class TouchDataObject : TouchDataObjectBase
        {
        }

        public class HoldDataObject : TapDataObjectBase
        {
            public int HoldDuration;
            public double HoldDurationInSeconds;
        }

        public class TouchHoldDataObject : TouchDataObjectBase
        {
            public int HoldDuration;
            public double HoldDurationInSeconds;
        }

        public class SlideDataObject
        {
            public IndividualSlideDataObject[] IndividualSlides;
            public bool IsBreak;
            public int SlideDuration;
            public bool SuddenlyAppears;
            public int WaitDuration;
        }

        public class IndividualSlideDataObject
        {
            public int From;
            public int[] To;
            public SlideType Type;
        }
    }
}
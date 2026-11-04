using Game.Notes;
using UI.InGame;

namespace UI.Result
{
    public enum AchievementType
    {
        Dx,
        Finale
    }

    public class SpecifiedNoteScoreboard
    {
        public SpecifiedNoteScoreboard()
        {
        }

        public SpecifiedNoteScoreboard(int totalCount, int criticalPerfectCount,
            int semiCriticalPerfectCount, int perfectCount, int greatCount, int semiGreatCount, int quarterGreatCount,
            int goodCount, int missCount)
        {
            TotalCount = totalCount;
            CriticalPerfectCount = criticalPerfectCount;
            SemiCriticalPerfectCount = semiCriticalPerfectCount;
            PerfectCount = perfectCount;
            GreatCount = greatCount;
            SemiGreatCount = semiGreatCount;
            QuarterGreatCount = quarterGreatCount;
            GoodCount = goodCount;
            MissCount = missCount;
        }

        public int TotalCount { get; set; }
        public int CurrentCount { get; private set; }
        public int CriticalPerfectCount { get; private set; }
        public int SemiCriticalPerfectCount { get; private set; }
        public int PerfectCount { get; private set; }
        public int GreatCount { get; private set; }
        public int SemiGreatCount { get; private set; }
        public int QuarterGreatCount { get; private set; }
        public int GoodCount { get; private set; }
        public int MissCount { get; private set; }

        public void Count(JudgeState judgeState)
        {
            switch (judgeState)
            {
                case JudgeState.CriticalPerfect:
                    CriticalPerfectCount++;
                    break;
                case JudgeState.SemiCriticalPerfect:
                    SemiCriticalPerfectCount++;
                    break;
                case JudgeState.Perfect:
                    PerfectCount++;
                    break;
                case JudgeState.Great:
                    GreatCount++;
                    break;
                case JudgeState.SemiGreat:
                    SemiGreatCount++;
                    break;
                case JudgeState.QuarterGreat:
                    QuarterGreatCount++;
                    break;
                case JudgeState.Good:
                    GoodCount++;
                    break;
                case JudgeState.Miss:
                    MissCount++;
                    break;
            }

            CurrentCount++;
            
            ScoreIndicator.Instance.UpdateText();
        }

        public int GetPerfectCount()
        {
            return PerfectCount + SemiCriticalPerfectCount + CriticalPerfectCount;
        }

        public int GetGreatCount()
        {
            return GreatCount + SemiGreatCount + QuarterGreatCount;
        }
    }

    public static class Scoreboard
    {
        public static int Combo;

        public static int FastCount;
        public static int LateCount;

        private static int _highestComboAfterReset;

        public static SpecifiedNoteScoreboard SlideCount = new();
        public static SpecifiedNoteScoreboard HoldCount = new();
        public static SpecifiedNoteScoreboard TapCount = new();
        public static SpecifiedNoteScoreboard BreakCount = new();

        public static int HighestCombo => Combo > _highestComboAfterReset ? Combo : _highestComboAfterReset;

        public static FcState GetFcState()
        {
            var totalCount = SlideCount.TotalCount + HoldCount.TotalCount + TapCount.TotalCount + BreakCount.TotalCount;
            var missCount = SlideCount.MissCount + HoldCount.MissCount + TapCount.MissCount + BreakCount.MissCount;
            var goodCount = SlideCount.GoodCount + HoldCount.GoodCount + TapCount.GoodCount + BreakCount.GoodCount;
            var greatCount = SlideCount.GreatCount + HoldCount.GreatCount + TapCount.GreatCount + BreakCount.GreatCount
                             + SlideCount.SemiGreatCount + HoldCount.SemiGreatCount + TapCount.SemiGreatCount +
                             BreakCount.SemiGreatCount
                             + SlideCount.QuarterGreatCount + HoldCount.QuarterGreatCount + TapCount.QuarterGreatCount +
                             BreakCount.QuarterGreatCount;
            var perfectCount = SlideCount.PerfectCount + HoldCount.PerfectCount + TapCount.PerfectCount +
                               BreakCount.PerfectCount +
                               SlideCount.SemiCriticalPerfectCount + HoldCount.SemiCriticalPerfectCount +
                               TapCount.SemiCriticalPerfectCount + BreakCount.SemiCriticalPerfectCount +
                               SlideCount.CriticalPerfectCount + HoldCount.CriticalPerfectCount +
                               TapCount.CriticalPerfectCount + BreakCount.CriticalPerfectCount;

            if (totalCount == 0)
                return FcState.None;

            if (missCount + goodCount + greatCount + perfectCount == 0)
                return FcState.None;

            if (missCount + goodCount + greatCount == 0)
                return FcState.Ap;
            if (missCount + goodCount == 0)
                return FcState.FcGold;
            if (missCount == 0)
                return FcState.Fc;

            return FcState.None;
        }

        public static void Reset()
        {
            SlideCount = new SpecifiedNoteScoreboard();
            HoldCount = new SpecifiedNoteScoreboard();
            TapCount = new SpecifiedNoteScoreboard();
            BreakCount = new SpecifiedNoteScoreboard();
            Combo = 0;
            _highestComboAfterReset = 0;
            FastCount = 0;
            LateCount = 0;
        }

        public static int GetTotalScore()
        {
            var score = BreakCount.TotalCount * 2600 + TapCount.TotalCount * 500 + HoldCount.TotalCount * 1000 +
                        SlideCount.TotalCount * 1500;

            return score;
        }

        public static int GetScore()
        {
            if (GetTotalScore() == 0)
                return 0;

            var score = BreakCount.CriticalPerfectCount * 2600 +
                        BreakCount.SemiCriticalPerfectCount * 2550 + BreakCount.PerfectCount * 2500 +
                        BreakCount.GreatCount * 2000 + BreakCount.SemiGreatCount * 1500 +
                        BreakCount.QuarterGreatCount * 1250 + BreakCount.GoodCount * 1000;

            score +=
                (TapCount.SemiCriticalPerfectCount + TapCount.CriticalPerfectCount + TapCount.PerfectCount) * 500 +
                (TapCount.GreatCount + TapCount.SemiGreatCount + TapCount.QuarterGreatCount) * 400 +
                TapCount.GoodCount * 250;

            score +=
                (HoldCount.SemiCriticalPerfectCount + HoldCount.CriticalPerfectCount + HoldCount.PerfectCount) * 1000 +
                (HoldCount.GreatCount + HoldCount.SemiGreatCount + HoldCount.QuarterGreatCount) * 800
                + HoldCount.GoodCount * 500;

            score += (SlideCount.SemiCriticalPerfectCount + SlideCount.CriticalPerfectCount + SlideCount.PerfectCount) *
                     1500 +
                     (SlideCount.GreatCount + SlideCount.SemiGreatCount + SlideCount.QuarterGreatCount) * 1200
                     + SlideCount.GoodCount * 750;

            return score;
        }

        public static (int deltaBasicScore, int extraScore) GetDeltaScore(AchievementType type)
        {
            if (GetTotalScore() == 0)
                return (0, 0);

            switch (type)
            {
                case AchievementType.Finale:
                    var deductedScore = BreakCount.CriticalPerfectCount * 100 +
                                        BreakCount.SemiCriticalPerfectCount * 50 +
                                        BreakCount.GreatCount * -500 + BreakCount.SemiGreatCount * -1000 +
                                        BreakCount.QuarterGreatCount * -1250 + BreakCount.GoodCount * -1500
                                        + BreakCount.MissCount * -2500;

                    deductedScore +=
                        (TapCount.GreatCount + TapCount.SemiGreatCount + TapCount.QuarterGreatCount) * -100 +
                        TapCount.GoodCount * -250 + TapCount.MissCount * -500;

                    deductedScore += (HoldCount.GreatCount + HoldCount.SemiGreatCount + HoldCount.QuarterGreatCount) *
                                     -200
                                     + HoldCount.GoodCount * -500 + HoldCount.MissCount * -1000;

                    deductedScore +=
                        (SlideCount.GreatCount + SlideCount.SemiGreatCount + SlideCount.QuarterGreatCount) * -300
                        + SlideCount.GoodCount * -750 + SlideCount.MissCount * -1500;

                    return (deductedScore, 0);
                case AchievementType.Dx:
                    var deductedBasicScore =
                        BreakCount.GreatCount * -500 + BreakCount.SemiGreatCount * -1000 +
                        BreakCount.QuarterGreatCount * -1250 + BreakCount.GoodCount * -1500
                        + BreakCount.MissCount * -2500;

                    deductedBasicScore +=
                        (TapCount.GreatCount + TapCount.SemiGreatCount + TapCount.QuarterGreatCount) * -100 +
                        TapCount.GoodCount * -250 + TapCount.MissCount * -500;

                    deductedBasicScore +=
                        (HoldCount.GreatCount + HoldCount.SemiGreatCount + HoldCount.QuarterGreatCount) *
                        -200
                        + HoldCount.GoodCount * -500 + HoldCount.MissCount * -1000;

                    deductedBasicScore +=
                        (SlideCount.GreatCount + SlideCount.SemiGreatCount + SlideCount.QuarterGreatCount) * -300
                        + SlideCount.GoodCount * -750 + SlideCount.MissCount * -1500;

                    var extraScore = BreakCount.CriticalPerfectCount * 100 +
                                     BreakCount.SemiCriticalPerfectCount * 75 + BreakCount.PerfectCount * 50
                                     + (BreakCount.GreatCount + BreakCount.SemiGreatCount +
                                        BreakCount.QuarterGreatCount) * 40
                                     + BreakCount.GoodCount * 30;

                    return (deductedBasicScore, extraScore);
            }

            return (0, 0);
        }

        public static int GetHighestExtraScore()
        {
            var score = BreakCount.TotalCount * 100;
            return score;
        }

        public static float GetDeltaAchievement(AchievementType type)
        {
            if (GetTotalScore() == 0)
                return -100;

            switch (type)
            {
                case AchievementType.Finale:
                    return GetDeltaScore(AchievementType.Finale).deltaBasicScore /
                        (float)(GetTotalScore() - GetHighestExtraScore()) * 100;
                case AchievementType.Dx:
                    var deltaScore = GetDeltaScore(AchievementType.Dx);

                    return deltaScore.deltaBasicScore / (float)(GetTotalScore() - GetHighestExtraScore()) * 100 +
                           deltaScore.extraScore / ((float)GetHighestExtraScore() == 0
                               ? 1
                               : (float)GetHighestExtraScore());
            }

            return 0;
        }

        public static float GetCurrentAchievement(AchievementType type)
        {
            if (GetTotalScore() == 0)
                return 0;

            var currentBasicAchievement = (BreakCount.CurrentCount * 2500 + TapCount.CurrentCount * 500 +
                                           HoldCount.CurrentCount * 1000 + SlideCount.CurrentCount * 1500) /
                (float)(GetTotalScore() - GetHighestExtraScore()) * 100;

            return currentBasicAchievement + GetDeltaAchievement(type);
        }

        public static void ResetCombo()
        {
            if (Combo > _highestComboAfterReset)
                _highestComboAfterReset = Combo;

            Combo = 0;
        }
    }
}
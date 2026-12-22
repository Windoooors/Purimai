using System;
using Game.NoteEffects;
using Game.Notes.TapBasedNotes;
using UI.Result;
using UI.Settings;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Notes
{
    [Serializable]
    public class JudgeSettings
    {
        public int criticalPerfectTiming;
        public int semiCriticalPerfectTiming;
        public int perfectTiming;
        public int greatTiming;
        public int semiGreatTiming;
        public int quarterGreatTiming;
        public int lateGoodTiming;
        public int fastGoodTiming;
    }

    public enum JudgeState
    {
        CriticalPerfect,
        SemiCriticalPerfect,
        Perfect,
        Great,
        SemiGreat,
        QuarterGreat,
        Good,
        Miss
    }

    public abstract class TapBasedNote : NoteBase
    {
        private static readonly int ShowGlowTriggerHash = Animator.StringToHash("ShowGlow");

        public int timing;
        public bool isEach;

        public SpriteRenderer lineSpriteRenderer;
        public Transform lineTransform;
        public int lane;
        public int indexInLane;

        public JudgeState judgeState;
        public bool isFast;

        [FormerlySerializedAs("judged")] public bool headJudged;

        protected GameObject NoteContentRoot;
        protected NoteGenerator NoteGenerator;
        protected TapJudgeDisplayHandler OffsetDisplayAnimator;

        protected int OnScreenTime;

        protected float Speed;

        private TapJudgeDisplayHandler _judgeDisplayAnimator;

        private int _judgeOffsetLevel;

        private void Start()
        {
            _judgeOffsetLevel = SettingsPool.GetValue("fast_late_display_level");

            NoteGenerator = NoteGenerator.Instance;
            var laneIndex = lane - 1;
            var endPoint = Lanes.Instance.endPoints[laneIndex];
            var startPoint = Lanes.Instance.startPoints[laneIndex];

            var onScreenTimeInSeconds = 4 / ((ChartPlayer.Instance.flowSpeed + 1) * 100 / 60);

            var distance = (endPoint.position - startPoint.position).magnitude;
            var speed = distance / onScreenTimeInSeconds;

            Speed = speed;
            OnScreenTime = (int)(onScreenTimeInSeconds * 1000);

            transform.position = Vector3.zero;
            transform.rotation = Lanes.Instance.startPoints[laneIndex].rotation;

            _judgeDisplayAnimator = JudgeDisplayManager.Instance.judgeDisplayAnimators[laneIndex];
            OffsetDisplayAnimator = JudgeDisplayManager.Instance.offsetDisplayAnimators[laneIndex];

            LateStart();

            NoteContentRoot = new GameObject("NoteContent");
            NoteContentRoot.transform.SetParent(transform);

            var children = transform.GetComponentsInChildren<Transform>();

            foreach (var child in children) child.parent = NoteContentRoot.transform;

            emergingTime = timing - OnScreenTime * 2;

            NoteContentRoot.SetActive(false);
        }

        public virtual void RegisterTapEvent()
        {
        }

        protected void PlayJudgeSound(bool isBreak, bool isEx, JudgeState state)
        {
            switch (state)
            {
                case JudgeState.CriticalPerfect:
                    switch (isBreak, isEx)
                    {
                        case (true, true):
                        {
                            SfxManager.Instance.PlayBreakCriticalPerfectSound();
                            SfxManager.Instance.PlayExSound();
                            break;
                        }
                        case (false, false):
                        {
                            SfxManager.Instance.PlayPerfectSound();
                            break;
                        }
                        case (false, true):
                        {
                            SfxManager.Instance.PlayExSound();
                            break;
                        }
                        case (true, false):
                        {
                            SfxManager.Instance.PlayBreakCriticalPerfectSound();
                            break;
                        }
                    }

                    break;
                case JudgeState.Perfect:
                case JudgeState.SemiCriticalPerfect:
                    switch (isBreak, isEx)
                    {
                        case (true, true):
                        {
                            SfxManager.Instance.PlayBreakPerfectSound();
                            SfxManager.Instance.PlayExSound();
                            break;
                        }
                        case (false, false):
                        {
                            SfxManager.Instance.PlayPerfectSound();
                            break;
                        }
                        case (false, true):
                        {
                            SfxManager.Instance.PlayExSound();
                            break;
                        }
                        case (true, false):
                        {
                            SfxManager.Instance.PlayBreakPerfectSound();
                            break;
                        }
                    }

                    break;
                case JudgeState.SemiGreat:
                case JudgeState.QuarterGreat:
                case JudgeState.Great:
                    switch (isBreak, isEx)
                    {
                        case (true, true):
                        {
                            SfxManager.Instance.PlayBreakGreatSound();
                            SfxManager.Instance.PlayExSound();
                            break;
                        }
                        case (false, false):
                        {
                            SfxManager.Instance.PlayGreatSound();
                            break;
                        }
                        case (false, true):
                        {
                            SfxManager.Instance.PlayExSound();
                            break;
                        }
                        case (true, false):
                        {
                            SfxManager.Instance.PlayBreakGreatSound();
                            break;
                        }
                    }

                    break;
                case JudgeState.Good:
                    switch (isBreak, isEx)
                    {
                        case (true, true):
                        {
                            SfxManager.Instance.PlayBreakGreatSound();
                            SfxManager.Instance.PlayExSound();
                            break;
                        }
                        case (false, false):
                        {
                            SfxManager.Instance.PlayGoodSound();
                            break;
                        }
                        case (false, true):
                        {
                            SfxManager.Instance.PlayExSound();
                            break;
                        }
                        case (true, false):
                        {
                            SfxManager.Instance.PlayBreakGreatSound();
                            break;
                        }
                    }

                    break;
            }
        }

        protected void PlayJudgeAnimation()
        {
            if (lineSpriteRenderer)
                lineSpriteRenderer.enabled = false;

            if (judgeState is not JudgeState.CriticalPerfect and not JudgeState.Miss)
                switch (_judgeOffsetLevel)
                {
                    case 0:
                        break;
                    case 1:
                        if (judgeState is not JudgeState.SemiCriticalPerfect and not JudgeState.Perfect)
                        {
                            OffsetDisplayAnimator.Show(isFast
                                ? TapJudgeDisplayHandler.ShowFastHash
                                : TapJudgeDisplayHandler.ShowLateHash);
                            if (isFast)
                                Scoreboard.FastCount++;
                            else
                                Scoreboard.LateCount++;
                        }

                        break;
                    case 2:
                        OffsetDisplayAnimator.Show(isFast
                            ? TapJudgeDisplayHandler.ShowFastHash
                            : TapJudgeDisplayHandler.ShowLateHash);
                        if (isFast)
                            Scoreboard.FastCount++;
                        else
                            Scoreboard.LateCount++;
                        break;
                    case 3:
                        if (this is Tap { isBreak: true } || this is Hold { isBreak: true })
                            if (judgeState is not JudgeState.SemiCriticalPerfect and not JudgeState.Perfect)
                            {
                                OffsetDisplayAnimator.Show(isFast
                                    ? TapJudgeDisplayHandler.ShowFastHash
                                    : TapJudgeDisplayHandler.ShowLateHash);
                                if (isFast)
                                    Scoreboard.FastCount++;
                                else
                                    Scoreboard.LateCount++;
                            }

                        break;
                    case 4:
                        if (this is Tap { isBreak: true } || this is Hold { isBreak: true })
                        {
                            OffsetDisplayAnimator.Show(isFast
                                ? TapJudgeDisplayHandler.ShowFastHash
                                : TapJudgeDisplayHandler.ShowLateHash);
                            if (isFast)
                                Scoreboard.FastCount++;
                            else
                                Scoreboard.LateCount++;
                        }

                        break;
                }

            {
                if (this is Tap { isBreak: true } || this is Hold { isBreak: true })
                    switch (judgeState)
                    {
                        case JudgeState.CriticalPerfect:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.Show2600Hash); break;
                        case JudgeState.SemiCriticalPerfect:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.Show2550Hash); break;
                        case JudgeState.Perfect:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.Show2500Hash); break;
                        case JudgeState.Great:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.Show2000Hash); break;
                        case JudgeState.SemiGreat:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.Show1500Hash); break;
                        case JudgeState.QuarterGreat:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.Show1250Hash); break;
                        case JudgeState.Good:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.Show1000Hash); break;
                        case JudgeState.Miss:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.ShowMissHash); break;
                    }
                else
                    switch (judgeState)
                    {
                        case JudgeState.Perfect or JudgeState.CriticalPerfect or JudgeState.SemiCriticalPerfect:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.ShowPerfectHash); break;
                        case JudgeState.Great or JudgeState.SemiGreat or JudgeState.QuarterGreat:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.ShowGreatHash); break;
                        case JudgeState.Good:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.ShowGoodHash); break;
                        case JudgeState.Miss:
                            _judgeDisplayAnimator.Show(TapJudgeDisplayHandler.ShowMissHash); break;
                    }
            }

            if (judgeState == JudgeState.Miss) return;
            AreaARipple.CancelByLane(lane);
            ChartPlayer.Instance.judgeCircleGlowAnimator.SetTrigger(ShowGlowTriggerHash);
        }

        protected static bool TryParseAreaALane(string sensorId, out int parsedLane)
        {
            if (sensorId is { Length: 2 } && sensorId[0] == 'A')
            {
                var digit = sensorId[1] - '0';
                if (digit is >= 1 and <= 8)
                {
                    parsedLane = digit;
                    return true;
                }
            }

            parsedLane = 0;
            return false;
        }

        protected virtual void LateStart()
        {
        }

        protected void GetTapOrLineTransform(ref TapOrLineTransform result)
        {
            var currentPosition = ChartPlayer.Instance.TimeInMilliseconds;

            var startEmergingTiming = timing - 2 * OnScreenTime;

            var startMovingTiming = timing - OnScreenTime;

            if (currentPosition < startEmergingTiming - 100 || currentPosition > timing + 200)
            {
                result.Shown = false;
                return;
            }

            if (currentPosition > startEmergingTiming && currentPosition < startMovingTiming)
            {
                var factor = 1 - (startMovingTiming - currentPosition) / OnScreenTime;

                result.Scale = factor * Vector3.one;
                result.Alpha = factor;
                result.PositionInLane = 0;
                result.Shown = true;

                return;
            }

            if (currentPosition >= startMovingTiming)
            {
                var factor = (currentPosition - startMovingTiming) / OnScreenTime;

                result.Scale = Vector3.one;
                result.Alpha = 1;
                result.PositionInLane = factor;
                result.Shown = true;

                return;
            }

            result.Scale = Vector3.zero;
            result.Alpha = 0;
            result.PositionInLane = 0;
            result.Shown = false;
        }

        public static (JudgeState, bool isFast, bool judged) GetJudgeState(float deltaTiming, bool isEx,
            JudgeSettings judgeSettings)
        {
            var absDeltaTiming = math.abs(deltaTiming);

            if (deltaTiming > judgeSettings.fastGoodTiming)
                return (JudgeState.Miss, false, false);

            if (deltaTiming < -judgeSettings.lateGoodTiming)
                return (JudgeState.Miss, false, false);


            var fast = deltaTiming > 0;

            if (isEx)
                return (JudgeState.CriticalPerfect, fast, true);

            var state = JudgeState.Miss;

            if ((absDeltaTiming <= judgeSettings.fastGoodTiming && absDeltaTiming > judgeSettings.quarterGreatTiming &&
                 fast)
                || (absDeltaTiming <= judgeSettings.lateGoodTiming &&
                    absDeltaTiming > judgeSettings.quarterGreatTiming && !fast))
                state = JudgeState.Good;
            if (absDeltaTiming <= judgeSettings.quarterGreatTiming && absDeltaTiming > judgeSettings.semiGreatTiming)
                state = JudgeState.QuarterGreat;
            if (absDeltaTiming <= judgeSettings.semiGreatTiming && absDeltaTiming > judgeSettings.greatTiming)
                state = JudgeState.SemiGreat;
            if (absDeltaTiming <= judgeSettings.greatTiming && absDeltaTiming > judgeSettings.perfectTiming)
                state = JudgeState.Great;
            if (absDeltaTiming <= judgeSettings.perfectTiming &&
                absDeltaTiming > judgeSettings.semiCriticalPerfectTiming)
                state = JudgeState.Perfect;
            if (absDeltaTiming <= judgeSettings.semiCriticalPerfectTiming &&
                absDeltaTiming > judgeSettings.criticalPerfectTiming)
                state = JudgeState.SemiCriticalPerfect;
            if (absDeltaTiming <= judgeSettings.criticalPerfectTiming)
                state = JudgeState.CriticalPerfect;

            return (state, fast, true);
        }

        protected struct TapOrLineTransform
        {
            public float Alpha;
            public float PositionInLane;
            public Vector3 Scale;

            public bool Shown;
        }
    }
}
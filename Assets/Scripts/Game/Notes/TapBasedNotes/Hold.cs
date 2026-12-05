using Game.NoteEffects;
using Game.Theming;
using UI.Result;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Notes.TapBasedNotes
{
    public class Hold : TapBasedNote
    {
        private static readonly int IntensityPropertyId = Shader.PropertyToID("_Intensity");

        public SpriteRenderer holdSpriteRenderer;
        public SpriteRenderer exSpriteRenderer;
        public Transform holdTransform;
        public Transform exTransform;
        public SpriteRenderer holdEndSpriteRenderer;
        public Transform holdEnd;

        public bool holdJudged;

        public int duration;

        public bool isBreak;
        public bool isEx;

        private bool _compensationApplied;
        private int _disappearTime;
        private float _distance;

        private bool _emerging;

        private bool _glowing;

        private float _grossHoldSize;
        private JudgeState _headJudgeState;
        private bool _holdDone;

        private JudgeState _holdTailJudgeState;

        private HoldTransform _holdTransformData;
        private float _initialHoldLength;
        private float _lastAppliedIntensity = float.NaN;
        private JudgeManager.JudgeAction _leaveJudgeAction;
        private bool _lineMoving;

        private MaterialPropertyBlock _materialPropertyBlock;
        private bool _moving;

        private int _nowEmergingTimePosition;
        private NoteEffectPhasingManager _phasingManager;

        private JudgeManager.JudgeAction _tapJudgeAction;
        private TapOrLineTransform _tapOrLineTransform;

        private void UpdateHoldGlowingEffect()
        {
            var value = _glowing
                ? _phasingManager.HoldGlowingPhase
                : _phasingManager.HoldNormalPhase;

            if (value.Equals(_lastAppliedIntensity))
                return;

            _lastAppliedIntensity = value;
            holdSpriteRenderer.GetPropertyBlock(_materialPropertyBlock);
            _materialPropertyBlock.SetFloat(IntensityPropertyId, value);

            holdSpriteRenderer.SetPropertyBlock(_materialPropertyBlock);
        }

        public override void ManualUpdate()
        {
            if (holdJudged) DisableManualUpdate();

            if (!ChartPlayer.Instance.isPlaying || holdJudged)
                return;

            GetHoldTransform(ref _holdTransformData);

            if (!_holdTransformData.Shown &&
                (holdJudged || ChartPlayer.Instance.TimeInMilliseconds < timing - 2 * OnScreenTime))
            {
                if (NoteContentRoot.activeSelf)
                    NoteContentRoot.SetActive(false);

                return;
            }

            if (_holdTransformData.Shown && !headJudged && !holdJudged && !NoteContentRoot.activeSelf)
                NoteContentRoot.SetActive(true);

            UpdateHoldGlowingEffect();

            if (ChartPlayer.Instance.TimeInMilliseconds > timing +
                ChartPlayer.Instance.tapJudgeSettings.lateGoodTiming +
                ChartPlayer.Instance.judgeDelay &&
                !headJudged)
            {
                headJudged = true;
                holdJudged = true;
                judgeState = JudgeState.Miss;

                if (isBreak)
                    Scoreboard.BreakCount.Count(JudgeState.Miss);
                else
                    Scoreboard.HoldCount.Count(JudgeState.Miss);

                Scoreboard.ResetCombo();

                PlayJudgeAnimation();

                holdSpriteRenderer.enabled = false;
                holdEndSpriteRenderer.enabled = false;

                _tapJudgeAction.Enabled = false;
                _leaveJudgeAction.Enabled = false;

                NoteContentRoot.SetActive(false);
            }

            if (ChartPlayer.Instance.TimeInMilliseconds >
                timing + duration &&
                headJudged && !holdJudged)
                ChartPlayer.Instance.holdRippleAnimators[lane - 1].Hide();

            if (ChartPlayer.Instance.TimeInMilliseconds >
                timing + duration + ChartPlayer.Instance.holdTailJudgeSettings.greatTiming +
                ChartPlayer.Instance.judgeDelay &&
                headJudged && !holdJudged)
            {
                holdJudged = true;
                _holdTailJudgeState = JudgeState.Good;
                judgeState = JudgeState.Good;

                PlayJudgeSound(false, false, JudgeState.Good);
                if (!isBreak)
                    Scoreboard.HoldCount.Count(JudgeState.Good);
                else
                    Scoreboard.BreakCount.Count(JudgeState.Good);

                PlayJudgeAnimation();

                holdSpriteRenderer.enabled = false;
                holdEndSpriteRenderer.enabled = false;

                _glowing = false;

                NoteContentRoot.SetActive(false);

                _leaveJudgeAction.Enabled = false;
            }

            holdTransform.position = Lanes.Instance.startPoints[lane - 1].position +
                                     (Lanes.Instance.endPoints[lane - 1].position -
                                      Lanes.Instance.startPoints[lane - 1].position) *
                                     _holdTransformData.PositionInLane;
            holdTransform.localScale = _holdTransformData.Scale;
            if (exTransform)
            {
                exTransform.localScale = _holdTransformData.Scale;
                exTransform.position = holdTransform.position;
            }

            var color = new Color(0.5f + 0.5f * _tapOrLineTransform.Alpha, 0.5f + 0.5f * _tapOrLineTransform.Alpha,
                0.5f + 0.5f * _tapOrLineTransform.Alpha, 0.3f + 0.7f * _tapOrLineTransform.Alpha);
            var alphaColor = new Color(1, 1, 1, _tapOrLineTransform.Alpha);
            holdSpriteRenderer.color = color;
            if (exSpriteRenderer)
                exSpriteRenderer.color = new Color(exSpriteRenderer.color.r, exSpriteRenderer.color.g,
                    exSpriteRenderer.color.b, color.a);
            lineSpriteRenderer.color = alphaColor;

            GetTapOrLineTransform(ref _tapOrLineTransform);

            lineTransform.localScale = (NoteGenerator.originCircleScale +
                                        (1 - NoteGenerator.originCircleScale) *
                                        (_holdTransformData.LinePositionInLane > 0
                                            ? _holdTransformData.LinePositionInLane
                                            : _tapOrLineTransform.PositionInLane))
                                       * Vector3.one;

            holdSpriteRenderer.size = new Vector2(holdSpriteRenderer.size.x, _holdTransformData.HoldSpriteLength);
            if (exSpriteRenderer)
                exSpriteRenderer.size = holdSpriteRenderer.size;

            holdEndSpriteRenderer.enabled = _holdTransformData.TailDotShown;
            holdEndSpriteRenderer.transform.position = Lanes.Instance.startPoints[lane - 1].position +
                                                       (Lanes.Instance.endPoints[lane - 1].position -
                                                        Lanes.Instance.startPoints[lane - 1].position) *
                                                       _holdTransformData.TailDotPositionInLane;
        }

        private void GetHoldTransform(ref HoldTransform result)
        {
            var currentPosition = ChartPlayer.Instance.TimeInMilliseconds;

            var startEmergingTiming = timing - 2 * OnScreenTime;
            var startMovingTiming = timing - OnScreenTime;

            if (currentPosition < startEmergingTiming - 100 || currentPosition > timing + duration + 100)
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
                result.HoldSpriteLength = _initialHoldLength;
                result.Shown = true;
                result.TailDotShown = false;

                return;
            }

            result.Scale = Vector3.one;
            result.Alpha = 1;
            result.Shown = false;

            if (currentPosition >= startMovingTiming)
            {
                result.Shown = true;

                var totalHoldLength = duration * Speed / 1000f;
                var laneLength = (Lanes.Instance.endPoints[lane - 1].position -
                                  Lanes.Instance.startPoints[lane - 1].position).magnitude;

                if (currentPosition - startMovingTiming <= duration)
                {
                    result.HoldSpriteLength =
                        _initialHoldLength + totalHoldLength * (currentPosition - startMovingTiming) / duration;

                    if (result.HoldSpriteLength - _initialHoldLength > laneLength)
                        result.HoldSpriteLength = laneLength + _initialHoldLength;

                    result.TailDotShown = false;

                    result.PositionInLane = (result.HoldSpriteLength - _initialHoldLength) / 2 / laneLength;
                }

                if (currentPosition - startMovingTiming > duration && currentPosition < timing)
                {
                    result.TailDotShown = true;

                    var movableLength = laneLength - totalHoldLength;

                    var position = movableLength * ((currentPosition - startMovingTiming - duration) /
                                                    (OnScreenTime - duration)) + totalHoldLength / 2;

                    result.PositionInLane = position / laneLength;

                    result.HoldSpriteLength = totalHoldLength + _initialHoldLength;

                    result.TailDotPositionInLane = (currentPosition - startMovingTiming - duration) / OnScreenTime;
                }

                var startShrinkingTiming = timing + (totalHoldLength > laneLength ? duration - OnScreenTime : 0);

                if (currentPosition >= startShrinkingTiming)
                {
                    result.TailDotShown = true;

                    var maxHoldLength = (totalHoldLength > laneLength ? laneLength : totalHoldLength) +
                                        _initialHoldLength;

                    var position = laneLength - (maxHoldLength - _initialHoldLength) / 2 +
                                   (currentPosition - startShrinkingTiming) * Speed / 1000f / 2;

                    result.PositionInLane = position / laneLength;

                    result.HoldSpriteLength = maxHoldLength - (currentPosition - startShrinkingTiming) * Speed / 1000f;

                    result.TailDotPositionInLane =
                        (currentPosition - startShrinkingTiming + (duration > OnScreenTime
                            ? 0
                            : OnScreenTime - duration)) / OnScreenTime;
                }

                if (currentPosition >= timing && currentPosition < timing + duration)
                    result.LinePositionInLane = 1;

                if (currentPosition >= timing + duration)
                {
                    result.PositionInLane = (laneLength + (currentPosition - timing - duration) / 1000f * Speed) /
                                            laneLength;
                    result.HoldSpriteLength = _initialHoldLength;

                    result.LinePositionInLane =
                        1 + (currentPosition - timing - duration) / 1000f * Speed / laneLength;
                }
            }
        }

        public override void RegisterTapEvent()
        {
            var tapJudgeSettings = ChartPlayer.Instance.tapJudgeSettings;
            var holdTailJudgeSettings = ChartPlayer.Instance.holdTailJudgeSettings;

            JudgeManager.Instance.RegisterTap(timing - 100 - tapJudgeSettings.fastGoodTiming,
                timing + 100 + tapJudgeSettings.lateGoodTiming, JudgeHead, out _tapJudgeAction);

            JudgeManager.Instance.RegisterLeave(timing - 100 - tapJudgeSettings.fastGoodTiming,
                timing + duration + 100 + holdTailJudgeSettings.lateGoodTiming, OnLeave, out _leaveJudgeAction);
        }

        public override void AddAutoPlayKeyFrame()
        {
            var list = AutoPlayer.KeyFrameManager.GetKeyFrames($"A{lane}");

            list.Add(new AutoPlayKeyFrame(AutoPlayKeyFrame.Type.PressDown, timing)
            {
                HoldNote = true
            });
            list.Add(new AutoPlayKeyFrame(AutoPlayKeyFrame.Type.PressUp, timing + (duration < 20 ? 20 : duration))
            {
                HoldNote = true
            });
        }

        private void JudgeHead(object sender, TouchEventArgs e)
        {
            if (!TryParseAreaALane(e.SensorId, out var touchedLane) || touchedLane != lane)
                return;

            if (indexInLane != 0 && !NoteGenerator.LaneList[lane - 1][indexInLane - 1].headJudged)
                return;

            var deltaTiming = timing - ChartPlayer.Instance.TimeInMilliseconds + ChartPlayer.Instance.judgeDelay;

            var judgeSettings = ChartPlayer.Instance.tapJudgeSettings;

            var state = GetJudgeState(deltaTiming, isEx, judgeSettings);

            headJudged = state.judged;

            if (!headJudged)
                return;

            _headJudgeState = state.Item1;

            isFast = state.isFast;

            ChartPlayer.Instance.holdRippleAnimators[lane - 1].Show(ThemeManager.HoldColorRelatedHoldEffect
                ? isEach switch
                {
                    true => HoldRipperDisplayHandler.HoldPerfectHash,
                    false => HoldRipperDisplayHandler.HoldGreatHash
                }
                : _headJudgeState switch
                {
                    JudgeState.CriticalPerfect => HoldRipperDisplayHandler.HoldPerfectHash,
                    JudgeState.SemiCriticalPerfect => HoldRipperDisplayHandler.HoldPerfectHash,
                    JudgeState.Perfect => HoldRipperDisplayHandler.HoldPerfectHash,
                    JudgeState.Good => HoldRipperDisplayHandler.HoldGoodHash,
                    JudgeState.QuarterGreat => HoldRipperDisplayHandler.HoldGreatHash,
                    JudgeState.SemiGreat => HoldRipperDisplayHandler.HoldGreatHash,
                    JudgeState.Great => HoldRipperDisplayHandler.HoldGreatHash,
                    _ => HoldRipperDisplayHandler.HoldPerfectHash
                });

            if (isEx)
                SfxManager.Instance.PlayExSound();

            AreaARipple.CancelByLane(lane);

            _glowing = true;

            _tapJudgeAction.Enabled = false;
        }

        private void OnLeave(object sender, TouchEventArgs e)
        {
            if (!TryParseAreaALane(e.SensorId, out var touchedLane) || touchedLane != lane)
                return;

            if (!headJudged)
                return;

            var time = ChartPlayer.Instance.TimeInMilliseconds;

            if (time < timing - ChartPlayer.Instance.tapJudgeSettings.fastGoodTiming || time > timing + duration +
                ChartPlayer.Instance.holdTailJudgeSettings.greatTiming + ChartPlayer.Instance.judgeDelay)
                return;

            ChartPlayer.Instance.holdRippleAnimators[lane - 1].Hide();

            _glowing = false;

            var deltaTiming = timing + duration - time + ChartPlayer.Instance.judgeDelay;

            var absDeltaTiming = math.abs(deltaTiming);

            var judgeSettings = ChartPlayer.Instance.holdTailJudgeSettings;

            if (absDeltaTiming <= judgeSettings.perfectTiming)
                _holdTailJudgeState = JudgeState.CriticalPerfect;
            else if (absDeltaTiming > judgeSettings.greatTiming)
                _holdTailJudgeState = JudgeState.Good;
            else if (absDeltaTiming <= judgeSettings.greatTiming && absDeltaTiming > judgeSettings.perfectTiming)
                _holdTailJudgeState = JudgeState.Great;

            if (_holdTailJudgeState == JudgeState.CriticalPerfect)
                judgeState = _headJudgeState;
            else if (_holdTailJudgeState == JudgeState.Good) judgeState = JudgeState.Good;

            if (!isBreak)
                Scoreboard.HoldCount.Count(judgeState);
            else
                Scoreboard.BreakCount.Count(judgeState);

            PlayJudgeSound(isBreak, false, judgeState);

            Scoreboard.Combo++;

            PlayJudgeAnimation();

            holdSpriteRenderer.enabled = false;
            holdEndSpriteRenderer.enabled = false;

            _leaveJudgeAction.Enabled = false;

            holdJudged = true;

            NoteContentRoot.SetActive(false);
        }

        protected override void LateStart()
        {
            _materialPropertyBlock = new MaterialPropertyBlock();
            _phasingManager = NoteEffectPhasingManager.Instance;

            transform.position = Vector3.zero;
            holdTransform.localScale = Vector3.zero;
            holdTransform.position *= NoteGenerator.originCircleScale;
            holdSpriteRenderer.color = new Color(1, 1, 1, 0);
            holdEndSpriteRenderer.enabled = false;
            _initialHoldLength = holdSpriteRenderer.size.y;

            var laneIndex = lane - 1;
            var endPoint = Lanes.Instance.endPoints[laneIndex];
            var startPoint = Lanes.Instance.startPoints[laneIndex];
            _distance = (endPoint.position - startPoint.position).magnitude;

            if (!isBreak)
            {
                Scoreboard.HoldCount.TotalCount++;
            }
            else
            {
                Scoreboard.BreakCount.TotalCount++;
                _glowing = true;
            }
        }

        private struct HoldTransform
        {
            public float Alpha;
            public float HoldSpriteLength;

            public float LinePositionInLane;
            public float PositionInLane;
            public Vector3 Scale;

            public bool Shown;
            public float TailDotPositionInLane;

            public bool TailDotShown;
        }
    }
}
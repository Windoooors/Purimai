using Game.NoteEffects;
using UI.Result;
using UnityEngine;

namespace Game.Notes.TapBasedNotes
{
    public class Tap : TapBasedNote
    {
        private static readonly int IntensityPropertyId = Shader.PropertyToID("_Intensity");

        public bool isStarHead;
        public bool isNoSpinningStarHead;
        public bool isBreak;
        public bool isEx;

        public float rotateSpeed;

        public SpriteRenderer tapSpriteRenderer;
        public Transform tapTransform;
        public SpriteRenderer exSpriteRenderer;
        public Transform exTransform;

        private MaterialPropertyBlock _breakTapMaterialPropertyBlock;

        private JudgeManager.JudgeAction _judgeAction;
        private NoteEffectPhasingManager _phasingManager;

        private TapOrLineTransform _tapOrLineTransform;

        public override void ManualUpdate()
        {
            if (!ChartPlayer.Instance.isPlaying)
                return;

            GetTapOrLineTransform(ref _tapOrLineTransform);

            if (headJudged)
            {
                DisableManualUpdate();
                return;
            }

            if (!_tapOrLineTransform.Shown)
            {
                if (NoteContentRoot.activeSelf)
                    NoteContentRoot.SetActive(false);
                return;
            }

            if (_tapOrLineTransform.Shown && !headJudged && !NoteContentRoot.activeSelf)
                NoteContentRoot.SetActive(true);

            if (!headJudged && ChartPlayer.Instance.TimeInMilliseconds >
                timing + ChartPlayer.Instance.tapJudgeSettings.lateGoodTiming + ChartPlayer.Instance.judgeDelay)
            {
                headJudged = true;
                judgeState = JudgeState.Miss;

                if (isBreak)
                    Scoreboard.BreakCount.Count(JudgeState.Miss);
                else
                    Scoreboard.TapCount.Count(JudgeState.Miss);

                Scoreboard.ResetCombo();

                PlayJudgeAnimation();

                _judgeAction.Enabled = false;

                NoteContentRoot.SetActive(false);
            }

            tapTransform.position = Lanes.Instance.startPoints[lane - 1].position +
                                    (Lanes.Instance.endPoints[lane - 1].position -
                                     Lanes.Instance.startPoints[lane - 1].position) *
                                    _tapOrLineTransform.PositionInLane;
            tapTransform.localScale = _tapOrLineTransform.Scale;

            if (exTransform)
            {
                exTransform.position = tapTransform.position;
                exTransform.localScale = tapTransform.localScale;
            }

            var color = new Color(0.3f + 0.7f * _tapOrLineTransform.Alpha, 0.3f + 0.7f * _tapOrLineTransform.Alpha,
                0.3f + 0.7f * _tapOrLineTransform.Alpha, 0.3f + 0.7f * _tapOrLineTransform.Alpha);
            var alphaColor = new Color(1, 1, 1, _tapOrLineTransform.Alpha);
            tapSpriteRenderer.color = color;
            lineSpriteRenderer.color = alphaColor;

            if (exSpriteRenderer)
                exSpriteRenderer.color = new Color(exSpriteRenderer.color.r, exSpriteRenderer.color.g,
                    exSpriteRenderer.color.b, color.a);

            lineTransform.localScale = (NoteGenerator.originCircleScale +
                                        (1 - NoteGenerator.originCircleScale) *
                                        _tapOrLineTransform.PositionInLane)
                                       * Vector3.one;

            if (!isNoSpinningStarHead && (isStarHead || isBreak))
                tapTransform.Rotate(new Vector3(0, 0,
                    isStarHead ? -180 * Time.deltaTime * rotateSpeed : 400 * Time.deltaTime));

            if (isBreak)
                UpdateBreakGlowingEffect();

            if (exTransform) exTransform.rotation = tapTransform.rotation;
        }

        protected override void LateStart()
        {
            if (isBreak)
            {
                _breakTapMaterialPropertyBlock = new MaterialPropertyBlock();
                _phasingManager = NoteEffectPhasingManager.Instance;
            }

            transform.position = Vector3.zero;
            tapTransform.localScale = Vector3.zero;
            tapTransform.position *= NoteGenerator.originCircleScale;
            tapSpriteRenderer.color = new Color(1, 1, 1, 0);

            if (isBreak)
                Scoreboard.BreakCount.TotalCount++;
            else
                Scoreboard.TapCount.TotalCount++;
        }

        public override void RegisterTapEvent()
        {
            var judgeSettings = ChartPlayer.Instance.tapJudgeSettings;

            JudgeManager.Instance.RegisterTap(timing - 100 - judgeSettings.fastGoodTiming,
                timing + 100 + judgeSettings.lateGoodTiming, Judge, out _judgeAction
            );
        }

        public override void AddAutoPlayKeyFrame()
        {
            var list = AutoPlayer.KeyFrameManager.GetKeyFrames($"A{lane}");

            list.Add(new AutoPlayKeyFrame(AutoPlayKeyFrame.Type.PressDown, timing));
            //list.Add(new AutoPlayKeyFrame(AutoPlayKeyFrame.Type.PressUp, timing));
        }

        private void UpdateBreakGlowingEffect()
        {
            _breakTapMaterialPropertyBlock.SetFloat(IntensityPropertyId,
                _phasingManager.TapBreakGlowingPhase);

            tapSpriteRenderer.SetPropertyBlock(_breakTapMaterialPropertyBlock);
        }

        private void Judge(object sender, TouchEventArgs e)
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

            judgeState = state.Item1;

            isFast = state.isFast;

            if (isBreak)
                Scoreboard.BreakCount.Count(judgeState);
            else
                Scoreboard.TapCount.Count(judgeState);

            Scoreboard.Combo++;

            PlayJudgeAnimation();

            PlayJudgeSound(isBreak, isEx, judgeState);

            tapSpriteRenderer.enabled = false;

            _judgeAction.Enabled = false;

            NoteContentRoot.SetActive(false);
        }
    }
}
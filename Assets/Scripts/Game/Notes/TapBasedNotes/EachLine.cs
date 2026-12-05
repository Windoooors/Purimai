using UnityEngine;

namespace Game.Notes.TapBasedNotes
{
    public class EachLine : TapBasedNote
    {
        private bool _haveShown;
        private TapOrLineTransform _tapOrLineTransform;

        public override void ManualUpdate()
        {
            if (!ChartPlayer.Instance.isPlaying)
                return;

            GetTapOrLineTransform(ref _tapOrLineTransform);

            var shown = _tapOrLineTransform.Shown && ChartPlayer.Instance.TimeInMilliseconds < timing + 300;

            if (shown)
            {
                _haveShown = true;

                if (!NoteContentRoot.activeSelf)
                    NoteContentRoot.SetActive(true);
            }
            else
            {
                if (_haveShown)
                    DisableManualUpdate();

                if (NoteContentRoot.activeSelf)
                    NoteContentRoot.SetActive(false);
                return;
            }

            transform.localScale = (NoteGenerator.originCircleScale +
                                    (1 - NoteGenerator.originCircleScale) *
                                    _tapOrLineTransform.PositionInLane)
                                   * Vector3.one;
        }

        public override void AddAutoPlayKeyFrame()
        {
        }

        protected override void LateStart()
        {
            var laneIndex = lane - 1;
            transform.eulerAngles =
                Lanes.Instance.startPoints[laneIndex].rotation.eulerAngles + new Vector3(0, 0, 22.5f);
        }
    }
}
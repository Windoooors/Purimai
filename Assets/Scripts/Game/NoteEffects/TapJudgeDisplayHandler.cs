using Game.Notes;
using Game.Theming;
using UnityEngine;

namespace Game.NoteEffects
{
    public enum TapJudgeNoteKind
    {
        Tap,
        ExTap,
        Hold
    }

    public class TapJudgeDisplayHandler : MonoBehaviour
    {
        public float duration = 0.5f;

        public int primarySortingLayerId;
        public int primarySortingOrder;
        public int secondarySortingLayerId;
        public int secondarySortingOrder = 1;
        public bool hasTextAnchor;
        public Vector3 textAnchorLocalPosition = new(-1f, -0.009f, 0f);
        public Vector3 textAnchorLocalEuler = new(0f, 0f, -90f);

        private EffectSequencePlayer _primaryPlayer;
        private EffectSequencePlayer _secondaryPlayer;
        private bool _initialized;

        public void Awake()
        {
            EnsureInitialized();
        }

        public void Stop()
        {
            EnsureInitialized();
            _primaryPlayer.Stop();
            if (_secondaryPlayer != null)
                _secondaryPlayer.Stop();
        }

        public void ShowTapBasedJudge(JudgeState state, TapJudgeNoteKind noteKind, bool isBreak)
        {
            EnsureInitialized();

            var burstKey = ResolveTapBasedBurstKey(state, noteKind, isBreak);
            var textKey = ResolveJudgeTextKey(state, isBreak);

            _primaryPlayer.Play(burstKey);
            if (_secondaryPlayer != null)
                _secondaryPlayer.Play(textKey);
        }

        public void ShowTouchBasedJudge(JudgeState state, bool isTouchHold)
        {
            EnsureInitialized();

            var burstKey = (isTouchHold, state) switch
            {
                (true, JudgeState.CriticalPerfect or JudgeState.SemiCriticalPerfect or JudgeState.Perfect)
                    => SkinKeys.TouchHoldBurstPerfect,
                (true, JudgeState.Great or JudgeState.SemiGreat or JudgeState.QuarterGreat)
                    => SkinKeys.TouchHoldBurstGreat,
                (true, JudgeState.Good) => SkinKeys.TouchHoldBurstGood,
                (false, JudgeState.CriticalPerfect or JudgeState.SemiCriticalPerfect or JudgeState.Perfect)
                    => SkinKeys.TouchBurstPerfect,
                (false, JudgeState.Great or JudgeState.SemiGreat or JudgeState.QuarterGreat)
                    => SkinKeys.TouchBurstGreat,
                (false, JudgeState.Good) => SkinKeys.TouchBurstGood,
                _ => null
            };

            var textKey = ResolveJudgeTextKey(state, false);

            _primaryPlayer.Play(burstKey);
            if (_secondaryPlayer != null)
                _secondaryPlayer.Play(textKey);
        }

        public void ShowOffset(bool isFast)
        {
            EnsureInitialized();

            var targetPlayer = _secondaryPlayer != null ? _secondaryPlayer : _primaryPlayer;
            targetPlayer.Play(isFast ? SkinKeys.OffsetFast : SkinKeys.OffsetLate);
        }

        public void ShowSingleEffect(string effectKey)
        {
            EnsureInitialized();
            _primaryPlayer.Play(effectKey);
        }

        private static string ResolveTapBasedBurstKey(JudgeState state, TapJudgeNoteKind noteKind, bool isBreak)
        {
            if (state == JudgeState.Miss)
                return null;

            var tier = state switch
            {
                JudgeState.CriticalPerfect or JudgeState.SemiCriticalPerfect or JudgeState.Perfect => 0,
                JudgeState.Great or JudgeState.SemiGreat or JudgeState.QuarterGreat => 1,
                _ => 2
            };

            if (isBreak)
                return tier switch
                {
                    0 => SkinKeys.BreakBurstPerfect,
                    1 => SkinKeys.BreakBurstGreat,
                    _ => SkinKeys.BreakBurstGood
                };

            return (noteKind, tier) switch
            {
                (TapJudgeNoteKind.Tap, 0) => SkinKeys.TapBurstPerfect,
                (TapJudgeNoteKind.Tap, 1) => SkinKeys.TapBurstGreat,
                (TapJudgeNoteKind.Tap, _) => SkinKeys.TapBurstGood,

                (TapJudgeNoteKind.ExTap, 0) => SkinKeys.ExTapBurstPerfect,
                (TapJudgeNoteKind.ExTap, 1) => SkinKeys.ExTapBurstGreat,
                (TapJudgeNoteKind.ExTap, _) => SkinKeys.ExTapBurstGood,

                (TapJudgeNoteKind.Hold, 0) => SkinKeys.HoldBurstPerfect,
                (TapJudgeNoteKind.Hold, 1) => SkinKeys.HoldBurstGreat,
                (TapJudgeNoteKind.Hold, _) => SkinKeys.HoldBurstGood,

                _ => null
            };
        }

        private static string ResolveJudgeTextKey(JudgeState state, bool isBreak)
        {
            if (isBreak)
                return state switch
                {
                    JudgeState.CriticalPerfect => SkinKeys.JudgeTextBreak2600,
                    JudgeState.SemiCriticalPerfect => SkinKeys.JudgeTextBreak2550,
                    JudgeState.Perfect => SkinKeys.JudgeTextBreak2500,
                    JudgeState.Great => SkinKeys.JudgeTextBreak2000,
                    JudgeState.SemiGreat => SkinKeys.JudgeTextBreak1500,
                    JudgeState.QuarterGreat => SkinKeys.JudgeTextBreak1250,
                    JudgeState.Good => SkinKeys.JudgeTextBreak1000,
                    _ => SkinKeys.JudgeTextMiss
                };

            return state switch
            {
                JudgeState.CriticalPerfect or JudgeState.SemiCriticalPerfect or JudgeState.Perfect
                    => SkinKeys.JudgeTextPerfect,
                JudgeState.Great or JudgeState.SemiGreat or JudgeState.QuarterGreat
                    => SkinKeys.JudgeTextGreat,
                JudgeState.Good => SkinKeys.JudgeTextGood,
                _ => SkinKeys.JudgeTextMiss
            };
        }

        private void EnsureInitialized()
        {
            if (_initialized)
                return;

            _initialized = true;
            SkinRuntimeBinder.EnsureSkinLoaded();

            var legacyAnimator = GetComponent<Animator>();
            if (legacyAnimator != null)
                legacyAnimator.enabled = false;

            var textTr = transform.Find("Text");
            var hexesTr = transform.Find("Hexes");

            var pLayer = primarySortingLayerId;
            var pOrder = primarySortingOrder;
            var sLayer = secondarySortingLayerId;
            var sOrder = secondarySortingOrder;
            var useText = hasTextAnchor;
            var textPos = textAnchorLocalPosition;
            var textRot = Quaternion.Euler(textAnchorLocalEuler);

            if (hexesTr != null)
            {
                var hexSr = hexesTr.GetComponentInChildren<SpriteRenderer>(true);
                if (hexSr != null && pLayer == 0)
                {
                    pLayer = hexSr.sortingLayerID;
                    pOrder = hexSr.sortingOrder;
                }
            }
            else if (pLayer == 0)
            {
                var anySr = GetComponentInChildren<SpriteRenderer>(true);
                if (anySr != null)
                {
                    pLayer = anySr.sortingLayerID;
                    pOrder = anySr.sortingOrder;
                }
            }

            if (textTr != null)
            {
                useText = true;
                textPos = textTr.localPosition;
                textRot = textTr.localRotation;

                var textSr = textTr.GetComponentInChildren<SpriteRenderer>(true);
                if (textSr != null && sLayer == 0)
                {
                    sLayer = textSr.sortingLayerID;
                    sOrder = textSr.sortingOrder;
                }
            }

            DisableLegacyChildren();

            var primaryGo = new GameObject("PrimaryEffectPlayer");
            primaryGo.transform.SetParent(transform, false);
            _primaryPlayer = primaryGo.AddComponent<EffectSequencePlayer>();
            _primaryPlayer.Initialize(Vector3.zero, Quaternion.identity, pLayer, pOrder);

            if (useText)
            {
                var secondaryGo = new GameObject("TextEffectPlayer");
                secondaryGo.transform.SetParent(transform, false);
                _secondaryPlayer = secondaryGo.AddComponent<EffectSequencePlayer>();
                _secondaryPlayer.Initialize(textPos, textRot, sLayer, sOrder);
            }
        }

        private void DisableLegacyChildren()
        {
            var renderers = GetComponentsInChildren<SpriteRenderer>(true);
            for (var i = 0; i < renderers.Length; i++)
                renderers[i].enabled = false;

            var masks = GetComponentsInChildren<SpriteMask>(true);
            for (var i = 0; i < masks.Length; i++)
                masks[i].enabled = false;
        }
    }
}

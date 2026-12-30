using Game.Notes;
using Game.Theming;
using UnityEngine;

namespace Game.NoteEffects
{
    public class HoldRipperDisplayHandler : MonoBehaviour
    {
        public float duration = 0.1f;
        public int sortingLayerId;
        public int sortingOrder;

        private EffectSequencePlayer _player;
        private bool _initialized;

        public void Awake()
        {
            EnsureInitialized();
        }

        public void ShowHoldRipple(JudgeState headJudgeState, bool isEach, bool isTouch)
        {
            EnsureInitialized();

            string key;
            if (ThemeManager.HoldColorRelatedHoldEffect)
            {
                key = isEach
                    ? isTouch ? SkinKeys.TouchHoldRipplePerfect : SkinKeys.TapHoldRipplePerfect
                    : isTouch ? SkinKeys.TouchHoldRippleGreat : SkinKeys.TapHoldRippleGreat;
            }
            else
            {
                key = headJudgeState switch
                {
                    JudgeState.Good => isTouch ? SkinKeys.TouchHoldRippleGood : SkinKeys.TapHoldRippleGood,
                    JudgeState.Great or JudgeState.SemiGreat or JudgeState.QuarterGreat
                        => isTouch ? SkinKeys.TouchHoldRippleGreat : SkinKeys.TapHoldRippleGreat,
                    _ => isTouch ? SkinKeys.TouchHoldRipplePerfect : SkinKeys.TapHoldRipplePerfect
                };
            }

            _player.Play(key);
        }

        public void Hide()
        {
            EnsureInitialized();
            _player.Stop();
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

            var layer = sortingLayerId;
            var order = sortingOrder;

            var renderers = GetComponentsInChildren<SpriteRenderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                if (i == 0 && layer == 0)
                {
                    layer = renderers[i].sortingLayerID;
                    order = renderers[i].sortingOrder;
                }

                renderers[i].enabled = false;
            }

            var playerGo = new GameObject("HoldRippleEffectPlayer");
            playerGo.transform.SetParent(transform, false);
            _player = playerGo.AddComponent<EffectSequencePlayer>();
            _player.Initialize(Vector3.zero, Quaternion.identity, layer, order);
        }
    }
}

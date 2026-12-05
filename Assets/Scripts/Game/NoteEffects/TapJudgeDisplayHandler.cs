using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.NoteEffects
{
    public class TapJudgeDisplayHandler : MonoBehaviour
    {
        private static readonly int ResetHash = Animator.StringToHash("Reset");
        public static readonly int ShowRippleHash = Animator.StringToHash("ShowRipple");
        public static readonly int ShowFastHash = Animator.StringToHash("ShowFast");
        public static readonly int ShowLateHash = Animator.StringToHash("ShowLate");
        public static readonly int Show2600Hash = Animator.StringToHash("Show2600");
        public static readonly int Show2550Hash = Animator.StringToHash("Show2550");
        public static readonly int Show2500Hash = Animator.StringToHash("Show2500");
        public static readonly int Show2000Hash = Animator.StringToHash("Show2000");
        public static readonly int Show1500Hash = Animator.StringToHash("Show1500");
        public static readonly int Show1250Hash = Animator.StringToHash("Show1250");
        public static readonly int Show1000Hash = Animator.StringToHash("Show1000");
        public static readonly int ShowPerfectHash = Animator.StringToHash("ShowPerfect");
        public static readonly int ShowGreatHash = Animator.StringToHash("ShowGreat");
        public static readonly int ShowGoodHash = Animator.StringToHash("ShowGood");
        public static readonly int ShowMissHash = Animator.StringToHash("ShowMiss");
        public static readonly int ShowFireworksHash = Animator.StringToHash("ShowFireworks");

        public float duration = 0.5f;

        private readonly List<SpriteRenderer> _spriteRenderers = new();
        private Animator _animator;

        private Coroutine _coroutine;

        public void Awake()
        {
            _animator = GetComponent<Animator>();

            _spriteRenderers.AddRange(GetComponentsInChildren<SpriteRenderer>());
        }

        public void Stop()
        {
            _animator.SetTrigger(ResetHash);

            if (_coroutine != null)
                StopCoroutine(_coroutine);

            _animator.enabled = false;
            SetRenderersEnabled(false);
        }

        public void Show(string triggerName)
        {
            Show(Animator.StringToHash(triggerName));
        }

        public void Show(int triggerHash)
        {
            _animator.enabled = true;
            SetRenderersEnabled(true);

            _animator.SetTrigger(triggerHash);

            if (_coroutine != null)
                StopCoroutine(_coroutine);

            _coroutine = StartCoroutine(WaitAndDisable());

            return;

            IEnumerator WaitAndDisable()
            {
                yield return new WaitForSeconds(duration);

                _animator.enabled = false;
                SetRenderersEnabled(false);
            }
        }

        private void SetRenderersEnabled(bool isEnabled)
        {
            for (var i = 0; i < _spriteRenderers.Count; i++)
                _spriteRenderers[i].enabled = isEnabled;
        }
    }
}
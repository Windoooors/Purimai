using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.NoteEffects
{
    public class HoldRipperDisplayHandler : MonoBehaviour
    {
        private static readonly int ResetHash = Animator.StringToHash("Reset");
        public static readonly int HoldPerfectHash = Animator.StringToHash("HoldPerfect");
        public static readonly int HoldGreatHash = Animator.StringToHash("HoldGreat");
        public static readonly int HoldGoodHash = Animator.StringToHash("HoldGood");

        public float duration = 0.1f;

        private readonly List<SpriteRenderer> _spriteRenderers = new();
        private Animator _animator;

        private Coroutine _coroutine;

        public void Awake()
        {
            _animator = GetComponent<Animator>();

            _spriteRenderers.AddRange(GetComponentsInChildren<SpriteRenderer>());
        }

        public void Show(string triggerName)
        {
            Show(Animator.StringToHash(triggerName));
        }

        public void Show(int triggerHash)
        {
            if (_coroutine != null)
                StopCoroutine(_coroutine);

            _animator.enabled = true;
            SetRenderersEnabled(true);

            _animator.SetTrigger(triggerHash);
        }

        public void Hide()
        {
            _animator.SetTrigger(ResetHash);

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
using Game.Theming;
using UnityEngine;

namespace Game.NoteEffects
{
    public sealed class EffectSequencePlayer : MonoBehaviour
    {
        private static readonly int FramesPropertyId = Shader.PropertyToID("_Frames");
        private static readonly int FrameIndexPropertyId = Shader.PropertyToID("_FrameIndex");
        private static readonly int PremultPropertyId = Shader.PropertyToID("_Premult");

        private Vector3 _anchorLocalPosition;
        private Quaternion _anchorLocalRotation = Quaternion.identity;
        private RuntimeSkinEffect _currentEffect;
        private float _elapsed;
        private int _lastAppliedFrame = -1;
        private MaterialPropertyBlock _propertyBlock;
        private SpriteRenderer _spriteRenderer;

        public void Initialize(
            Vector3 anchorLocalPosition,
            Quaternion anchorLocalRotation,
            int sortingLayerId,
            int sortingOrder)
        {
            _anchorLocalPosition = anchorLocalPosition;
            _anchorLocalRotation = anchorLocalRotation;

            transform.localPosition = anchorLocalPosition;
            transform.localRotation = anchorLocalRotation;

            _propertyBlock = new MaterialPropertyBlock();

            _spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null)
                _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

            _spriteRenderer.sprite = SkinRepository.GetUnitQuadSprite();
            _spriteRenderer.sharedMaterial = SkinRepository.GetEffectSharedMaterial();
            _spriteRenderer.sortingLayerID = sortingLayerId;
            _spriteRenderer.sortingOrder = sortingOrder;
            _spriteRenderer.enabled = false;

            enabled = false;
        }

        public void Play(string effectKey)
        {
            if (string.IsNullOrEmpty(effectKey))
            {
                Stop();
                return;
            }

            var effect = SkinRepository.GetEffect(effectKey);
            if (effect == null || effect.Frames == null || effect.FrameCount <= 0)
            {
                Stop();
                return;
            }

            _currentEffect = effect;
            _elapsed = 0f;
            _lastAppliedFrame = -1;

            ApplyTransformForEffect(effect);
            ApplyFrame(0);

            _spriteRenderer.enabled = true;
            enabled = true;
        }

        public void Stop()
        {
            _currentEffect = null;
            _lastAppliedFrame = -1;

            if (_spriteRenderer != null)
                _spriteRenderer.enabled = false;

            enabled = false;
        }

        private void Update()
        {
            if (_currentEffect == null || _currentEffect.Frames == null)
            {
                Stop();
                return;
            }

            _elapsed += Time.deltaTime;
            var rawFrame = (int)(_elapsed * _currentEffect.Fps);

            if (_currentEffect.Loop)
            {
                var loopedFrame = rawFrame % _currentEffect.FrameCount;
                if (loopedFrame != _lastAppliedFrame)
                    ApplyFrame(loopedFrame);
                return;
            }

            if (rawFrame >= _currentEffect.FrameCount)
            {
                Stop();
                return;
            }

            if (rawFrame != _lastAppliedFrame)
                ApplyFrame(rawFrame);
        }

        private void ApplyTransformForEffect(RuntimeSkinEffect effect)
        {
            var parent = transform.parent;
            var parentLossy = parent != null ? parent.lossyScale : Vector3.one;
            var invX = Mathf.Abs(parentLossy.x) > 1e-5f ? 1f / Mathf.Abs(parentLossy.x) : 1f;
            var invY = Mathf.Abs(parentLossy.y) > 1e-5f ? 1f / Mathf.Abs(parentLossy.y) : 1f;

            var localWidth = effect.WorldSize.x * invX;
            var localHeight = effect.WorldSize.y * invY;

            transform.localScale = new Vector3(localWidth, localHeight, 1f);

            var pivotOffset = new Vector3(
                (0.5f - effect.Pivot.x) * localWidth,
                (0.5f - effect.Pivot.y) * localHeight,
                0f);

            transform.localRotation = _anchorLocalRotation;
            transform.localPosition = _anchorLocalPosition + _anchorLocalRotation * pivotOffset;
        }

        private void ApplyFrame(int frameIndex)
        {
            _lastAppliedFrame = frameIndex;
            _propertyBlock.SetTexture(FramesPropertyId, _currentEffect.Frames);
            _propertyBlock.SetFloat(FrameIndexPropertyId, frameIndex);
            _propertyBlock.SetFloat(PremultPropertyId, _currentEffect.PremultipliedAlpha ? 1f : 0f);
            _spriteRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}

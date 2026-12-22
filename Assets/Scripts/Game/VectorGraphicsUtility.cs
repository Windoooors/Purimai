using System.Collections.Generic;
using Game.StarPaths;
using UnityEngine;

namespace Game
{
    public class VectorGraphicsUtility
    {
        private readonly bool _flipPathY;
        private readonly StarPath _path;
        private readonly Vector2 _pathPosition = Vector2.zero;
        private readonly float _pathRotation;
        private readonly Vector2 _pathScale = new(0.01005f, -0.01005f);

        private readonly List<(float Progress, Quaternion Before, Quaternion After)> _turningPoints = new();

        public float ObjectRotationOffset;

        private Vector2 _presetOffsetPosition;
        private Vector3 _startPosition;

        public VectorGraphicsUtility(string pathId, float pathRotation, bool flipPathY, Vector3 startPosition,
            float objectRotationOffset = 18f)
        {
            _pathRotation = pathRotation;
            _flipPathY = flipPathY;
            ObjectRotationOffset = objectRotationOffset;
            _path = StarPathCatalog.Get(pathId);

            SetStartPosition(startPosition);
        }

        public float GetTotalLength()
        {
            return _path.TotalLength;
        }

        public void FindTurningPoints()
        {
            const float step = 0.01f;
            var lastRotation = GetPositionRotationPair(0f, false).rotation;

            for (var current = 0.1f; current <= 1f; current += step)
            {
                var rotation = GetPositionRotationPair(current, false).rotation;
                var deltaRotation = Quaternion.Angle(rotation, lastRotation);

                if (deltaRotation > 20f)
                {
                    var rotationBefore = GetPositionRotationPair(current - 0.05f, false).rotation;
                    var rotationAfter = GetPositionRotationPair(current + 0.05f, false).rotation;
                    _turningPoints.Add((current, rotationBefore, rotationAfter));
                }

                lastRotation = rotation;
            }
        }

        public void SetStartPosition(Vector3 startPosition)
        {
            _startPosition = startPosition;
            _path.SampleAtDistance(0f, out _presetOffsetPosition, out _);
        }

        private Matrix4x4 GetPathTransform()
        {
            var scale = new Vector3(_flipPathY ? -_pathScale.x : _pathScale.x, _pathScale.y, 1f);
            var rotation = Quaternion.Euler(0f, 0f, _pathRotation);
            return Matrix4x4.TRS(_pathPosition, rotation, scale);
        }

        public (Vector3 position, Quaternion rotation) GetPositionRotationPair(float progress, bool isStar)
        {
            var distance = progress * _path.TotalLength;
            _path.SampleAtDistance(distance, out var pos, out var tangent);

            var matrix = GetPathTransform();
            Vector2 worldPos = matrix.MultiplyPoint3x4(pos - _presetOffsetPosition);
            Vector2 worldTangent = matrix.MultiplyVector(tangent).normalized;

            if (!isStar || _turningPoints.Count == 0 || !TryGetTurningPoint(progress, out var turningPoint))
            {
                var angle = Mathf.Atan2(worldTangent.y, worldTangent.x) * Mathf.Rad2Deg;
                return (_startPosition + new Vector3(worldPos.x, worldPos.y, 0f),
                    Quaternion.Euler(0f, 0f, angle + ObjectRotationOffset));
            }

            var lerpedRotation = Quaternion.Lerp(
                turningPoint.Before,
                turningPoint.After,
                (progress - turningPoint.Progress + 0.01f) / 0.05f);

            return (_startPosition + new Vector3(worldPos.x, worldPos.y, 0f), lerpedRotation);
        }

        private bool TryGetTurningPoint(float progress,
            out (float Progress, Quaternion Before, Quaternion After) turningPoint)
        {
            foreach (var point in _turningPoints)
                if (progress >= point.Progress - 0.01f && progress <= point.Progress + 0.04f)
                {
                    turningPoint = point;
                    return true;
                }

            turningPoint = default;
            return false;
        }
    }
}
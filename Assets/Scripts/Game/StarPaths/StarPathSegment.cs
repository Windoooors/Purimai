using UnityEngine;

namespace Game.StarPaths
{
    public readonly struct StarPathSegment
    {
        private readonly bool _isArc;
        private readonly Vector2 _fromOrCenter;
        private readonly Vector2 _toOrTangent;
        private readonly float _radius;
        private readonly float _startAngleRad;
        private readonly float _sweepAngleRad;

        public float Length { get; }

        private StarPathSegment(
            bool isArc,
            Vector2 fromOrCenter,
            Vector2 toOrTangent,
            float radius,
            float startAngleRad,
            float sweepAngleRad,
            float length)
        {
            _isArc = isArc;
            _fromOrCenter = fromOrCenter;
            _toOrTangent = toOrTangent;
            _radius = radius;
            _startAngleRad = startAngleRad;
            _sweepAngleRad = sweepAngleRad;
            Length = length;
        }

        public static StarPathSegment Line(Vector2 from, Vector2 to)
        {
            var delta = to - from;
            var length = delta.magnitude;
            return new StarPathSegment(false, from, to, 0f, 0f, 0f, length);
        }

        public static StarPathSegment Arc(Vector2 center, float radius, float startAngleRad, float sweepAngleRad)
        {
            var length = Mathf.Abs(sweepAngleRad) * radius;
            return new StarPathSegment(true, center, Vector2.zero, radius, startAngleRad, sweepAngleRad, length);
        }

        public void Evaluate(float localDistance, out Vector2 position, out Vector2 tangent)
        {
            var t = Length > 0f ? Mathf.Clamp01(localDistance / Length) : 0f;

            if (!_isArc)
            {
                position = Vector2.LerpUnclamped(_fromOrCenter, _toOrTangent, t);
                tangent = Length > 0f ? (_toOrTangent - _fromOrCenter) / Length : Vector2.right;
                return;
            }

            var angle = _startAngleRad + _sweepAngleRad * t;
            var cos = Mathf.Cos(angle);
            var sin = Mathf.Sin(angle);

            position = new Vector2(_fromOrCenter.x + _radius * cos, _fromOrCenter.y + _radius * sin);
            tangent = _sweepAngleRad >= 0f ? new Vector2(-sin, cos) : new Vector2(sin, -cos);
        }
    }
}
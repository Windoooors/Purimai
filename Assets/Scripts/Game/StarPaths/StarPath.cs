using System;
using UnityEngine;

namespace Game.StarPaths
{
    public sealed class StarPath
    {
        private readonly StarPathSegment[] _segments;

        public StarPath(params StarPathSegment[] segments)
        {
            if (segments == null || segments.Length == 0)
                throw new ArgumentException("A star path must contain at least one segment.", nameof(segments));

            _segments = segments;

            var totalLength = 0f;
            for (var i = 0; i < _segments.Length; i++)
                totalLength += _segments[i].Length;

            TotalLength = totalLength;
        }

        public float TotalLength { get; }

        public void SampleAtDistance(float distance, out Vector2 position, out Vector2 tangent)
        {
            if (distance <= 0f)
            {
                _segments[0].Evaluate(0f, out position, out tangent);
                return;
            }

            if (distance >= TotalLength)
            {
                var last = _segments[_segments.Length - 1];
                last.Evaluate(last.Length, out position, out tangent);
                return;
            }

            var accumulated = 0f;
            for (var i = 0; i < _segments.Length; i++)
            {
                var segment = _segments[i];
                if (accumulated + segment.Length >= distance)
                {
                    segment.Evaluate(distance - accumulated, out position, out tangent);
                    return;
                }

                accumulated += segment.Length;
            }

            var fallback = _segments[_segments.Length - 1];
            fallback.Evaluate(fallback.Length, out position, out tangent);
        }
    }
}
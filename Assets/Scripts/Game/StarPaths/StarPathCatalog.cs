using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.StarPaths
{
    public static class StarPathCatalog
    {
        // All coordinates live in the 1080x1080 y-down reference space used by VectorGraphicsUtility.
        private const float ButtonRadius = 480.117474f;
        private const float FirstButtonAngleDeg = -67.5f;
        private const float ButtonAngleStepDeg = 45f;
        private const float CupCircleRadius = 223f;
        private const float FullTurnRad = 2f * Mathf.PI;

        private static readonly Vector2 PlayfieldCenter = new(540f, 540f);
        private static readonly Vector2 CupCircleCenter = new(759.992f, 543.674f);
        private static readonly float InnerCircleRadius = ButtonRadius * Mathf.Sin(22.5f * Mathf.Deg2Rad);

        private static readonly Dictionary<string, StarPath> Paths = BuildAllPaths();

        public static StarPath Get(string pathId)
        {
            if (Paths.TryGetValue(pathId, out var path))
                return path;

            throw new KeyNotFoundException($"Unknown star path '{pathId}'.");
        }

        public static bool TryGet(string pathId, out StarPath path)
        {
            return Paths.TryGetValue(pathId, out path);
        }

        private static Dictionary<string, StarPath> BuildAllPaths()
        {
            var paths = new Dictionary<string, StarPath>(41, StringComparer.Ordinal);

            for (var target = 3; target <= 7; target++)
                paths[$"straight_{target}"] = CreatePolyline(GetButtonPosition(1), GetButtonPosition(target));

            for (var target = 1; target <= 8; target++)
                if (target != 5)
                    paths[$"v_{target}"] =
                        CreatePolyline(GetButtonPosition(1), PlayfieldCenter, GetButtonPosition(target));

            for (var target = 2; target <= 5; target++)
                paths[$"l_{target}"] =
                    CreatePolyline(GetButtonPosition(1), GetButtonPosition(7), GetButtonPosition(target));

            paths["thunder_5"] = CreateThunderPath();

            for (var target = 1; target <= 8; target++)
            {
                paths[$"circle_{target}"] = CreateCirclePath(target);
                paths[$"u_curve_{target}"] = CreateTangentLoopPath(PlayfieldCenter, InnerCircleRadius, target, false);
                paths[$"cup_curve_{target}"] =
                    CreateTangentLoopPath(CupCircleCenter, CupCircleRadius, target, target is 4 or 5);
            }

            return paths;
        }

        private static Vector2 GetButtonPosition(int buttonIndex)
        {
            var angleRad = (FirstButtonAngleDeg + (buttonIndex - 1) * ButtonAngleStepDeg) * Mathf.Deg2Rad;
            return new Vector2(
                PlayfieldCenter.x + ButtonRadius * Mathf.Cos(angleRad),
                PlayfieldCenter.y + ButtonRadius * Mathf.Sin(angleRad));
        }

        private static StarPath CreatePolyline(params Vector2[] points)
        {
            var segments = new StarPathSegment[points.Length - 1];
            for (var i = 0; i < segments.Length; i++)
                segments[i] = StarPathSegment.Line(points[i], points[i + 1]);

            return new StarPath(segments);
        }

        private static StarPath CreateThunderPath()
        {
            var start = GetButtonPosition(1);
            var end = GetButtonPosition(5);
            var horizontalSpan = start.x - end.x;
            var firstCorner = new Vector2(end.x, start.y + horizontalSpan);
            var secondCorner = new Vector2(start.x, end.y - horizontalSpan);
            return CreatePolyline(start, firstCorner, secondCorner, end);
        }

        private static StarPath CreateCirclePath(int targetButton)
        {
            var ccwSteps = (1 - targetButton + 8) % 8;
            if (ccwSteps == 0)
                ccwSteps = 8;

            var startAngleRad = FirstButtonAngleDeg * Mathf.Deg2Rad;
            var sweepAngleRad = -ccwSteps * ButtonAngleStepDeg * Mathf.Deg2Rad;
            return new StarPath(StarPathSegment.Arc(PlayfieldCenter, ButtonRadius, startAngleRad, sweepAngleRad));
        }

        private static StarPath CreateTangentLoopPath(Vector2 circleCenter, float radius, int targetButton,
            bool extraFullTurn)
        {
            var start = GetButtonPosition(1);
            var end = GetButtonPosition(targetButton);

            var entryAngle = FindCcwEntryTangentAngle(start, circleCenter, radius);
            var exitAngle = FindCcwExitTangentAngle(end, circleCenter, radius);

            var sweep = NormalizeNegativeSweep(exitAngle - entryAngle);
            if (Mathf.Abs(sweep) < 1e-4f)
                sweep = -FullTurnRad;
            else if (extraFullTurn)
                sweep -= FullTurnRad;

            var entryPoint = PointOnCircle(circleCenter, radius, entryAngle);
            var exitPoint = PointOnCircle(circleCenter, radius, exitAngle);

            return new StarPath(
                StarPathSegment.Line(start, entryPoint),
                StarPathSegment.Arc(circleCenter, radius, entryAngle, sweep),
                StarPathSegment.Line(exitPoint, end));
        }

        // In y-down coordinates, decreasing angle corresponds to visually counter-clockwise motion,
        // whose unit tangent is (sin(theta), -cos(theta)).
        private static float FindCcwEntryTangentAngle(Vector2 point, Vector2 center, float radius)
        {
            return FindCcwTangentAngle(point, center, radius, true);
        }

        private static float FindCcwExitTangentAngle(Vector2 point, Vector2 center, float radius)
        {
            return FindCcwTangentAngle(point, center, radius, false);
        }

        private static float FindCcwTangentAngle(Vector2 point, Vector2 center, float radius, bool enteringCircle)
        {
            var offset = point - center;
            var baseAngle = Mathf.Atan2(offset.y, offset.x);
            var tangentOffset = Mathf.Acos(Mathf.Clamp(radius / offset.magnitude, -1f, 1f));

            var candidateA = baseAngle + tangentOffset;
            var candidateB = baseAngle - tangentOffset;

            return MatchesCcwDirection(point, center, radius, candidateA, enteringCircle)
                ? candidateA
                : candidateB;
        }

        private static bool MatchesCcwDirection(Vector2 point, Vector2 center, float radius, float angle,
            bool enteringCircle)
        {
            var tangentPoint = PointOnCircle(center, radius, angle);
            var travel = enteringCircle ? tangentPoint - point : point - tangentPoint;
            var ccwTangent = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            return Vector2.Dot(travel, ccwTangent) > 0f;
        }

        private static float NormalizeNegativeSweep(float deltaRad)
        {
            var wrapped = deltaRad % FullTurnRad;
            if (wrapped > 0f)
                wrapped -= FullTurnRad;

            return wrapped;
        }

        private static Vector2 PointOnCircle(Vector2 center, float radius, float angleRad)
        {
            return new Vector2(center.x + radius * Mathf.Cos(angleRad), center.y + radius * Mathf.Sin(angleRad));
        }
    }
}
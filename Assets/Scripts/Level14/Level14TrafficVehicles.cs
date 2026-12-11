using UnityEngine;

namespace TrafficTown2D.Level14
{
    /// <summary>
    /// Shared highway curve centerline math for Level 14 so road visuals, solid/dashed markings,
    /// AI trucks/buses, oncoming traffic, blind-curve checks, and bike corridor bounds stay aligned.
    /// </summary>
    public static class Level14RoadMath
    {
        public const float CurveStartY = 98f;
        public const float CurveEndY = 154f;
        public const float CurveShiftX = 16f;

        public static float RoadCenterX(float y)
        {
            if (y <= CurveStartY) return 0f;
            if (y >= CurveEndY) return CurveShiftX;
            float t = (y - CurveStartY) / (CurveEndY - CurveStartY);
            return CurveShiftX * 0.5f * (1f - Mathf.Cos(Mathf.PI * t));
        }

        public static float RoadTangentAngleDeg(float y)
        {
            if (y <= CurveStartY || y >= CurveEndY) return 0f;
            float t = (y - CurveStartY) / (CurveEndY - CurveStartY);
            float dxdy = (CurveShiftX * 0.5f * Mathf.PI / (CurveEndY - CurveStartY)) * Mathf.Sin(Mathf.PI * t);
            return -Mathf.Atan2(dxdy, 1f) * Mathf.Rad2Deg;
        }
    }
}

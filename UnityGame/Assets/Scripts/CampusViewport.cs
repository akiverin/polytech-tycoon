using UnityEngine;

// All game HUDs use a top-left origin inside the safe area. World picking
// and projected map labels start in Unity's bottom-left screen coordinates.
internal static class CampusViewport
{
    static int frame = -1;
    static Rect safe;

    internal static Rect Safe
    {
        get
        {
            if (frame == Time.frameCount) return safe;
            frame = Time.frameCount;
            safe = Screen.safeArea;
            if (safe.width < 1 || safe.height < 1)
                safe = new Rect(0, 0, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            return safe;
        }
    }

    internal static Vector2 Size(float scale) => Safe.size / scale;

    internal static Matrix4x4 Matrix(float scale)
    {
        Rect area = Safe;
        return Matrix4x4.TRS(new Vector3(area.xMin, Screen.height - area.yMax, 0), Quaternion.identity, new Vector3(scale, scale, 1));
    }

    internal static Vector2 FromScreen(Vector2 point, float scale)
    {
        Rect area = Safe;
        return new Vector2(point.x - area.xMin, area.yMax - point.y) / scale;
    }

    // Browser inputs live over the canvas. Convert the complete group offset
    // once, so nested IMGUI transforms cannot scale the panel origin twice.
    internal static Rect CanvasBounds(Rect local, Vector2 groupOrigin, float scale)
    {
        Rect area = Safe;
        Vector2 topLeft = new Vector2(area.xMin, Screen.height - area.yMax);
        return new Rect(topLeft + (groupOrigin + local.position) * scale, local.size * scale);
    }

    internal static float Fit(float scale, float minWidth, float minHeight)
    {
        Rect area = Safe;
        return Mathf.Min(scale, Mathf.Min(area.width / minWidth, area.height / minHeight));
    }
}

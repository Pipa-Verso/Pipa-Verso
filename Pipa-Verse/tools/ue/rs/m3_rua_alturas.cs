using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    for (float x = -66.9f; x <= -52.99f; x += 0.5f) { Physics.Raycast(new Vector3(x, 20, 171.5f), Vector3.down, out var h, 40f); sb.Append($"{x:F2}:{h.point.y:F3},"); }
    return sb.ToString();
} }

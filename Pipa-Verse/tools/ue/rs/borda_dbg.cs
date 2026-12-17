using UnityEngine;
public static class Script { public static string Run() {
    int m = PipaVerse.Tri.MascaraCenario; var c = new Vector3(-112f, 0f, -232f); var sb = new System.Text.StringBuilder();
    foreach (var d in new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back }) {
        sb.Append($"[{d}] ");
        for (float s = 0f; s < 120f; s += 4f) {
            var p = c + d * s; var n = PipaVerse.AguaMundo.Nivel(p);
            bool hit = Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var h, 60f, m);
            sb.Append($"{s:F0}:{(n == null ? "-" : n.Value.ToString("F1"))}/{(hit ? h.point.y.ToString("F1") + h.collider.name.Substring(0, Mathf.Min(8, h.collider.name.Length)) : "x")} ");
        }
    }
    return sb.ToString();
} }

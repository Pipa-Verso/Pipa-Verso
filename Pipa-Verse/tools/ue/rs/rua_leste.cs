using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var x in new[] { 166f, 164.3f, 161.2f, 160.4f })
    {
        sb.Append($"x {x}:");
        for (float z = 220; z <= 243.01f; z += 0.5f) { if (Physics.Raycast(new Vector3(x, 20, z), Vector3.down, out var h, 40f)) sb.Append($" {z}:{h.point.y:F2}{(h.collider.name.StartsWith("Rua") ? "R" : h.collider.name.StartsWith("Chao_Nivel") ? "L" : "?")}"); }
        sb.AppendLine();
    }
    return sb.ToString();
} }

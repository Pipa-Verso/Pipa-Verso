using UnityEngine; using System.Text;
// Peças da frente (z > 53,5) de Casa_G121, G122 e do trecho da G124 até x 42.
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var casa in new[] { "Casa_G121", "Casa_G122", "Casa_G124", "Toldo_Casa_G124" })
    {
        sb.AppendLine("== " + casa);
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.name.StartsWith(casa)) continue; var b = r.bounds;
            if (b.max.z < 53.5f) continue;
            if (casa == "Casa_G124" && b.min.x > 42f) continue;
            string mats = ""; foreach (var m in r.sharedMaterials) if (m) mats += m.name + " ";
            sb.AppendLine($"  {r.name}: x {b.min.x:F2}..{b.max.x:F2} y {b.min.y:F2}..{b.max.y:F2} z {b.min.z:F2}..{b.max.z:F2} [{mats.Trim()}] static={r.gameObject.isStatic}");
        }
    }
    return sb.ToString();
} }

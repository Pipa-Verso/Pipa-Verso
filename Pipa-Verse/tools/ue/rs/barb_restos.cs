using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var zona = new Bounds(new Vector3(43f, 2.2f, 55.2f), new Vector3(3.2f, 2.6f, 1.8f));
    string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
        if (!zona.Intersects(r.bounds) || r.bounds.size.x > 15f) continue;
        var c = Cam(r.transform); if (c.Contains("Lojas_Reelo") || c.Contains("Vila_Casas/Casa_G124_")) continue;
        sb.AppendLine($"{c} centro {r.bounds.center} tam {r.bounds.size}");
    }
    return sb.Length > 0 ? sb.ToString() : "nada";
} }

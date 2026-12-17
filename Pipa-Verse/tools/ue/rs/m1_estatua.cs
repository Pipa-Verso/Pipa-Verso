using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    {
        var n = t.name.ToLower();
        if (!(n.Contains("estat") || n.Contains("statue"))) continue;
        var b = new Bounds(t.position, Vector3.zero); foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        sb.AppendLine($"{t.name} pai={(t.parent ? t.parent.name : "-")} pos={t.position} rotY={t.eulerAngles.y:F0} base={b.min.y:F2} topo={b.max.y:F2} c={b.center}");
    }
    return sb.Length == 0 ? "nada" : sb.ToString();
} }

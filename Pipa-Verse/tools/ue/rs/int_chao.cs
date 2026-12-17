using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var p in new[] { new Vector3(25f, 0, 53f), new Vector3(22f, 0, 52f), new Vector3(14f, 0, 53f), new Vector3(38f, 0, 53f), new Vector3(40f, 0, 54.3f), new Vector3(26f, 0, 55.5f) }) {
        var hits = Physics.RaycastAll(p + Vector3.up * 1.5f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        sb.Append($"{p.x},{p.z}: "); foreach (var h in hits) sb.Append($"{h.collider.name}@{h.point.y:F3} "); sb.AppendLine();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
            if (r.name.StartsWith("SM_")) continue;
            var b = r.bounds; if (b.size.y > 0.4f || b.max.y < -0.05f || b.min.y > 0.3f) continue;
            if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
            if (b.size.x > 300) { sb.AppendLine($"   (malha grande) {r.name} y {b.min.y:F2}..{b.max.y:F2}"); continue; }
            sb.AppendLine($"   {r.name} y {b.min.y:F2}..{b.max.y:F2}");
        }
    }
    return sb.ToString();
} }

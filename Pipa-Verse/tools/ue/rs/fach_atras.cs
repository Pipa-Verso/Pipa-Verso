using UnityEngine; using System.Text;
// O que existe logo atrás das portas das lojas: raios horizontais da rua para dentro, em várias alturas e x.
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    void Linha(string nome, float x0, float x1, float zFrente, float dir) {
        foreach (var y in new[] { 0.8f, 1.6f, 2.4f }) for (float x = x0; x <= x1 + 0.01f; x += (x1 - x0) / 3f) {
            var o = new Vector3(x, y, zFrente + 1.5f * dir);
            var hits = Physics.RaycastAll(o, new Vector3(0, 0, -dir), 12f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            var s = ""; foreach (var h in hits) s += $"{h.collider.name}@{h.point.z:F2} ";
            sb.AppendLine($"{nome} x={x:F1} y={y}: {s}");
        }
    }
    Linha("Pipas", 22.4f, 29.6f, 55f, 1); Linha("Wear", 11.4f, 18.6f, 55f, 1); Linha("Barb", 39.4f, 40.2f, 54.6f, 1);
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
        if (!(r.name.StartsWith("Casa_G121") || r.name.StartsWith("Casa_G122") || r.name.StartsWith("Casa_G124"))) continue;
        var b = r.bounds; sb.AppendLine($"R {r.name}: x {b.min.x:F2}..{b.max.x:F2} y {b.min.y:F2}..{b.max.y:F2} z {b.min.z:F2}..{b.max.z:F2}");
    }
    return sb.ToString();
} }

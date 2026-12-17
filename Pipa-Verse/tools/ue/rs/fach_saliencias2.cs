using UnityEngine; using System.Text; using System.Collections.Generic; using System.Linq;
// Agrupa os triângulos salientes (na frente da parede) de Laje G122 e Pedras G121/G122/G124 em blocos conectados por vértice.
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var (nome, zf) in new[] { ("Casa_G122_Laje", 55.0f), ("Casa_G121_Pedras", 55.0f), ("Casa_G122_Pedras", 55.0f), ("Casa_G124_Pedras", 54.61f), ("Casa_G121_Laje", 55.0f) }) {
        var r = GameObject.Find(nome)?.GetComponent<MeshFilter>(); if (!r) { sb.AppendLine(nome + " ?"); continue; }
        var m = r.sharedMesh; var v = m.vertices; var t = m.triangles; var M = r.transform.localToWorldMatrix;
        var blocos = new List<Bounds>();
        for (int i = 0; i < t.Length; i += 3) {
            Vector3 a = M.MultiplyPoint3x4(v[t[i]]), c = M.MultiplyPoint3x4(v[t[i + 1]]), d = M.MultiplyPoint3x4(v[t[i + 2]]);
            var cen = (a + c + d) / 3f; if (cen.z <= zf + 0.03f) continue;
            var b = new Bounds(a, Vector3.zero); b.Encapsulate(c); b.Encapsulate(d);
            int k = blocos.FindIndex(x => { var e = x; e.Expand(0.05f); return e.Intersects(b); });
            if (k < 0) blocos.Add(b); else { var e = blocos[k]; e.Encapsulate(b); blocos[k] = e; }
        }
        sb.AppendLine($"== {nome}: {blocos.Count} blocos");
        foreach (var b in blocos.OrderBy(b => b.min.x)) sb.AppendLine($"   x {b.min.x:F2}..{b.max.x:F2} y {b.min.y:F2}..{b.max.y:F2} z {b.min.z:F2}..{b.max.z:F2}");
    }
    return sb.ToString();
} }

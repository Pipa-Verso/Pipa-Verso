using UnityEngine; using System.Text; using System.Linq;
// Tudo que tem malha encostada nas frentes das 3 lojas (exceto as casas já analisadas), inclusive malhas combinadas: testa triângulos.
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var zonas = new[] { new Bounds(new Vector3(19.5f, 3f, 55.6f), new Vector3(22f, 6.2f, 1.6f)), new Bounds(new Vector3(38.65f, 1.6f, 55.0f), new Vector3(6.4f, 3.2f, 1.2f)) };
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
        if (r.name.StartsWith("Casa_G121") || r.name.StartsWith("Casa_G122") || r.name.StartsWith("Casa_G124") || r.name.StartsWith("Toldo_Casa_G124")) continue;
        if (!zonas.Any(z => z.Intersects(r.bounds))) continue;
        var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
        var m = mf.sharedMesh; int n = 0; var M = r.transform.localToWorldMatrix; var v = m.vertices; var t = m.triangles; var bb = new Bounds(); bool ini = false;
        for (int i = 0; i < t.Length; i += 3) {
            var c = (M.MultiplyPoint3x4(v[t[i]]) + M.MultiplyPoint3x4(v[t[i + 1]]) + M.MultiplyPoint3x4(v[t[i + 2]])) / 3f;
            if (!zonas.Any(z => z.Contains(c))) continue;
            n++; if (!ini) { bb = new Bounds(c, Vector3.zero); ini = true; } else bb.Encapsulate(c);
        }
        if (n > 0) { string cam = r.name; var p = r.transform.parent; while (p) { cam = p.name + "/" + cam; p = p.parent; } sb.AppendLine($"{cam}: {n} tri na zona, centros x {bb.min.x:F2}..{bb.max.x:F2} y {bb.min.y:F2}..{bb.max.y:F2} z {bb.min.z:F2}..{bb.max.z:F2}"); }
    }
    return sb.Length > 0 ? sb.ToString() : "nada encostado";
} }

using UnityEngine; using System.Text; using System.Collections.Generic;
// Bordas das ruas de ligação onde o chão vizinho é 0,2–1,2 m mais alto (degrau que a bike/jogador não sobe): agrupa por rua e lado.
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var ruas = GameObject.Find("ReeloCityBairros");
    foreach (Transform t in ruas.transform)
    {
        if (!t.name.StartsWith("Rua_")) continue;
        var col = t.GetComponent<Collider>(); if (!col) { sb.AppendLine(t.name + ": sem colisor"); continue; }
        var b = col.bounds; var pts = new List<(Vector3 p, Vector3 d, float dy, string viz)>();
        for (float x = b.min.x; x <= b.max.x; x += 1f)
            for (float z = b.min.z; z <= b.max.z; z += 1f)
            {
                if (!Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 120f) || h.collider != col) continue;
                foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                {
                    var q = new Vector3(x, 60, z) + d * 1f;
                    if (!Physics.Raycast(q, Vector3.down, out var h2, 120f) || h2.collider == col) continue;
                    float dy = h2.point.y - h.point.y;
                    if (dy > 0.2f && dy < 1.2f && !h2.collider.name.StartsWith("Rua_") && !h2.collider.name.Contains("Calcada") && !h2.collider.name.Contains("Casa") && !h2.collider.name.Contains("Predio"))
                        pts.Add((h.point, d, dy, h2.collider.name));
                }
            }
        // agrupa pontos vizinhos (mesma direção, até 2 m)
        var usado = new bool[pts.Count];
        for (int i = 0; i < pts.Count; i++)
        {
            if (usado[i]) continue; usado[i] = true; var g = new List<int> { i };
            for (int k = 0; k < g.Count; k++) for (int j = 0; j < pts.Count; j++)
                if (!usado[j] && pts[j].d == pts[i].d && Vector3.Distance(pts[j].p, pts[g[k]].p) <= 2.1f) { usado[j] = true; g.Add(j); }
            if (g.Count < 3) continue;
            var mn = pts[i].p; var mx = pts[i].p; float dmax = 0;
            foreach (var k in g) { mn = Vector3.Min(mn, pts[k].p); mx = Vector3.Max(mx, pts[k].p); dmax = Mathf.Max(dmax, pts[k].dy); }
            sb.AppendLine($"{t.name}: borda {g.Count} m, dir {pts[i].d}, de {mn} a {mx}, degrau até {dmax:F2} → {pts[i].viz}");
        }
    }
    return sb.Length == 0 ? "nenhum" : sb.ToString();
} }

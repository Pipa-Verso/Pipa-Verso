// [17/10/2026] Casas novas — onde estão os postes/fios que ficaram dentro das casas novas (só lê).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    var cidade = GameObject.Find("ReeloCityBairros"); var raiz = cidade.transform.Find("CasasNovas");
    var casas = new List<(Transform t, Bounds b)>();
    foreach (Transform g in raiz) foreach (Transform c in g) {
        var cols = c.GetComponentsInChildren<MeshCollider>(); if (cols.Length == 0) continue;
        var b = cols[0].bounds; foreach (var k in cols) b.Encapsulate(k.bounds); b.Expand(new Vector3(-0.6f, 0, -0.6f)); casas.Add((c, b)); }
    var s = new System.Text.StringBuilder();
    foreach (var r in cidade.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Poste_Rua") || r.name.StartsWith("Fios_LN"))) {
        var p = r.bounds.center; var pe = new Vector3(p.x, r.bounds.min.y + 0.1f, p.z);
        foreach (var (t, b) in casas) if (b.Contains(pe)) { s.Append($"{r.transform.parent.name}/{r.name} @{p} tam {r.bounds.size} dentro de {t.name}; "); break; }
    }
    return s.ToString();
} }

using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
// T08: só LÊ. Toda malha com material de vegetação (folha/flor/arbusto/planta/grama) e poucos triângulos.
public static class Script { public static string Run() {
  var rx = new System.Text.RegularExpressions.Regex("(?i)(arbust|flor|folh|leaf|leaves|planta|plant|bush|foliage|grama|grass|petal|copa|verde)");
  var g = new Dictionary<string, (int n, int tris, string mats, string ex)>();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
    var mats = string.Join(",", r.sharedMaterials.Where(x => x).Select(x => x.name)); if (!rx.IsMatch(mats)) continue;
    var m = mf.sharedMesh; int tris = 0; for (int i = 0; i < m.subMeshCount; i++) tris += (int)m.GetIndexCount(i) / 3;
    if (tris > 2000 || tris < 8) continue; if (m.bounds.size.magnitude > 15f) continue;
    var k = m.name; if (!g.ContainsKey(k)) g[k] = (0, tris, mats, Cam(r.transform) + " @" + r.transform.position.ToString("F0"));
    var v = g[k]; g[k] = (v.n + 1, v.tris, v.mats, v.ex);
  }
  var sb = new StringBuilder(); foreach (var kv in g.OrderByDescending(x => x.Value.n)) sb.AppendLine($"{kv.Value.n,5}x tris={kv.Value.tris,5} mesh={kv.Key} mats={kv.Value.mats} :: {kv.Value.ex}");
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/varredura_veg.txt", sb.ToString()); return "grupos " + g.Count;
}
static string Cam(Transform t) { var s = t.name; int d = 0; while (t.parent && d < 6) { t = t.parent; s = t.name + "/" + s; d++; } return s; }
}

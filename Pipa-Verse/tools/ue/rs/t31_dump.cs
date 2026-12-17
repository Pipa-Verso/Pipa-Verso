using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// 29/10 T31: SÓ LEITURA — unidades de prédio/casa feitas de .glb (agrupadas pelo ancestral com LODGroup ou o nó logo abaixo do contêiner)
public static class Script {
  static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new StringBuilder(); var uni = new Dictionary<Transform, List<MeshFilter>>(); var glb = new Dictionary<Transform, HashSet<string>>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      if (!mf.sharedMesh) continue; var p = AssetDatabase.GetAssetPath(mf.sharedMesh);
      if (!(p.Contains("PrediosCentro") || p.Contains("CasasNovas") || p.Contains("CasasFavelaLN") || p.Contains("Cenario/Vila") || p.Contains("Predios"))) continue;
      Transform u = mf.transform; Transform lg = null; for (var t = mf.transform; t; t = t.parent) if (t.GetComponent<LODGroup>()) lg = t;
      if (lg) u = lg; else { var t = mf.transform; while (t.parent && t.parent.parent && !t.parent.name.StartsWith("Predios") && !t.parent.name.StartsWith("Casas")) t = t.parent; u = t; }
      if (!uni.ContainsKey(u)) { uni[u] = new List<MeshFilter>(); glb[u] = new HashSet<string>(); }
      uni[u].Add(mf); glb[u].Add(System.IO.Path.GetFileNameWithoutExtension(p.Replace("/LOD/","/")));
    }
    foreach (var kv in uni.OrderBy(k => Cam(k.Key))) {
      var rs = kv.Value.Select(m => m.GetComponent<Renderer>()).Where(r => r).ToArray(); if (rs.Length == 0) continue;
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      long tri = kv.Value.Where(m => !m.name.Contains("LOD1") && !(m.transform.parent && m.transform.parent.name.Contains("LOD1"))).Sum(m => (long)m.sharedMesh.triangles.LongLength / 3);
      int col = kv.Key.GetComponentsInChildren<Collider>().Length;
      sb.AppendLine($"{Cam(kv.Key)}\t{string.Join(",", glb[kv.Key].Take(3))}\tc=({b.center.x:F1};{b.min.y:F1};{b.center.z:F1})\tsz=({b.size.x:F1};{b.size.y:F1};{b.size.z:F1})\ttri={tri}\tcol={col}");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T31_predios_feios/dump_cena.tsv", sb.ToString());
    return "unidades=" + uni.Count;
  }
}

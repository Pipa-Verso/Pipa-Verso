// T15 20/10: muretas/guardas da Laje Nova cujo corpo cruza a superfície de asfalto/calçada (leitura), agrupado em células de 3 m
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform;
  var pisos = new List<Collider>();
  foreach (var col in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) {
    var n = col.name; if ((n.Contains("Asfalto")||n.Contains("Calcada")) && col.enabled && col.gameObject.activeInHierarchy && col.bounds.Intersects(new Bounds(new Vector3(-10,8,330), new Vector3(300,40,200)))) pisos.Add(col);
  }
  var alvos = new List<MeshFilter>();
  foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) { var n=mf.name;
    if (n.Contains("Guarda")||n.Contains("Mureta")||n.Contains("Muro")||n.StartsWith("Escad")||n.StartsWith("Ponte")||n.StartsWith("Passarela")||n.Contains("Grade")) alvos.Add(mf); }
  foreach (var mf in alvos) {
    var m = mf.sharedMesh; if (!m || !m.isReadable) { sb.Append(mf.name).Append(" (nao legivel)\n"); continue; }
    var vs = m.vertices; var tr = mf.transform; var cel = new Dictionary<Vector2Int, (int k, float y, string p)>();
    for (int i=0;i<vs.Length;i++) { var w = tr.TransformPoint(vs[i]);
      foreach (var p in pisos) { if (p.Raycast(new Ray(new Vector3(w.x, w.y+0.2f, w.z), Vector3.down), out var h, 1.6f)) {
          var c = new Vector2Int(Mathf.FloorToInt(w.x/3), Mathf.FloorToInt(w.z/3)); cel.TryGetValue(c, out var e); cel[c]=(e.k+1, h.point.y, p.name); break; } } }
    if (cel.Count==0) continue;
    sb.Append(GetPath(mf.transform)).Append(" celulas=").Append(cel.Count).Append("\n");
    foreach (var kv in cel.OrderBy(q=>q.Key.x).ThenBy(q=>q.Key.y)) sb.Append("   x=").Append(kv.Key.x*3+1.5f).Append(" z=").Append(kv.Key.y*3+1.5f).Append(" n=").Append(kv.Value.k).Append(" piso_y=").Append(kv.Value.y.ToString("F2")).Append(" ").Append(kv.Value.p).Append("\n");
  }
  return sb.ToString(); }
  static string GetPath(Transform t){ return t.parent==null? t.name : GetPath(t.parent)+"/"+t.name; }
}

// T15 20/10: classifica cada trecho de mureta/guarda da Laje Nova sobre piso: CRUZA (piso no mesmo nível dos dois lados) ou BORDA (desnível de um lado)
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform;
  var chao = new List<Collider>(); var pisos = new List<Collider>();
  var zona = new Bounds(new Vector3(-10,8,330), new Vector3(300,40,200));
  foreach (var col in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) { if (!col.enabled||!col.gameObject.activeInHierarchy||!col.bounds.Intersects(zona)) continue;
    var n = col.name; bool p = n.Contains("Asfalto")||n.Contains("Calcada");
    if (p) pisos.Add(col);
    if (p || n.StartsWith("Chao")||n.StartsWith("Patamar")||n.StartsWith("Laje_Principal")||n.StartsWith("Praca_Piso")||n.StartsWith("Patio")) chao.Add(col); }
  float G(Vector3 q, float yref) { float best=-999; foreach (var c in chao) if (c.Raycast(new Ray(new Vector3(q.x,yref+2.5f,q.z),Vector3.down), out var h, 30) && h.point.y>best) best=h.point.y; return best; }
  foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) { var n=mf.name;
    if (!(n.Contains("Guarda")||n.StartsWith("Escad")||n.StartsWith("Ponte")||n.StartsWith("Passarela"))) continue;
    var m = mf.sharedMesh; var vall = m.vertices; var vs = m.triangles.Distinct().Select(ix => vall[ix]).ToArray(); var tr = mf.transform; var cel = new Dictionary<Vector2Int, List<Vector3>>();
    for (int i=0;i<vs.Length;i+=1) { var w = tr.TransformPoint(vs[i]);
      foreach (var p in pisos) if (p.Raycast(new Ray(new Vector3(w.x, w.y+0.2f, w.z), Vector3.down), out var h, 1.6f)) {
          var c = new Vector2Int(Mathf.FloorToInt(w.x/3), Mathf.FloorToInt(w.z/3)); if(!cel.TryGetValue(c,out var l)) cel[c]=l=new List<Vector3>(); l.Add(new Vector3(w.x,h.point.y,w.z)); break; } }
    if (cel.Count==0) continue;
    sb.Append(n).Append("\n");
    foreach (var kv in cel.OrderBy(q=>q.Key.x).ThenBy(q=>q.Key.y)) {
      var l = kv.Value; var c = new Vector3(l.Average(v=>v.x), l.Average(v=>v.y), l.Average(v=>v.z));
      int cruza=0; float queda=0; 
      for (int a=0;a<8;a++){ var d=Quaternion.Euler(0,a*22.5f,0)*Vector3.forward; float g1=G(c+d*1.8f,c.y), g2=G(c-d*1.8f,c.y);
        if (Mathf.Abs(g1-c.y)<0.45f && Mathf.Abs(g2-c.y)<0.45f) cruza++; queda=Mathf.Max(queda, c.y-g1, c.y-g2); }
      sb.Append("  (").Append(c.x.ToString("F1")).Append(",").Append(c.y.ToString("F2")).Append(",").Append(c.z.ToString("F1")).Append(") n=").Append(l.Count).Append(" dirs_mesmo_nivel=").Append(cruza).Append("/8 queda_max=").Append(queda.ToString("F2")).Append(cruza>=3&&queda<0.5f?"  CRUZA":"").Append("\n");
    }
  }
  return sb.ToString(); }
}

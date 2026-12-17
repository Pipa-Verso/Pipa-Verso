// T15 20/10: varre muretas/guardas da Laje Nova sobre asfalto/calçada (leitura)
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform;
  var pisos = new List<Collider>();
  foreach (Transform c in raiz) if (c.name=="Asfalto"||c.name=="Calcadas") pisos.AddRange(c.GetComponents<Collider>());
  // asfalto de outros (T7/T14 podem ter trocado) — qualquer collider com Asfalto/Calcada/Rua no nome perto
  foreach (var col in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) {
    var n = col.name; if ((n.Contains("Asfalto")||n.Contains("Calcada")||n.StartsWith("Rua")) && !pisos.Contains(col) && col.bounds.Intersects(new Bounds(new Vector3(-10,8,330), new Vector3(260,30,160)))) pisos.Add(col);
  }
  sb.Append("pisos: ").Append(string.Join(",", pisos.Select(p=>p.name+"@"+p.transform.parent?.name))).Append("\n");
  foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) {
    var n = mf.name; if (n=="Asfalto"||n=="Calcadas"||n.StartsWith("Chao")||n.StartsWith("Patamar")||n.StartsWith("Fios")||n.StartsWith("Ramal")) continue;
    var m = mf.sharedMesh; if (!m || !m.isReadable) { sb.Append(n).Append(" (nao legivel)\n"); continue; }
    var vs = m.vertices; var tr = mf.transform; int k=0; Bounds bb = new Bounds(); bool ini=false; float hmax=0;
    for (int i=0;i<vs.Length;i++) { var w = tr.TransformPoint(vs[i]);
      foreach (var p in pisos) { if (p.Raycast(new Ray(new Vector3(w.x, w.y+30, w.z), Vector3.down), out var h, 60) && w.y > h.point.y + 0.3f) {
          k++; hmax=Mathf.Max(hmax, w.y-h.point.y); if(!ini){bb=new Bounds(w,Vector3.zero);ini=true;} else bb.Encapsulate(w); break; } } }
    if (k>0) sb.Append(n).Append(" verts_sobre_piso=").Append(k).Append("/").Append(vs.Length).Append(" alt_max=").Append(hmax.ToString("F2")).Append(" caixa=").Append(bb.center).Append(bb.size).Append("\n");
  }
  return sb.ToString(); }
}

// 21/10/2026 — T02 v4: LEITURA (não grava nada): renderers e colliders do quarto do adulto num raio de 1,6 m do lugar dos pés
// escolhido para girar o carretel, em mundo (para conferir no Blender que o corpo não entra em nada durante a animação).
using UnityEngine; using UnityEditor; using System.Text; using System.Globalization;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder("[");
    var raiz = GameObject.Find("Interiores"); if (raiz == null) return "sem Interiores";
    var sala = raiz.transform.Find("Interior_prologo_adulto"); if (sala == null) return "sem sala";
    var pe = new Vector3(-800.77f, 300f, -801.08f); bool pri = true; int n = 0;
    foreach (var r in sala.GetComponentsInChildren<Renderer>(true)) {
      var b = r.bounds; var q = b.ClosestPoint(pe); q.y = pe.y; var d = new Vector2(q.x - pe.x, q.z - pe.z).magnitude;
      if (d > 1.6f) continue;
      var mf = r.GetComponent<MeshFilter>(); var t = r.transform;
      if (!pri) sb.Append(","); pri = false; n++;
      sb.Append("{\"n\":\"").Append(r.name).Append("\",\"c\":[").Append(b.center.x.ToString(ci)).Append(",").Append(b.center.y.ToString(ci)).Append(",").Append(b.center.z.ToString(ci))
        .Append("],\"e\":[").Append(b.extents.x.ToString(ci)).Append(",").Append(b.extents.y.ToString(ci)).Append(",").Append(b.extents.z.ToString(ci)).Append("],\"d\":").Append(d.ToString("0.###", ci));
      if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable && mf.sharedMesh.vertexCount < 20000) {
        sb.Append(",\"v\":["); var vs = mf.sharedMesh.vertices; for (int i = 0; i < vs.Length; i++) { var w = t.TransformPoint(vs[i]); if (i > 0) sb.Append(","); sb.Append(w.x.ToString("0.####", ci)).Append(",").Append(w.y.ToString("0.####", ci)).Append(",").Append(w.z.ToString("0.####", ci)); }
        sb.Append("],\"t\":["); var ts = mf.sharedMesh.triangles; for (int i = 0; i < ts.Length; i++) { if (i > 0) sb.Append(","); sb.Append(ts[i]); } sb.Append("]");
      }
      sb.Append("}");
    }
    sb.Append("]");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T02_girar_carretel/v4/vizinhos_unity.json", sb.ToString());
    return "ok " + n;
  }
}

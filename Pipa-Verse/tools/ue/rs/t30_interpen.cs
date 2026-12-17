using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
// 29/10 T30: SÓ LEITURA (modo de edição) — um prédio ENTRA no outro? Malha visual de cada um em colisor oculto (camada 31/30, HideAndDontSave);
// colunas de 0,5 m na interseção: intervalo ocupado de A x de B (raios de cima e de baixo). @ARG@ = A1>B1|A2>B2...
public static class Script {
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  static List<GameObject> Vis(GameObject u, int layer, out Bounds b) {
    var l = new List<GameObject>(); var rends = u.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !EhLod(r)).ToArray(); b = rends[0].bounds;
    foreach (var r in rends) { b.Encapsulate(r.bounds); var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var g = new GameObject("t30_vis"); g.hideFlags = HideFlags.HideAndDontSave; g.layer = layer; g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale;
      g.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; l.Add(g); }
    return l; }
  static bool Intervalo(Vector3 xz, float y0, float y1, int mask, out float lo, out float hi) {
    lo = hi = 0; bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    var a = Physics.RaycastAll(new Vector3(xz.x, y1 + 1, xz.z), Vector3.down, y1 - y0 + 2, mask, QueryTriggerInteraction.Collide);
    Physics.queriesHitBackfaces = hb; if (a.Length == 0) return false; lo = a.Min(h => h.point.y); hi = a.Max(h => h.point.y); return true; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    var sb = new StringBuilder();
    foreach (var par in "@ARG@".Split('|')) { var ab = par.Split('>'); var A = GameObject.Find(ab[0]); var B = GameObject.Find(ab[1]); if (!A || !B) { sb.AppendLine("NAO " + par); continue; }
      var la = Vis(A, 31, out var ba); var lb = Vis(B, 30, out var bb); Physics.SyncTransforms();
      float x0 = Mathf.Max(ba.min.x, bb.min.x), x1 = Mathf.Min(ba.max.x, bb.max.x), z0 = Mathf.Max(ba.min.z, bb.min.z), z1 = Mathf.Min(ba.max.z, bb.max.z);
      float y0 = Mathf.Min(ba.min.y, bb.min.y), y1 = Mathf.Max(ba.max.y, bb.max.y); int col = 0, sobre = 0; float maxSob = 0; Vector3 pior = Vector3.zero; float rx0 = 1e9f, rx1 = -1e9f, rz0 = 1e9f, rz1 = -1e9f;
      for (float x = x0 + 0.25f; x < x1; x += 0.5f) for (float z = z0 + 0.25f; z < z1; z += 0.5f) { col++;
        if (Intervalo(new Vector3(x, 0, z), y0, y1, 1 << 31, out var la0, out var la1) && Intervalo(new Vector3(x, 0, z), y0, y1, 1 << 30, out var lb0, out var lb1)) {
          float s = Mathf.Min(la1, lb1) - Mathf.Max(la0, lb0); if (s > 0.05f) { sobre++; rx0 = Mathf.Min(rx0, x); rx1 = Mathf.Max(rx1, x); rz0 = Mathf.Min(rz0, z); rz1 = Mathf.Max(rz1, z); if (s > maxSob) { maxSob = s; pior = new Vector3(x, Mathf.Max(la0, lb0), z); } } } }
      foreach (var g in la) Object.DestroyImmediate(g); foreach (var g in lb) Object.DestroyImmediate(g);
      sb.AppendLine($"{A.name}\t{B.name}\tcolunas={col}\tsobrepostas={sobre}\tarea_m2={sobre * 0.25f:F1}\talt_max={maxSob:F2}\tpior=({pior.x:F1};{pior.y:F1};{pior.z:F1})	regiao_x={rx0-0.25f:F2}..{rx1+0.25f:F2}	regiao_z={rz0-0.25f:F2}..{rz1+0.25f:F2}");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/interpen_@NOME@.txt", sb.ToString());
    return sb.ToString().Replace("\n", " | ").Replace("\t", " ");
  }
}

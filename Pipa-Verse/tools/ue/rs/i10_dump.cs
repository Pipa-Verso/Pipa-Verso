using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// 29/10 ITEM 10 (mais bikes na Reelo Bikes): LEITURA. Para cada marcador Pontos/loja_bikes_*: filhos da loja, portas,
// bikes perto, grade de alturas do chão em frente (raio de cima) e foto em MODO DE EDIÇÃO (câmera HideAndDontSave).
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item10_mais_bikes/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    Physics.SyncTransforms(); var sb = new StringBuilder();
    var pontos = GameObject.Find("Pontos");
    foreach (Transform m in pontos.transform) {
      if (!m.name.StartsWith("loja_bikes_")) continue;
      var loja = m.name.Substring(11); var p = m.position; var f = m.forward; var r = m.right;
      sb.AppendLine($"=== {m.name} pos {p:F2} frente {f:F2} direita {r:F2}");
      var raiz = GameObject.Find("Lojas_Rodas/PF_loja_bikes_" + loja);
      if (raiz) { foreach (Transform c in raiz.transform) { var rs = c.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(c.position, Vector3.zero); foreach (var x in rs) b.Encapsulate(x.bounds);
          var lp = m.InverseTransformPoint(b.center); sb.AppendLine($"  filho {c.name} centro(loc marcador x{lp.x:F2} y{lp.y:F2} z{lp.z:F2}) tam {b.size:F2} cols {c.GetComponentsInChildren<Collider>().Length}"); }
        foreach (var pa in raiz.GetComponentsInChildren<PipaVerse.PortaAutomatica>(true)) { var lp = m.InverseTransformPoint(pa.transform.position); sb.AppendLine($"  PORTA {pa.name} loc x{lp.x:F2} z{lp.z:F2}"); } }
      foreach (var bk in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None)) { var d = bk.transform.position - p; if (d.magnitude < 60) sb.AppendLine($"  BIKE {bk.name} a {d.magnitude:F1} m loc {m.InverseTransformPoint(bk.transform.position):F2}"); }
      // grade: x lateral -10..10, z frente -1..8 (passo 0,5)
      sb.AppendLine("  chão (linhas z=frente, colunas x -10..10 passo 1; altura cm rel. marcador / colisor):");
      for (float z = -1f; z <= 8.01f; z += 0.5f) { sb.Append($"   z{z,4:F1}:");
        for (float x = -10f; x <= 10.01f; x += 1f) { var q = p + r * x + f * z; float best = float.MinValue; string nm = "-";
          foreach (var h in Physics.RaycastAll(q + Vector3.up * 3f, Vector3.down, 6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (h.point.y > best) { best = h.point.y; nm = h.collider.name; }
          sb.Append(best > -1e5f ? $" {(best - p.y) * 100,5:F0}" : "    ..."); }
        sb.AppendLine(); }
      // colisores (não-chão) em volta da calçada: nome + centro local
      var vistos = new HashSet<Collider>();
      foreach (var c in Physics.OverlapBox(p + f * 3.5f + Vector3.up * 1.2f, new Vector3(12f, 1f, 5f), m.rotation, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
        if (!vistos.Add(c)) continue; var lp = m.InverseTransformPoint(c.bounds.center); var s = c.bounds.size; if (s.x > 30 || s.z > 30) continue;
        sb.AppendLine($"  COL {c.name} ({c.GetType().Name}) loc x{lp.x:F2} y{lp.y:F2} z{lp.z:F2} tam {s:F2} pai {(c.transform.parent ? c.transform.parent.name : "-")}"); }
      // foto
      var go = new GameObject("i10_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
      if (Camera.main) cam.CopyFrom(Camera.main); cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500;
      try { foreach (var (nome, pos) in new[] { ("frente", p + f * 14f + Vector3.up * 2.2f), ("esq", p + f * 11f - r * 10f + Vector3.up * 2.2f), ("dir", p + f * 11f + r * 10f + Vector3.up * 2.2f) }) {
          go.transform.position = pos; go.transform.LookAt(p + f * 2f + Vector3.up * 1f);
          var rt = RenderTexture.GetTemporary(1600, 900, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
          var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
          System.IO.File.WriteAllBytes(D + "fotos/dump_" + loja + "_" + nome + ".jpg", t.EncodeToJPG(88));
          RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); } }
      finally { Object.DestroyImmediate(go); }
    }
    System.IO.File.WriteAllText(D + "dump.txt", sb.ToString());
    return sb.ToString();
  }
}

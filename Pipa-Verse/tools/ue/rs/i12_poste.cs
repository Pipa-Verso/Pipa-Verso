// Item 12 (11/11/2026), 3ª passada FORA do Play: o perfil lateral de dentro de cada folha (o do meio da porta dupla, 3 cm,
// atravessando o eixo do vão) ficou na malha da fachada — um "poste" de 4 cm no meio da porta, que barrava o jogador. Ele é da
// folha: sai da fachada e entra na malha da folha (mesmo giro/dobradiça da i12_portas_abrir). Modo em tools/ue/i12_modo.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const float E = 0.05f, P = 0.06f;
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    var cena = EditorSceneManager.GetActiveScene(); if (cena.isDirty) return "ABORTADO: cena suja";
    bool aplicar = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/i12_modo.txt").Trim() == "aplicar";
    var sb = new StringBuilder();
    var lojas = new (string raiz, float d0, float d1, float yv)[] { ("PF_Shop_ReeloPipas", 25.15f, 26.85f, 55.1f), ("PF_Shop_ReeloWear", 14.15f, 15.85f, 55.1f), ("PF_Shop_BarbeariaDaQuebrada", 39.32f, 40.23f, 55.09f) };
    foreach (var L in lojas) {
      var raiz = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t => t.gameObject.scene == cena && t.name == L.raiz);
      var mf = raiz.GetComponentsInChildren<MeshFilter>(true).First(m => m.sharedMesh && m.sharedMesh.name.EndsWith("_sem_folhas"));
      var mr = mf.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; var tr = mf.transform; var v = m.vertices; var nr = m.normals; var uv = m.uv;
      float xm = (L.d0 + L.d1) / 2f;
      bool Na(Vector3 w) => Mathf.Abs(w.x - xm) < 0.03f && w.y > 0.075f && w.y < 2.055f && w.z > L.yv - 0.055f && w.z < L.yv + 0.075f;
      var tirar = new List<(Vector3[] w, int[] idx, int s)>(); var novos = new List<int[]>(); var porFolha = new List<(Vector3 w, Vector3 n, Vector2 uv, Material mat)>[] { new List<(Vector3, Vector3, Vector2, Material)>(), new List<(Vector3, Vector3, Vector2, Material)>() };
      for (int s = 0; s < m.subMeshCount; s++) {
        var t = m.GetTriangles(s); var fica = new List<int>();
        for (int i = 0; i < t.Length; i += 3) {
          var w = new[] { tr.TransformPoint(v[t[i]]), tr.TransformPoint(v[t[i + 1]]), tr.TransformPoint(v[t[i + 2]]) };
          if (!(Na(w[0]) && Na(w[1]) && Na(w[2]))) { fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]); continue; }
          tirar.Add((w, new[] { t[i], t[i + 1], t[i + 2] }, s));
        }
        novos.Add(fica.ToArray());
      }
      // cada perfil é uma caixa: junta os triângulos que se tocam (vértice na mesma posição, 1 mm) e decide a folha pela caixa inteira
      var pai = Enumerable.Range(0, tirar.Count).ToArray();
      int Raiz(int x) { while (pai[x] != x) x = pai[x] = pai[pai[x]]; return x; }
      var porPos = new Dictionary<Vector3Int, int>();
      for (int i = 0; i < tirar.Count; i++) foreach (var w in tirar[i].w) { var q = Vector3Int.RoundToInt(w * 1000f); if (porPos.TryGetValue(q, out var o)) pai[Raiz(i)] = Raiz(o); else porPos[q] = i; }
      var grupos = Enumerable.Range(0, tirar.Count).GroupBy(Raiz);
      foreach (var g in grupos) {
        float cx = g.SelectMany(i => tirar[i].w).Average(w => w.x); int k = cx < xm ? 0 : 1;
        foreach (var i in g) for (int j = 0; j < 3; j++) { int a = tirar[i].idx[j]; int s2 = tirar[i].s; porFolha[k].Add((tirar[i].w[j], tr.TransformDirection(nr[a]), uv.Length > a ? uv[a] : Vector2.zero, mr.sharedMaterials[Mathf.Min(s2, mr.sharedMaterials.Length - 1)])); }
      }
      sb.AppendLine($"{L.raiz}: perfil do meio folha0 {porFolha[0].Count / 3} tri, folha1 {porFolha[1].Count / 3} tri");
      for (int k = 0; k < 2; k++) if (porFolha[k].Count > 0) { var xs = porFolha[k].Select(a => a.w.x); sb.AppendLine($"   folha{k} x {xs.Min():F3}..{xs.Max():F3}"); }
      if (!aplicar) continue;
      Undo.RecordObject(m, "i12"); for (int s = 0; s < novos.Count; s++) m.SetTriangles(novos[s], s); m.RecalculateBounds(); EditorUtility.SetDirty(m);
      var mc = mf.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; EditorUtility.SetDirty(mc); }
      for (int k = 0; k < 2; k++) {
        if (porFolha[k].Count == 0) continue;
        var go = raiz.Find($"Porta_Folha_{k}_aberta"); var fmf = go.GetComponent<MeshFilter>(); var fmr = go.GetComponent<MeshRenderer>(); var fm = fmf.sharedMesh;
        var H = new Vector3(k == 0 ? L.d0 + E / 2f : L.d1 - E / 2f, 0f, L.yv - P / 2f);
        var vs = fm.vertices.ToList(); var ns = fm.normals.ToList(); var us = fm.uv.ToList(); var mats = fmr.sharedMaterials.ToList();
        var tris = Enumerable.Range(0, fm.subMeshCount).Select(s => fm.GetTriangles(s).ToList()).ToList();
        foreach (var a in porFolha[k]) {
          int si = mats.IndexOf(a.mat); if (si < 0) { mats.Add(a.mat); tris.Add(new List<int>()); si = mats.Count - 1; }
          tris[si].Add(vs.Count); vs.Add(a.w - H); ns.Add(a.n); us.Add(a.uv);
        }
        Undo.RecordObject(fm, "i12"); fm.Clear(); fm.SetVertices(vs); fm.SetNormals(ns); fm.SetUVs(0, us); fm.subMeshCount = tris.Count;
        for (int s = 0; s < tris.Count; s++) fm.SetTriangles(tris[s], s);
        fm.RecalculateBounds(); fm.RecalculateTangents(); EditorUtility.SetDirty(fm);
        if (fmr.sharedMaterials.Length != mats.Count) { fmr.sharedMaterials = mats.ToArray(); EditorUtility.SetDirty(fmr); }
        var bc = go.GetComponent<BoxCollider>(); var b = fm.bounds;
        bc.center = new Vector3(b.center.x, b.center.y, 0f); bc.size = new Vector3(b.size.x, b.size.y, 0.05f); EditorUtility.SetDirty(bc);   // vidro+perfil, sem o puxador
        sb.AppendLine($"   folha{k}: malha com {vs.Count} vért, colisor x {b.min.x:F3}..{b.max.x:F3} (local)");
      }
    }
    if (aplicar) { AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); sb.AppendLine("cena e malhas salvas"); }
    return sb.ToString();
  }
}

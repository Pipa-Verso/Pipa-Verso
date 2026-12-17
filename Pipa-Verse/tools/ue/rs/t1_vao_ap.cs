// [20/10/2026] T1 — vão entre a calçada e o pé da parede das casas/lojas (achado do T10: mecânica, parede z 55,0, calçada termina
// em 55,275, fundo na grama y −0,08). Para cada aresta de BORDA do topo das calçadas da MalhaViaria: raio horizontal para fora (30 cm
// acima da calçada); se bate numa parede (normal horizontal, de frente) a ≤ 0,6 m e o chão no meio do vão está > 2 cm abaixo da
// calçada → faixa de calçada da borda até 3 cm DENTRO da parede, mesma altura, mesmo material e UV (mundo/2).
// Saída: objeto novo MalhaViaria/Calcada_encosto_T1 (malha Assets/.../MalhaViaria/Calcada_encosto_T1.asset, MeshCollider).
// Laje Nova (x −200..180, z 190..460) fica fora (T5–T15). ARG: medir | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "aplicar";
  static bool LN(Vector3 p) => p.x > -200 && p.x < 180 && p.z > 190 && p.z < 460;
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var mv = GameObject.Find("ReeloCityBairros").transform.Find("MalhaViaria");
    var velho = mv.Find("Calcada_encosto_T1"); if (velho) { if (ARG == "aplicar") Object.DestroyImmediate(velho.gameObject); else velho.gameObject.SetActive(false); Physics.SyncTransforms(); }
    var I = System.Globalization.CultureInfo.InvariantCulture;
    var V2 = new List<Vector3>(); var U2 = new List<Vector2>(); var porMat = new Dictionary<Material, List<int>>(); var mats = new List<Material>();
    int arestas = 0, faixas = 0; float maxd = 0, soma = 0; var amostras = new List<string>(); var colid = new Dictionary<string, int>();
    foreach (Transform t in mv) {
      if (!(t.name == "Calcadas" || t.name.StartsWith("Calcada_"))) continue; if (t.name == "Calcada_encosto_T1") continue;
      var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); if (!mf || !mr) continue; var m = mf.sharedMesh; var V = m.vertices; var M = t.localToWorldMatrix; var sm = mr.sharedMaterials;
      for (int s = 0; s < m.subMeshCount - 1; s++) { // última submalha = meio-fio
        var tr = m.GetTriangles(s); var cont = new Dictionary<(long, long), (int a, int b, int c, int n)>();
        long Q(Vector3 p) => ((long)Mathf.RoundToInt(p.x * 500) + 2000000) * 4000000L + ((long)Mathf.RoundToInt(p.z * 500) + 2000000);
        var W = new Vector3[V.Length]; for (int i = 0; i < V.Length; i++) W[i] = M.MultiplyPoint3x4(V[i]);
        for (int i = 0; i < tr.Length; i += 3) { var nn = Vector3.Cross(W[tr[i + 1]] - W[tr[i]], W[tr[i + 2]] - W[tr[i]]); if (nn.sqrMagnitude < 1e-12f || nn.normalized.y < 0.85f) continue;
          for (int k = 0; k < 3; k++) { int a = tr[i + k], b = tr[i + (k + 1) % 3], c = tr[i + (k + 2) % 3]; var qa = Q(W[a]); var qb = Q(W[b]); var key = qa < qb ? (qa, qb) : (qb, qa);
            if (cont.TryGetValue(key, out var e)) cont[key] = (e.a, e.b, e.c, e.n + 1); else cont[key] = (a, b, c, 1); } }
        foreach (var e in cont.Values) { if (e.n != 1) continue; var a = W[e.a]; var b = W[e.b]; var c = W[e.c]; var mid = (a + b) / 2f; if (LN(mid)) continue;
          var ed = b - a; ed.y = 0; float len = ed.magnitude; if (len < 0.02f) continue; var n = new Vector3(ed.z, 0, -ed.x) / len; if (Vector3.Dot(n, c - mid) > 0) n = -n; arestas++;
          // parede?
          float Dist(Vector3 p) { var o = p - n * 0.05f + Vector3.up * 0.3f; if (Physics.Raycast(o, n, out var h, 1.05f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.3f && Vector3.Dot(h.normal, n) < -0.7f) return h.distance - 0.05f; return -1; }
          int np = Mathf.Max(1, Mathf.CeilToInt(len / 0.5f)); var A0 = a; var B0 = b;
          for (int q = 0; q < np; q++) { a = Vector3.Lerp(A0, B0, (float)q / np); b = Vector3.Lerp(A0, B0, (float)(q + 1) / np); mid = (a + b) / 2f;
          float da = Dist(Vector3.Lerp(a, b, 0.05f)), db = Dist(Vector3.Lerp(a, b, 0.95f)), dm = Dist(mid); if (da < 0.01f || db < 0.01f || dm < 0.01f) continue; if (da > 1.0f || db > 1.0f) continue;
          var pm = mid + n * (dm * 0.5f) + Vector3.up * 0.25f; if (Physics.Raycast(pm, Vector3.down, out var hd, 2f, ~0, QueryTriggerInteraction.Ignore) && hd.point.y > mid.y - 0.02f) continue;
          // [02/12/2026 item 03, "calçada bugada"] o encosto só fecha o vão calçada→PAREDE; se o chão do vão é a PISTA (asfalto da
          // MalhaViaria), a borda é a guia da rua e o "obstáculo" é poste/semáforo/colisor solto: nunca pôr calçada em cima da rua.
          if (hd.collider && hd.collider.transform.parent == mv && hd.collider.name.StartsWith("Asfalto")) continue;
          Physics.Raycast(mid - n * 0.05f + Vector3.up * 0.3f, n, out var hw, 1.05f); var cn = hw.collider ? hw.collider.name : "?"; colid[cn] = colid.TryGetValue(cn, out var z) ? z + 1 : 1;
          faixas++; maxd = Mathf.Max(maxd, dm); soma += dm; if (amostras.Count < 25 && faixas % 7 == 1) amostras.Add($"({mid.x.ToString("F1", I)},{mid.z.ToString("F1", I)}) vão {dm.ToString("F2", I)} m fundo {(hd.collider ? hd.point.y.ToString("F2", I) : "nada")} parede {cn}");
          var mat = s < sm.Length ? sm[s] : sm[0]; if (!porMat.TryGetValue(mat, out var l)) { porMat[mat] = l = new List<int>(); mats.Add(mat); }
          var a2 = a + n * (da + 0.03f); var b2 = b + n * (db + 0.03f); int i0 = V2.Count; foreach (var p in new[] { a, b, b2, a2 }) { V2.Add(p); U2.Add(new Vector2(p.x * 0.5f, p.z * 0.5f)); }
          if (Vector3.Cross(V2[i0 + 1] - V2[i0], V2[i0 + 2] - V2[i0]).y > 0) l.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 }); else l.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 }); } } } }
    var rel = $"arestas de borda {arestas}, vãos fechados {faixas}, vão médio {(faixas > 0 ? soma / faixas : 0):F2} m, máx {maxd:F2} m | paredes: " + string.Join(", ", colid.OrderByDescending(x => x.Value).Take(10).Select(x => x.Key + " " + x.Value)) + " | " + string.Join(" ; ", amostras);
    if (ARG != "aplicar") { if (velho) velho.gameObject.SetActive(true); return "MEDIR: " + rel; }
    var nm = new Mesh { name = "Calcada_encosto_T1", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; nm.SetVertices(V2); nm.SetUVs(0, U2); nm.subMeshCount = mats.Count;
    for (int s = 0; s < mats.Count; s++) nm.SetTriangles(porMat[mats[s]], s, false); nm.RecalculateNormals(); nm.RecalculateBounds(); nm.RecalculateTangents();
    string p0 = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Calcada_encosto_T1.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p0)) AssetDatabase.DeleteAsset(p0); AssetDatabase.CreateAsset(nm, p0);
    var go = new GameObject("Calcada_encosto_T1"); go.transform.SetParent(mv, false); go.isStatic = mv.Find("Calcadas").gameObject.isStatic;
    GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(mv.Find("Calcadas").gameObject)); go.layer = mv.Find("Calcadas").gameObject.layer;
    go.AddComponent<MeshFilter>().sharedMesh = nm; var r2 = go.AddComponent<MeshRenderer>(); r2.sharedMaterials = mats.ToArray(); r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<MeshCollider>().sharedMesh = nm;
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(go.scene);
    return "APLICADO: " + rel + " salva=" + EditorSceneManager.SaveScene(go.scene);
  }
}

// [20/10/2026] T1 — esquina da Praça (≈955; −45/−54): fim da calçada (Calcadas, 0,15) contra a grama com cunhas do tapa-frestas
// em escada (asfalto 0,00 a 0,15) e uma tira de Asfalto_ruas (0,00) de 25 cm — recorte escuro em escada.
// Correção: (1) tira do Preenchimento_frestas os triângulos das duas cunhas (centro em x 954,9..959, z −47,8..−44,8 e −54,3..−51,4);
// (2) tira do(s) Asfalto_ruas os triângulos da tira (x 954,8..955,7, z −55..−44); (3) malha nova MalhaViaria/Esquina_praca_T1:
// meio-fio vertical (Meio_fio.002) em toda borda de cima de Calcadas/Quarteirao_11/Quarteirao_03 nessa esquina que dá para a grama
// (> 5 cm abaixo), da borda até 2 cm abaixo da grama, segmentos ≤ 0,5 m (segue a curva do quarteirão). ARG medir|aplicar. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  static bool CunhaA(Vector3 c) => c.x > 959.4f && c.x < 961.3f && c.z > -44.6f && c.z < -42.25f;
  static bool CunhaB(Vector3 c) => false;
  static bool Tira(Vector3 c) => c.x > 954.8f && c.x < 955.7f && c.z > -55f && c.z < -44f;
  static bool Regiao(Vector3 c) => c.x > 959.3f && c.x < 961.6f && c.z > -44.8f && c.z < -41.9f;
  static Mesh SemTris(GameObject go, System.Func<Vector3, bool> fora, string nome, out int tirados) {
    var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var V = m.vertices; var M = go.transform.localToWorldMatrix; tirados = 0;
    var nm = Object.Instantiate(m); nm.name = nome;
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var l = new List<int>();
      for (int i = 0; i < t.Length; i += 3) { var c = (M.MultiplyPoint3x4(V[t[i]]) + M.MultiplyPoint3x4(V[t[i + 1]]) + M.MultiplyPoint3x4(V[t[i + 2]])) / 3f; if (fora(c)) { tirados++; continue; } l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); }
      nm.SetTriangles(l, s, false); }
    nm.RecalculateBounds(); return nm; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var log = new System.Text.StringBuilder();
    var cid = GameObject.Find("ReeloCityBairros").transform; var mv = cid.Find("MalhaViaria");
    var fr = mv.Find("Preenchimento_frestas").gameObject; var calc = mv.Find("Calcadas").gameObject;
    var meio = calc.GetComponent<MeshRenderer>().sharedMaterials.First(x => x && x.name == "Meio_fio.002");
    var frN = SemTris(fr, c => CunhaA(c) || CunhaB(c), "Preenchimento_frestas_T1f", out int tf); log.Append($"frestas tirados {tf}; ");
    var asfs = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f => f.name == "Asfalto_ruas" && f.sharedMesh && f.sharedMesh.isReadable).ToList();
    var asfN = new Dictionary<GameObject, Mesh>(); foreach (var a in asfs.Take(0)) { var nm = SemTris(a.gameObject, Tira, a.sharedMesh.name + "_T1e", out int ta); if (ta > 0) { asfN[a.gameObject] = nm; log.Append($"{a.name} tirados {ta}; "); } }
    var colA = asfs.Select(a => a.GetComponent<Collider>()).Where(c => c).ToList(); var colF = fr.GetComponent<Collider>();
    // meio-fio: bordas de cima dos 3 pisos na região
    var V2 = new List<Vector3>(); var T2 = new List<int>(); int faces = 0; float compr = 0;
    foreach (var nome in new[] { "Preenchimento_frestas", "Quarteirao_11", "Quadras_novas_lotes" }) {
      var go = nome == "Preenchimento_frestas" ? fr : nome == "Quadras_novas_lotes" ? mv.Find(nome).gameObject : GameObject.Find(nome); if (!go) { log.Append("SEM " + nome + "; "); continue; }
      var m = go == fr ? frN : go.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var M = go.transform.localToWorldMatrix;
      var ar = new Dictionary<(long, long), (Vector3 a, Vector3 b, Vector3 c, int n)>(); long Q(Vector3 p) => ((long)Mathf.RoundToInt(p.x * 500) + 2000000) * 4000000L + ((long)Mathf.RoundToInt(p.z * 500) + 2000000);
      var sm = go.GetComponent<MeshRenderer>().sharedMaterials;
      for (int s = 0; s < m.subMeshCount; s++) { if (sm.Length > s && sm[s] && sm[s].name.StartsWith("Meio_fio")) continue; var t = m.GetTriangles(s);
        for (int i = 0; i < t.Length; i += 3) { var w = new[] { M.MultiplyPoint3x4(V[t[i]]), M.MultiplyPoint3x4(V[t[i + 1]]), M.MultiplyPoint3x4(V[t[i + 2]]) }; var cc = (w[0] + w[1] + w[2]) / 3f; if (!Regiao(cc)) continue;
          var nn = Vector3.Cross(w[1] - w[0], w[2] - w[0]); if (nn.sqrMagnitude < 1e-12f || nn.normalized.y < 0.85f) continue;
          for (int k = 0; k < 3; k++) { var a = w[k]; var b = w[(k + 1) % 3]; var qa = Q(a); var qb = Q(b); var key = qa < qb ? (qa, qb) : (qb, qa); if (ar.TryGetValue(key, out var e)) ar[key] = (e.a, e.b, e.c, e.n + 1); else ar[key] = (a, b, w[(k + 2) % 3], 1); } } }
      foreach (var e in ar.Values) { if (e.n != 1) continue; var a = e.a; var b = e.b; var ed = b - a; ed.y = 0; float len = ed.magnitude; if (len < 0.01f) continue;
        var n = new Vector3(ed.z, 0, -ed.x) / len; var mid = (a + b) / 2f; if (Vector3.Dot(n, e.c - mid) > 0) n = -n; if (!Regiao(mid)) continue;
        // chão do lado de fora (ignorando frestas/asfalto que saem)
        var hits = Physics.RaycastAll(mid + n * 0.12f + Vector3.up * 1f, Vector3.down, 3f).Where(h => h.collider != colF).OrderByDescending(h => h.point.y).ToList();
        if (hits.Count == 0 || colA.Contains(hits[0].collider)) continue; float yc = hits[0].point.y; if (yc > Mathf.Min(a.y, b.y) - 0.05f) continue;
        int np = Mathf.Max(1, Mathf.CeilToInt(len / 0.5f));
        for (int q = 0; q < np; q++) { var p0 = Vector3.Lerp(a, b, (float)q / np); var p1 = Vector3.Lerp(a, b, (float)(q + 1) / np); int i0 = V2.Count;
          V2.Add(p0); V2.Add(p1); V2.Add(new Vector3(p1.x, yc - 0.02f, p1.z)); V2.Add(new Vector3(p0.x, yc - 0.02f, p0.z));
          var nf = Vector3.Cross(V2[i0 + 1] - V2[i0], V2[i0 + 2] - V2[i0]); if (Vector3.Dot(nf, n) > 0) T2.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 }); else T2.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 }); faces++; }
        compr += len; } }
    // tira exposta do asfalto antigo (borda x = 955,30, z −83..163) entre o piso e a grama: tampa na altura do piso + meio-fio na borda
    var V3 = new List<Vector3>(); var T3 = new List<int>(); int run0 = -1; float yrun = 0; int tiras = 0; float comprT = 0;
    System.Action<float, float, float> Tampa = (za, zb, yt) => { int i0 = V3.Count; float xa = 954.95f, xb = 955.32f;
      V3.Add(new Vector3(xa, yt, za)); V3.Add(new Vector3(xa, yt, zb)); V3.Add(new Vector3(xb, yt, zb)); V3.Add(new Vector3(xb, yt, za)); T3.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
      int nz = Mathf.Max(1, Mathf.CeilToInt((zb - za) / 0.5f)); for (int q = 0; q < nz; q++) { float z0 = Mathf.Lerp(za, zb, (float)q / nz), z1 = Mathf.Lerp(za, zb, (float)(q + 1) / nz); int j0 = V2.Count;
        V2.Add(new Vector3(xb, yt, z0)); V2.Add(new Vector3(xb, yt, z1)); V2.Add(new Vector3(xb, -0.10f, z1)); V2.Add(new Vector3(xb, -0.10f, z0));
        var nf = Vector3.Cross(V2[j0 + 1] - V2[j0], V2[j0 + 2] - V2[j0]); if (nf.x > 0) T2.AddRange(new[] { j0, j0 + 1, j0 + 2, j0, j0 + 2, j0 + 3 }); else T2.AddRange(new[] { j0, j0 + 2, j0 + 1, j0, j0 + 3, j0 + 2 }); faces++; }
      tiras++; comprT += zb - za; };
    float Topo(Vector3 o, out Collider col) { var h = Physics.RaycastAll(o + Vector3.up, Vector3.down, 3f).Where(x => x.collider != colF).OrderByDescending(x => x.point.y).FirstOrDefault(); col = h.collider; return col ? h.point.y : -9; }
    for (int k = 0; k < 0; k++) { float z = -83f + k * 0.25f; bool exp = false; float yw = 0;
      var yt = Topo(new Vector3(955.15f, 0, z), out var ct); if (ct && colA.Contains(ct)) { yw = Topo(new Vector3(954.85f, 0, z), out var cw); var yl = Topo(new Vector3(955.5f, 0, z), out var cl);
        exp = cw && !colA.Contains(cw) && yw > 0.07f && yw < 0.2f && cl && yl < yt - 0.03f; }
      if (exp && run0 < 0) { run0 = k; yrun = yw; } else if ((!exp || Mathf.Abs(yw - yrun) > 0.02f) && run0 >= 0) { Tampa(-83f + run0 * 0.25f - 0.125f, z - 0.125f, yrun - 0.004f); run0 = exp ? k : -1; yrun = yw; } }
    log.Append($"tiras de asfalto tampadas {tiras} ({comprT:F1} m); ");
    log.Append($"meio-fio novo: {faces} segmentos (≤0,5 m), {compr:F1} m; ");
    if (ARG != "aplicar") return "MEDIR: " + log;
    const string P = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/";
    Mesh Gravar(Mesh nm) { string p = P + nm.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p)) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(nm, p); return nm; }
    void Trocar(GameObject g, Mesh nm) { var mf = g.GetComponent<MeshFilter>(); var old = mf.sharedMesh; mf.sharedMesh = Gravar(nm); var mc = g.GetComponent<MeshCollider>(); if (mc && (mc.sharedMesh == old || g == fr)) mc.sharedMesh = nm; EditorUtility.SetDirty(g); }
    Trocar(fr, frN); foreach (var kv in asfN) { var mc = kv.Key.GetComponent<MeshCollider>(); Trocar(kv.Key, kv.Value); if (mc) mc.sharedMesh = kv.Value; }
    var velho = mv.Find("Esquina_praca2_T1"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var nmc = new Mesh { name = "Esquina_praca2_T1" }; nmc.SetVertices(V2); nmc.SetTriangles(T2, 0); var uv = V2.Select(v => new Vector2((v.x + v.z) * 0.5f, v.y * 0.5f)).ToList(); nmc.SetUVs(0, uv); nmc.RecalculateNormals(); nmc.RecalculateBounds(); nmc.RecalculateTangents(); Gravar(nmc);
    var go2 = new GameObject("Esquina_praca2_T1"); go2.transform.SetParent(mv, false); GameObjectUtility.SetStaticEditorFlags(go2, GameObjectUtility.GetStaticEditorFlags(calc)); go2.layer = calc.layer;
    go2.AddComponent<MeshFilter>().sharedMesh = nmc; go2.AddComponent<MeshRenderer>().sharedMaterial = meio; go2.AddComponent<MeshCollider>().sharedMesh = nmc;
    if (V3.Count > 0) { var matC = calc.GetComponent<MeshRenderer>().sharedMaterials.First(x => x && x.name == "Rua_Calcada"); var nt = new Mesh { name = "Esquina_praca_tampa_T1" }; nt.SetVertices(V3); nt.SetTriangles(T3, 0); nt.SetUVs(0, V3.Select(v => new Vector2(v.x * 0.5f, v.z * 0.5f)).ToList()); nt.RecalculateNormals(); nt.RecalculateBounds(); nt.RecalculateTangents(); Gravar(nt);
      var velhoT = mv.Find("Esquina_praca2_tampa_T1"); if (velhoT) Object.DestroyImmediate(velhoT.gameObject);
      var g3 = new GameObject("Esquina_praca_tampa_T1"); g3.transform.SetParent(mv, false); GameObjectUtility.SetStaticEditorFlags(g3, GameObjectUtility.GetStaticEditorFlags(calc)); g3.layer = calc.layer;
      g3.AddComponent<MeshFilter>().sharedMesh = nt; g3.AddComponent<MeshRenderer>().sharedMaterial = matC; g3.AddComponent<MeshCollider>().sharedMesh = nt; }
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(go2.scene);
    return "APLICADO: " + log + " salva=" + EditorSceneManager.SaveScene(go2.scene); } }

// [20/10/2026] T1 — CALÇADA EMENDADA (Eduardo: calçada com 3 texturas, terra/grama + pedrinhas + lajota, corte serrilhado).
// Causa: (1) MalhaViaria/Preenchimento_frestas (tapa-frestas de 07–08/10, grade em escada de 0,25 m) ficou com os materiais ANTIGOS
//   (calcada = lajota, Calcada_rua, Asfalto.002…) quando as calçadas/ruas ganharam as texturas ambientCG em 19/10 → a lajota aparece
//   em escada entre as calçadas; e tem triângulos empilhados (até 6 cópias no mesmo lugar, materiais diferentes → z-fight).
//   (2) Bairro_Arena/Calcada_externa.001 (pedrinhas, UV 0,4) é a faixa do lado da rua na MESMA calçada da MalhaViaria (Rua_Calcada,
//   UV 0,5) → duas texturas no mesmo trecho, emenda irregular. (3) MalhaViaria/Lotes_predios_removidos: retângulos de lajota
//   (calcada, 1 cm abaixo) no meio da calçada do Centro.
// Correção (malhas NOVAS *_T1.asset; as antigas ficam intactas como backup):
//   a) Calcada_externa.001 → material e UV (mundo/2) da calçada vizinha da MalhaViaria (Rua_Calcada) — um trecho, uma textura.
//   b) Preenchimento_frestas: cada triângulo de cima recebe o material E o mapeamento UV da superfície vizinha mais próxima (mesma
//      altura ±7 cm) → a tampa vira continuação exata da calçada/asfalto ao lado (sem lajota, sem escada visível); cópias empilhadas
//      saem. Laje Nova (x −200..180, z 190..460) fica como está (tópicos T5–T15).
//   c) Lotes_predios_removidos: topo com material/UV da calçada em volta e na altura dela (−4 mm).
// ARG: "medir" = só calcula e conta (não grava); "aplicar" = grava assets + cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  const string ARG = "@ARG@";
  const float G = 0.25f;
  struct HT { public Vector3 a, b, c; public Vector2 ua, ub, uc; public Material m; }
  static List<HT> hosts = new List<HT>();
  static Dictionary<long, List<(int t, float y)>> grade = new Dictionary<long, List<(int, float)>>();
  static long K(int gx, int gz) => (long)(gx + 100000) * 1000000L + (gz + 100000);
  static bool LN(Vector3 p) => (p.x > -200 && p.x < 180 && p.z > 190 && p.z < 460) || (p.x > -35 && p.x < 20 && p.z > 25 && p.z < 75); // Laje Nova (T5–T15) e mecânica (T9/T10) ficam intactas
  static readonly Regex APOSENTADO = new Regex(@"^(calcada|Calcada_mosaico|Calcada_rua|LN_calcada|asfalto|Asfalto\.00\d|LN_asfalto|tri_asfalto.*|tri_pedra_calcada.*)$");
  static Vector2 UVde(HT h, Vector3 p) {
    float den = (h.b.x - h.a.x) * (h.c.z - h.a.z) - (h.c.x - h.a.x) * (h.b.z - h.a.z);
    float u = ((p.x - h.a.x) * (h.c.z - h.a.z) - (h.c.x - h.a.x) * (p.z - h.a.z)) / den, w = ((h.b.x - h.a.x) * (p.z - h.a.z) - (p.x - h.a.x) * (h.b.z - h.a.z)) / den;
    return h.ua + u * (h.ub - h.ua) + w * (h.uc - h.ua); }
  static float Yde(HT h, Vector3 p) {
    float den = (h.b.x - h.a.x) * (h.c.z - h.a.z) - (h.c.x - h.a.x) * (h.b.z - h.a.z);
    float u = ((p.x - h.a.x) * (h.c.z - h.a.z) - (h.c.x - h.a.x) * (p.z - h.a.z)) / den, w = ((h.b.x - h.a.x) * (p.z - h.a.z) - (p.x - h.a.x) * (h.b.z - h.a.z)) / den;
    return h.a.y + u * (h.b.y - h.a.y) + w * (h.c.y - h.a.y); }
  // vizinho mais próximo (2D + 20×|dy|) dentro de R metros
  static int Achar(Vector3 p, float R, float tol, Material orig) {
    int cx = Mathf.RoundToInt(p.x / G), cz = Mathf.RoundToInt(p.z / G), n = Mathf.CeilToInt(R / G); int best = -1; float bs = 1e9f;
    for (int r = 0; r <= n; r++) {
      if (best >= 0 && (r - 1) * G > bs + 0.5f) break;
      for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++) { if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r) continue;
        if (!grade.TryGetValue(K(cx + dx, cz + dz), out var l)) continue;
        float d2 = Mathf.Sqrt(((cx + dx) * G - p.x) * ((cx + dx) * G - p.x) + ((cz + dz) * G - p.z) * ((cz + dz) * G - p.z));
        foreach (var e in l) { float dy = Mathf.Abs(e.y - p.y); if (dy > tol) continue; float s = d2 + 20f * dy - (hosts[e.t].m == orig ? 0.5f : 0f); if (s < bs) { bs = s; best = e.t; } } } }
    return best; }
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = ARG == "aplicar"; var log = new System.Text.StringBuilder();
    var cid = GameObject.Find("ReeloCityBairros").transform; var mv = cid.Find("MalhaViaria");
    var fr = mv.Find("Preenchimento_frestas").gameObject; var lot = mv.Find("Lotes_predios_removidos").gameObject; var ext = cid.Find("Bairro_Arena/Calcada_externa.001").gameObject;
    var calc = mv.Find("Calcadas").GetComponent<MeshRenderer>(); var matRua = calc.sharedMaterials.First(m => m && m.name == "Rua_Calcada");
    const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/";
    // ---------- a) Calcada_externa.001
    Mesh extNova = null; { var mf = ext.GetComponent<MeshFilter>(); var m0 = mf.sharedMesh; var M = ext.transform.localToWorldMatrix;
      extNova = Object.Instantiate(m0); extNova.name = "Calcada_externa_T1"; var V = m0.vertices; var uv = new Vector2[V.Length];
      for (int i = 0; i < V.Length; i++) { var p = M.MultiplyPoint3x4(V[i]); uv[i] = new Vector2(p.x * 0.5f, p.z * 0.5f); } extNova.uv = uv;
      log.Append($"externa: {V.Length} v, material {ext.GetComponent<MeshRenderer>().sharedMaterial.name} -> Rua_Calcada, UV 0,4 -> 0,5; "); }
    // ---------- células necessárias (em volta de frestas e lotes)
    var alvos = new[] { fr, lot }; var precisa = new HashSet<long>();
    foreach (var go in alvos) { var m = go.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var M = go.transform.localToWorldMatrix; float R = go == lot ? 25f : 2.5f; int n = Mathf.CeilToInt(R / G);
      var tr = m.triangles; var feitos = new HashSet<long>();
      for (int i = 0; i < tr.Length; i += 3) { var c = (M.MultiplyPoint3x4(V[tr[i]]) + M.MultiplyPoint3x4(V[tr[i + 1]]) + M.MultiplyPoint3x4(V[tr[i + 2]])) / 3f; int cx = Mathf.RoundToInt(c.x / G), cz = Mathf.RoundToInt(c.z / G);
        if (!feitos.Add(K(cx / 4, cz / 4))) continue; // blocos de 1 m
        for (int dx = -n - 4; dx <= n + 4; dx++) for (int dz = -n - 4; dz <= n + 4; dz++) precisa.Add(K(cx + dx, cz + dz)); } }
    log.Append($"células {precisa.Count}; ");
    // ---------- hosts: toda superfície de cima (y < 40) de renderers de chão, menos os alvos
    var rx = new Regex("calc|cal[cç]ada|grama|terra|campao|piso|lajot|ladrilh|pedra|concret|chao|passeio|mosaico|asfalt|asphalt|Rua_|intertravado|mureta|madeira|laje|degrau|muro|metal|esquadria|pavilhao|LN_", RegexOptions.IgnoreCase);
    var borda = new Regex("meio_fio|mureta|muro|esquadria|metal|degrau|grama|terra|campao", RegexOptions.IgnoreCase); int nh = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!r.enabled || !r.gameObject.activeInHierarchy || r.gameObject == fr || r.gameObject == lot) continue; if (r.bounds.min.y > 40) continue;
      var sm = r.sharedMaterials; if (!sm.Any(x => x && rx.IsMatch(x.name))) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable || mf.sharedMesh.name.StartsWith("Combined Mesh")) continue;
      bool eExt = r.gameObject == ext; var mesh = eExt ? extNova : mf.sharedMesh; var V = mesh.vertices; var U = mesh.uv; if (U.Length != V.Length) continue; var M = r.transform.localToWorldMatrix;
      for (int s = 0; s < mesh.subMeshCount && s < sm.Length; s++) { if (!sm[s] || borda.IsMatch(sm[s].name)) continue; var mat = eExt ? matRua : sm[s]; var tr = mesh.GetTriangles(s);
        for (int i = 0; i < tr.Length; i += 3) {
          var a = M.MultiplyPoint3x4(V[tr[i]]); var b = M.MultiplyPoint3x4(V[tr[i + 1]]); var c = M.MultiplyPoint3x4(V[tr[i + 2]]);
          var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-10f) continue; if (nn.normalized.y < 0.85f) continue;
          int x0 = Mathf.CeilToInt(Mathf.Min(a.x, b.x, c.x) / G), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / G), z0 = Mathf.CeilToInt(Mathf.Min(a.z, b.z, c.z) / G), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / G);
          var h = new HT { a = a, b = b, c = c, ua = U[tr[i]], ub = U[tr[i + 1]], uc = U[tr[i + 2]], m = mat }; int id = -1;
          float den = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z); if (Mathf.Abs(den) < 1e-9f) continue;
          for (int gx = x0; gx <= x1; gx++) for (int gz = z0; gz <= z1; gz++) { long k = K(gx, gz); if (!precisa.Contains(k)) continue;
            float px = gx * G, pz = gz * G; float u = ((px - a.x) * (c.z - a.z) - (c.x - a.x) * (pz - a.z)) / den, w = ((b.x - a.x) * (pz - a.z) - (px - a.x) * (b.z - a.z)) / den;
            if (u < -1e-4f || w < -1e-4f || u + w > 1.0001f) continue;
            if (id < 0) { id = hosts.Count; hosts.Add(h); }
            if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<(int, float)>(2); l.Add((id, a.y + u * (b.y - a.y) + w * (c.y - a.y))); } }
        nh++; } }
    log.Append($"hosts {hosts.Count} tri de {nh} submalhas; ");
    // ---------- b) e c) remapeia
    Mesh Remapear(GameObject go, float R, float tol, bool altura, string nomeNovo, out string rel) {
      var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; var V = m.vertices; var U = m.uv; var N = m.normals; var M = go.transform.localToWorldMatrix; var Mi = go.transform.worldToLocalMatrix;
      var sm = mr.sharedMaterials; var porMat = new Dictionary<Material, List<int>>(); var mats = new List<Material>();
      var nV = new List<Vector3>(); var nU = new List<Vector2>(); var nN = new List<Vector3>(); var vistos = new HashSet<string>();
      int troc = 0, sem = 0, dup = 0, ln = 0, outros = 0; var cont = new Dictionary<string, int>();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); var orig = s < sm.Length ? sm[s] : null;
        for (int i = 0; i < tr.Length; i += 3) {
          var w = new[] { M.MultiplyPoint3x4(V[tr[i]]), M.MultiplyPoint3x4(V[tr[i + 1]]), M.MultiplyPoint3x4(V[tr[i + 2]]) };
          var chave = string.Join(";", w.Select(p => $"{Mathf.RoundToInt(p.x * 200)},{Mathf.RoundToInt(p.y * 200)},{Mathf.RoundToInt(p.z * 200)}").OrderBy(q => q));
          var c0 = (w[0] + w[1] + w[2]) / 3f; if (!LN(c0) && !vistos.Add(chave)) { dup++; continue; }
          var nn = Vector3.Cross(w[1] - w[0], w[2] - w[0]); var c = (w[0] + w[1] + w[2]) / 3f; Material mat = orig; Vector2[] uv = { U.Length > 0 ? U[tr[i]] : Vector2.zero, U.Length > 0 ? U[tr[i + 1]] : Vector2.zero, U.Length > 0 ? U[tr[i + 2]] : Vector2.zero };
          Vector3[] nr = { N.Length > 0 ? N[tr[i]] : Vector3.up, N.Length > 0 ? N[tr[i + 1]] : Vector3.up, N.Length > 0 ? N[tr[i + 2]] : Vector3.up }; var pl = new[] { V[tr[i]], V[tr[i + 1]], V[tr[i + 2]] };
          if (LN(c)) ln++;
          else if (nn.sqrMagnitude > 1e-12f && nn.normalized.y >= 0.85f && orig && APOSENTADO.IsMatch(orig.name)) {
            int h = Achar(c, R, tol, orig);
            if (h >= 0) { var H = hosts[h]; mat = H.m; troc++; for (int k = 0; k < 3; k++) { uv[k] = UVde(H, w[k]); nr[k] = Mi.MultiplyVector(Vector3.up).normalized; if (altura) { var q = w[k]; q.y = Yde(H, q) - 0.004f; pl[k] = Mi.MultiplyPoint3x4(q); } }
              var kk = (orig ? orig.name : "null") + " -> " + mat.name; cont[kk] = cont.TryGetValue(kk, out var z) ? z + 1 : 1; }
            else sem++; }
          else outros++;
          if (!mat) mat = orig; if (!porMat.TryGetValue(mat, out var l)) { porMat[mat] = l = new List<int>(); mats.Add(mat); }
          for (int k = 0; k < 3; k++) { l.Add(nV.Count); nV.Add(pl[k]); nU.Add(uv[k]); nN.Add(nr[k]); } } }
      var nm = new Mesh { name = nomeNovo, indexFormat = nV.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
      nm.SetVertices(nV); nm.SetUVs(0, nU); nm.SetNormals(nN); nm.subMeshCount = mats.Count; for (int s = 0; s < mats.Count; s++) nm.SetTriangles(porMat[mats[s]], s, false);
      nm.RecalculateBounds(); nm.RecalculateTangents();
      var velhos = new HashSet<string> { "calcada", "Calcada_rua", "Calcada_mosaico", "asfalto", "Asfalto.001", "Asfalto.002", "tri_pedra_calcada_ffffff_1_1_n", "LN_calcada" };
      var sobra = mats.Where(x => x && velhos.Contains(x.name)).Select(x => x.name + " " + porMat[x].Count / 3);
      rel = $"mantidos(material vivo) {outros} | " + "SOBRAM(antigos) " + string.Join(",", sobra) + " | " + $"{go.name}: remapeados {troc}, sem vizinho {sem}, Laje Nova intactos {ln}, laterais {outros}, cópias empilhadas removidas {dup}, submalhas {m.subMeshCount}->{mats.Count} [" + string.Join(", ", cont.OrderByDescending(x => x.Value).Take(14).Select(x => x.Key + " " + x.Value)) + "]";
      nm.UploadMeshData(false); mrMats[go] = mats.ToArray(); return nm; }
    var frNova = Remapear(fr, 2.5f, 0.07f, false, "Preenchimento_frestas_T1", out var r1); log.Append(r1 + "; ");
    var lotNova = Remapear(lot, 25f, 0.05f, true, "Lotes_predios_removidos_T1", out var r2); log.Append(r2 + "; ");
    if (!aplicar) return "MEDIR: " + log;
    // ---------- grava
    void Gravar(GameObject go, Mesh nova, Material[] mats) {
      string p = PASTA + nova.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p)) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(nova, p);
      var mf = go.GetComponent<MeshFilter>(); var velha = mf.sharedMesh; mf.sharedMesh = nova; var mc = go.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == velha) mc.sharedMesh = nova;
      if (mats != null) go.GetComponent<MeshRenderer>().sharedMaterials = mats; EditorUtility.SetDirty(go); }
    Gravar(ext, extNova, new[] { matRua }); Gravar(fr, frNova, mrMats[fr]); Gravar(lot, lotNova, mrMats[lot]);
    AssetDatabase.SaveAssets(); var cena = cid.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena);
    return "APLICADO: " + log + " salva=" + EditorSceneManager.SaveScene(cena);
  }
  static Dictionary<GameObject, Material[]> mrMats = new Dictionary<GameObject, Material[]>();
}

// [20/10/2026] R2 — MEIO-FIO DE CONCRETO DA VILA INTEIRA (kit aprovado no Blender) + rebaixos da mecânica (G129) e da G131.
// SÓ RODAR DEPOIS DA APROVAÇÃO DO EDUARDO. ARG = simular | aplicar. (copiar para tools/ue/rs, trocar aplicar, rodar com rs.sh; Play parado)
// Linhas de guia: tools/agentes_20-10/R2/unity/curvas_unity.json (SUL e NORTE da avenida, com as esquinas; normal = para a calçada).
// Faz, numa chamada só, terminando com SaveScene:
//  1) APAGA a guia de PEDRA: Objeto_4_Pedras e Objeto_6_Pedras (inteiros) e, nos Casa_*_Pedras da Vila, só os PEDAÇOS (ilhas)
//     que estão na faixa da guia (−0,35 < n < 0,45, y < 0,4; fachada de pedra das casas fica); apaga Rampa_G131_T1 e Guia_pontas_G131_T1;
//  2) Calcadas: vértices da borda da calçada recuam até as costas da guia nova (n = 0,165: sem fresta); meio-fio velho das duas
//     guias sai; a célula da mecânica (x −12..0) sai (vira laje com rampa do kit);
//  3) Asfalto: borda recua 0,30 m (lugar da sarjeta); 4) Sinalização: linhas afastam para fora da sarjeta (n ≤ −0,32);
//  5) Preenchimento_frestas: sai o que está na faixa da guia e sob a laje da G131; 6) SM_Rampa_ReeloMecanica: só o óleo;
//  7) cria MalhaViaria/R2_Meiofio_Vila/R2_<curva>_<bloco> com LODGroup (LOD0 peças com bevel/juntas, LOD1 sem arredondamento/juntas,
//     LOD2 faixa simples), malhas por material, colisor só no LOD0, decal de pneu transparente sem sombra; rampas de pedestre NBR 9050 na faixa (x -84,37).
// Backup da cena em tools/agentes_20-10/R2/antes antes de mexer.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO; using Newtonsoft.Json.Linq;
public static class Script {
  const string ARG = "aplicar";
  const string R2 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R2/";
  const string PA = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/R2/";
  const float NB = 0.165f, SARJ = 0.30f;
  class Cv { public string nome; public Vector2[] p; public float[] s; public Vector2[] n; public Rect caixa; public float L => s[s.Length - 1]; }
  static List<Cv> curvas = new List<Cv>();
  // projeção: s, n (com sinal, + = calçada), distância, dentro (projeção no miolo)
  static bool Proj(Cv c, float x, float z, out float s, out float n, out float d) {
    s = n = 0; d = 1e9f; if (!c.caixa.Contains(new Vector2(x, z))) return false; var q = new Vector2(x, z);
    for (int i = 0; i + 1 < c.p.Length; i++) { var a = c.p[i]; var ab = c.p[i + 1] - a; float L2 = Mathf.Max(1e-9f, ab.sqrMagnitude); float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / L2); var pr = a + ab * t; float dd = (q - pr).magnitude;
      if (dd < d) { d = dd; s = c.s[i] + t * Mathf.Sqrt(L2); n = Vector2.Dot(q - pr, c.n[i]); } }
    return s > 0.01f && s < c.L - 0.01f; }
  static Vector2 Ponto(Cv c, float s, float n) { int i = 0; while (i + 2 < c.s.Length && c.s[i + 1] < s) i++; float t = Mathf.Clamp01((s - c.s[i]) / Mathf.Max(1e-6f, c.s[i + 1] - c.s[i]));
    var nn = Vector2.Lerp(c.n[i], c.n[i + 1], t).normalized; return Vector2.Lerp(c.p[i], c.p[i + 1], t) + nn * n; }
  static bool NaFaixa(Vector3 w, float n0 = -0.35f, float n1 = 0.45f) { foreach (var c in curvas) if (Proj(c, w.x, w.z, out var s, out var n, out var d) && n > n0 && n < n1 && d < 0.6f) return true; return false; }
  static float ZFundoG131(float x) => (x >= -41.2f && x <= -38.2f) ? 55.10f : 55.50f;

  class ME { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector4> t = new List<Vector4>(); public List<Vector2> u0 = new List<Vector2>(), u1 = new List<Vector2>(); public List<Color> c = new List<Color>();
    public bool hn, ht, h1, hc; public List<List<int>> sub = new List<List<int>>(); public Matrix4x4 M, Mi;
    public ME(Mesh m, Transform tr) { m.GetVertices(v); hn = m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal); ht = m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent);
      h1 = m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1); hc = m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color);
      if (hn) m.GetNormals(n); if (ht) m.GetTangents(t); m.GetUVs(0, u0); if (u0.Count != v.Count) u0 = Enumerable.Repeat(Vector2.zero, v.Count).ToList(); if (h1) m.GetUVs(1, u1); if (hc) m.GetColors(c);
      for (int s = 0; s < m.subMeshCount; s++) sub.Add(m.GetTriangles(s).ToList()); M = tr.localToWorldMatrix; Mi = tr.worldToLocalMatrix; }
    public Vector3 W(int i) => M.MultiplyPoint3x4(v[i]);
    public int Lerp(int a, int b, float k) { v.Add(Vector3.Lerp(v[a], v[b], k)); if (hn) n.Add(Vector3.Lerp(n[a], n[b], k).normalized); if (ht) t.Add(Vector4.Lerp(t[a], t[b], k)); u0.Add(Vector2.Lerp(u0[a], u0[b], k));
      if (h1) u1.Add(Vector2.Lerp(u1[a], u1[b], k)); if (hc) c.Add(Color.Lerp(c[a], c[b], k)); return v.Count - 1; }
    public Mesh Gerar(Mesh orig, string nome) { var m = new Mesh { name = nome, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : orig.indexFormat };
      m.SetVertices(v); if (hn) m.SetNormals(n); if (ht) m.SetTangents(t); m.SetUVs(0, u0); if (h1) m.SetUVs(1, u1); if (hc) m.SetColors(c);
      m.subMeshCount = sub.Count; for (int s = 0; s < sub.Count; s++) m.SetTriangles(sub[s], s, false); m.RecalculateBounds(); return m; } }

  static List<int> ClipPoly(ME e, List<int> poly, System.Func<Vector3, float> f) { var o = new List<int>();
    for (int i = 0; i < poly.Count; i++) { int p = poly[i], q = poly[(i + 1) % poly.Count]; float fp = f(e.W(p)), fq = f(e.W(q)); if (fp >= 0) o.Add(p); if ((fp >= 0) != (fq >= 0)) o.Add(e.Lerp(p, q, fp / (fp - fq))); } return o; }
  static void Fan(List<int> poly, List<int> L) { for (int k = 1; k + 1 < poly.Count; k++) { L.Add(poly[0]); L.Add(poly[k]); L.Add(poly[k + 1]); } }
  // rampa de pedestre NBR 9050 na faixa da Vila (centro x -84,37): zona = 0,60 + 1,25 m para cada lado, até n = 0,165 + 1,80
  const float X_FAIXA = -84.37f, HL = 1.85f, NMAXP = 0.165f + 1.80f;
  static List<(Vector2 P, Vector2 T, Vector2 N)> zped = new List<(Vector2, Vector2, Vector2)>();
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (ARG != "simular" && ARG != "aplicar") return "ARG deve ser simular|aplicar";
    Physics.SyncTransforms(); var log = new System.Text.StringBuilder($"[{ARG}] ");
    var js = JObject.Parse(File.ReadAllText(R2 + "unity/curvas_unity.json"));
    foreach (var kv in js) { var o = (JObject)kv.Value; var c = new Cv { nome = kv.Key, p = o["p"].Select(a => new Vector2((float)a[0], (float)a[1])).ToArray(), s = o["s"].Select(a => (float)a).ToArray(), n = o["n"].Select(a => new Vector2((float)a[0], (float)a[1])).ToArray() };
      float x0 = c.p.Min(q => q.x) - 1, x1 = c.p.Max(q => q.x) + 1, z0 = c.p.Min(q => q.y) - 1, z1 = c.p.Max(q => q.y) + 1; c.caixa = Rect.MinMaxRect(x0, z0, x1, z1); curvas.Add(c); }
    foreach (var (ci, zc0) in new[] { (0, 58.9f), (1, 72.9f) }) { var c = curvas.First(q => q.nome == (ci == 0 ? "SUL" : "NORTE")); Proj(c, X_FAIXA, zc0, out var sp, out var n0, out var d0);
      var P0 = Ponto(c, sp, 0); var N0 = (Ponto(c, sp, 1f) - P0).normalized; zped.Add((P0, new Vector2(N0.y, -N0.x), N0)); }
    log.Append($"curvas: {string.Join(", ", curvas.Select(c => $"{c.nome} {c.L:F1} m"))}; ");
    var mv = GameObject.Find("ReeloCityBairros/MalhaViaria"); var vila = GameObject.Find("ReeloCityBairros/Bairro_Vila"); if (!mv || !vila) return "ERRO: sem MalhaViaria/Bairro_Vila";
    GameObject Ob(string p) => GameObject.Find(p);
    var asf = Ob("ReeloCityBairros/MalhaViaria/Asfalto"); var cal = Ob("ReeloCityBairros/MalhaViaria/Calcadas"); var fre = Ob("ReeloCityBairros/MalhaViaria/Preenchimento_frestas");
    var sins = new[] { Ob("ReeloCityBairros/MalhaViaria/Sinalizacao_branca"), Ob("ReeloCityBairros/MalhaViaria/Sinalizacao_amarela") }.Where(g => g).ToArray();
    var ramMec = Ob("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica");
    var apagar = new List<GameObject>();
    foreach (var t in vila.GetComponentsInChildren<Transform>(true)) if (t.name == "Objeto_4_Pedras" || t.name == "Objeto_6_Pedras") apagar.Add(t.gameObject);
    foreach (var p in new[] { "ReeloCityBairros/MalhaViaria/Rampa_G131_T1", "ReeloCityBairros/MalhaViaria/Guia_pontas_G131_T1" }) { var g = Ob(p); if (g) apagar.Add(g); }
    log.Append($"apagar inteiros: {string.Join(",", apagar.Select(g => g.name))}; ");
    var novos = new List<(GameObject go, Mesh m, Mesh orig)>();
    void MoverVert(GameObject go, string nm, System.Func<Vector3, Cv, float, float, bool> alvo, System.Func<float, float> novoN) {
      var mf = go.GetComponent<MeshFilter>(); var e = new ME(mf.sharedMesh, go.transform); int k = 0;
      for (int i = 0; i < e.v.Count; i++) { var w = e.W(i); foreach (var c in curvas) { if (!Proj(c, w.x, w.z, out var s, out var n, out var d)) continue; if (!alvo(w, c, n, d)) continue;
          var p = Ponto(c, s, novoN(n)); e.v[i] = e.Mi.MultiplyPoint3x4(new Vector3(p.x, w.y, p.y)); k++; break; } }
      log.Append($"{go.name}: {k} vértices movidos; "); novos.Add((go, e.Gerar(mf.sharedMesh, nm), mf.sharedMesh)); }
    // ---- Calcadas: tira meio-fio velho e célula da mecânica; depois recua a borda
    { var mf = cal.GetComponent<MeshFilter>(); var mr = cal.GetComponent<MeshRenderer>(); var e = new ME(mf.sharedMesh, cal.transform); int tm = 0, tc = 0, tp = 0;
      for (int s = 0; s < e.sub.Count; s++) { var nome = mr.sharedMaterials[s] ? mr.sharedMaterials[s].name : ""; var T = e.sub[s]; var L = new List<int>(T.Count);
        for (int i = 0; i < T.Count; i += 3) { var ce = (e.W(T[i]) + e.W(T[i + 1]) + e.W(T[i + 2])) / 3;
          if (nome.StartsWith("Meio_fio") && curvas.Any(c => Proj(c, ce.x, ce.z, out var s1, out var n1, out var d1) && d1 < 0.25f)) { tm++; continue; }
          if (nome == "Rua_Calcada" && ce.x > -12 && ce.x < 0 && ce.z > 55.95f && ce.z < 59f && Mathf.Abs(ce.y - 0.16f) < 0.02f) { tc++; continue; }
          if (nome == "Rua_Calcada") { bool cortou = false; var tri = new List<int> { T[i], T[i + 1], T[i + 2] };
            foreach (var z in zped) { float S(Vector3 w) => Vector2.Dot(new Vector2(w.x, w.z) - z.P, z.T); float Nn(Vector3 w) => Vector2.Dot(new Vector2(w.x, w.z) - z.P, z.N);
              var ws = tri.Select(e.W).ToList(); if (ws.Min(S) > HL || ws.Max(S) < -HL || ws.Min(Nn) > NMAXP || ws.Max(Nn) < -0.5f) continue;
              Fan(ClipPoly(e, tri, w => -HL - S(w)), L); Fan(ClipPoly(e, tri, w => S(w) - HL), L);
              Fan(ClipPoly(e, ClipPoly(e, ClipPoly(e, tri, w => S(w) + HL), w => HL - S(w)), w => Nn(w) - NMAXP), L); cortou = true; tp++; break; }
            if (cortou) continue; }
          L.Add(T[i]); L.Add(T[i + 1]); L.Add(T[i + 2]); }
        e.sub[s] = L; }
      int k = 0;
      for (int i = 0; i < e.v.Count; i++) { var w = e.W(i); if (Mathf.Abs(w.y - 0.155f) > 0.02f) continue; foreach (var c in curvas) { if (!Proj(c, w.x, w.z, out var s, out var n, out var d) || n <= -0.02f || n >= NB) continue;
          var p = Ponto(c, s, NB); e.v[i] = e.Mi.MultiplyPoint3x4(new Vector3(p.x, w.y, p.y)); k++; break; } }
      log.Append($"Calcadas: meio-fio velho {tm} tri, célula mecânica {tc} tri, {tp} tri recortados p/ rampas de pedestre, {k} vértices recuados até a guia; "); novos.Add((cal, e.Gerar(mf.sharedMesh, "Calcadas_R2"), mf.sharedMesh)); }
    MoverVert(asf, "Asfalto_R2", (w, c, n, d) => n < 0.02f && n > -SARJ && w.y < 0.06f, n => -SARJ);
    foreach (var g in sins) MoverVert(g, g.GetComponent<MeshFilter>().sharedMesh.name + "_R2", (w, c, n, d) => n < 0f && n > -0.40f, n => -Mathf.Max(-n + 0.08f, 0.32f));
    // ---- pedras de guia dentro dos Casa_*_Pedras (ilhas na faixa) + frestas
    foreach (var mf in vila.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Casa_") && m.name.EndsWith("_Pedras") && m.sharedMesh && m.gameObject.activeInHierarchy)) {
      if (!mf.sharedMesh.isReadable) { log.Append($"{mf.name} ilegível; "); continue; }
      var e = new ME(mf.sharedMesh, mf.transform); var key = new Dictionary<Vector3Int, int>(); var id = new int[e.v.Count];
      for (int i = 0; i < e.v.Count; i++) { var k = Vector3Int.RoundToInt(e.W(i) * 1000); if (!key.TryGetValue(k, out var j)) { j = key.Count; key[k] = j; } id[i] = j; }
      var par = Enumerable.Range(0, key.Count).ToArray(); int R(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; }
      foreach (var T in e.sub) for (int i = 0; i < T.Count; i += 3) { par[R(id[T[i]])] = R(id[T[i + 1]]); par[R(id[T[i + 1]])] = R(id[T[i + 2]]); }
      var marc = new HashSet<int>();
      foreach (var T in e.sub) for (int i = 0; i < T.Count; i += 3) { var ce = (e.W(T[i]) + e.W(T[i + 1]) + e.W(T[i + 2])) / 3; if (ce.y < 0.4f && NaFaixa(ce)) marc.Add(R(id[T[i]])); }
      if (marc.Count == 0) continue; int tp = 0;
      for (int s = 0; s < e.sub.Count; s++) { var T = e.sub[s]; var L = new List<int>(); for (int i = 0; i < T.Count; i += 3) { if (marc.Contains(R(id[T[i]]))) { tp++; continue; } L.Add(T[i]); L.Add(T[i + 1]); L.Add(T[i + 2]); } e.sub[s] = L; }
      log.Append($"{mf.name}: {marc.Count} pedaços de pedra na guia ({tp} tri) tirados; "); novos.Add((mf.gameObject, e.Gerar(mf.sharedMesh, mf.sharedMesh.name + "_R2"), mf.sharedMesh)); }
    if (fre) { var mf = fre.GetComponent<MeshFilter>(); var e = new ME(mf.sharedMesh, fre.transform); int n1 = 0, n2 = 0;
      for (int s = 0; s < e.sub.Count; s++) { var T = e.sub[s]; var L = new List<int>(T.Count);
        for (int i = 0; i < T.Count; i += 3) { var ce = (e.W(T[i]) + e.W(T[i + 1]) + e.W(T[i + 2])) / 3;
          if (ce.y < 0.4f && ce.y > -0.12f && ce.x > -100 && ce.x < 95 && ce.z > 45 && ce.z < 80 && NaFaixa(ce)) { n1++; continue; }
          if (ce.x > -44 && ce.x < -36 && ce.z > ZFundoG131(ce.x) + 0.02f && ce.z < 58.3f && ce.y > -0.12f && ce.y < 0.30f) { n2++; continue; }
          L.Add(T[i]); L.Add(T[i + 1]); L.Add(T[i + 2]); }
        e.sub[s] = L; }
      log.Append($"Preenchimento_frestas: {n1} tri na faixa da guia, {n2} sob a laje da G131; "); novos.Add((fre, e.Gerar(mf.sharedMesh, mf.sharedMesh.name + "_R2"), mf.sharedMesh)); }
    var enc = Ob("ReeloCityBairros/MalhaViaria/Calcada_encosto_T1");
    // ---- kit por bloco (~24 m) / LOD / material
    var kit = new List<(string bloco, int lod, string mat, Mesh m)>();
    { var k = JObject.Parse(File.ReadAllText(R2 + "unity/kit_vila_blocos.json"));
      foreach (var bkv in (JObject)k["blocos"]) foreach (var lkv in (JObject)bkv.Value) foreach (var mkv in (JObject)lkv.Value) { var g = (JObject)mkv.Value;
        var v = g["v"].Select(x => (float)x).ToArray(); var n = g["n"].Select(x => (float)x).ToArray(); var u = g["uv"].Select(x => (float)x).ToArray(); var T = g["t"].Select(x => (int)x).ToList();
        var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>();
        for (int i = 0; i < v.Length; i += 3) { V.Add(new Vector3(v[i], v[i + 1], v[i + 2])); N.Add(new Vector3(n[i], n[i + 1], n[i + 2])); } for (int i = 0; i < u.Length; i += 2) U.Add(new Vector2(u[i], u[i + 1]));
        var m = new Mesh { name = $"R2_{bkv.Key}_L{lkv.Key}_{mkv.Key}", indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateTangents(); m.RecalculateBounds(); kit.Add((bkv.Key, int.Parse(lkv.Key), mkv.Key, m)); } }
    var tl = new int[3]; foreach (var q in kit) tl[q.lod] += q.m.triangles.Length / 3; var maxB = kit.Where(q => q.lod == 0).GroupBy(q => q.bloco).Max(gp => gp.Sum(q => q.m.triangles.Length / 3));
    log.Append($"kit: {kit.Select(q => q.bloco).Distinct().Count()} blocos, LOD0 {tl[0]} tri (máx {maxB} por bloco), LOD1 {tl[1]}, LOD2 {tl[2]}; ");
    // conferência: renderizadores (inclusive ilegíveis, ex.: SM_Calcada das lojas) cuja caixa cruza a faixa da guia
    { var nomes = new List<string>(); foreach (var r in vila.GetComponentsInChildren<Renderer>()) { var b = r.bounds; if (b.min.y > 0.4f || b.size.x > 40 || b.size.z > 40) continue;
        if (r.name.StartsWith("Poste") || r.name.Contains("Pedras") || r.name == "SM_Rampa_ReeloMecanica") continue;
        bool cruza = false; for (float x = b.min.x; x <= b.max.x && !cruza; x += 0.25f) for (float z = b.min.z; z <= b.max.z && !cruza; z += 0.1f) if (NaFaixa(new Vector3(x, 0, z), -0.30f, NB)) cruza = true;
        if (cruza) nomes.Add(r.name + (r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh && !r.GetComponent<MeshFilter>().sharedMesh.isReadable ? "(ilegível)" : "")); }
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (r.transform.IsChildOf(vila.transform) || r.transform.IsChildOf(mv.transform)) continue; var b = r.bounds; if (b.min.y > 0.4f || b.size.x > 40 || b.size.z > 40 || b.max.x < -100 || b.min.x > 95 || b.max.z < 45 || b.min.z > 80) continue;
        bool cruza = false; for (float x = b.min.x; x <= b.max.x && !cruza; x += 0.25f) for (float z = b.min.z; z <= b.max.z && !cruza; z += 0.1f) if (NaFaixa(new Vector3(x, 0, z), -0.30f, NB)) cruza = true; if (cruza) nomes.Add(r.name); }
      log.Append($"conferência: {nomes.Count} objetos com caixa na faixa da guia/sarjeta ({string.Join(",", nomes.Take(25))}); "); }
    if (ARG != "aplicar") return "SIMULADO (nada alterado): " + log;
    // ===================== APLICAR
    Directory.CreateDirectory(R2 + "antes"); var cena = cal.scene; File.Copy(cena.path, R2 + "antes/" + Path.GetFileName(cena.path), true);
    if (!AssetDatabase.IsValidFolder(PA.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria", "R2");
    foreach (var f in new[] { "T_R2_Guia_Cor.png", "T_R2_Sarjeta_Cor.png", "T_R2_Concreto_Normal.jpg", "T_R2_Concreto_MetalSuav.png", "T_R2_Pneu.png" }) File.Copy(R2 + "unity/texturas/" + f, PA + f, true);
    AssetDatabase.Refresh();
    { var ti = (TextureImporter)AssetImporter.GetAtPath(PA + "T_R2_Concreto_Normal.jpg"); ti.textureType = TextureImporterType.NormalMap; ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.Compressed; ti.SaveAndReimport();
      foreach (var f in new[] { "T_R2_Guia_Cor.png", "T_R2_Sarjeta_Cor.png" }) { var t2 = (TextureImporter)AssetImporter.GetAtPath(PA + f); t2.maxTextureSize = 2048; t2.textureCompression = TextureImporterCompression.Compressed; t2.SaveAndReimport(); }
      var t3 = (TextureImporter)AssetImporter.GetAtPath(PA + "T_R2_Concreto_MetalSuav.png"); t3.sRGBTexture = false; t3.maxTextureSize = 2048; t3.textureCompression = TextureImporterCompression.Compressed; t3.SaveAndReimport(); }
    Material Mat(string nome, string cor) { string p = PA + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
      m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PA + cor)); m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PA + "T_R2_Concreto_Normal.jpg")); m.EnableKeyword("_NORMALMAP");
      m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PA + "T_R2_Concreto_MetalSuav.png")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetFloat("_BumpScale", 1.2f); EditorUtility.SetDirty(m); return m; }
    var mats = new Dictionary<string, Material> { ["R2_Guia"] = Mat("R2_Guia", "T_R2_Guia_Cor.png"), ["R2_Sarjeta"] = Mat("R2_Sarjeta", "T_R2_Sarjeta_Cor.png") };
    { string p = PA + "R2_Pneu.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
      var ti = (TextureImporter)AssetImporter.GetAtPath(PA + "T_R2_Pneu.png"); ti.alphaIsTransparency = true; ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.Compressed; ti.SaveAndReimport();
      m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PA + "T_R2_Pneu.png")); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0); m.SetFloat("_Smoothness", 0.2f);
      m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
      m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent; m.SetShaderPassEnabled("ShadowCaster", false); EditorUtility.SetDirty(m); mats["R2_Pneu"] = m; }
    foreach (var mm in cal.GetComponent<MeshRenderer>().sharedMaterials.Concat(asf.GetComponent<MeshRenderer>().sharedMaterials)) if (mm && !mats.ContainsKey(mm.name)) mats[mm.name] = mm;
    Mesh Grava(Mesh m) { string p = PA + m.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p)) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m; }
    foreach (var (go, m, orig) in novos) { Grava(m); go.GetComponent<MeshFilter>().sharedMesh = m; var mc = go.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == orig) mc.sharedMesh = m; EditorUtility.SetDirty(go); }
    if (ramMec) { var mf = ramMec.GetComponent<MeshFilter>(); var o = mf.sharedMesh; var e = new ME(o, ramMec.transform); e.sub = new List<List<int>> { e.sub[0] };
      var oleo = e.Gerar(o, "SM_Rampa_ReeloMecanica_soOleo"); Grava(oleo); mf.sharedMesh = oleo; var mr = ramMec.GetComponent<MeshRenderer>(); mr.sharedMaterials = new[] { mr.sharedMaterials[0] };
      var mc = ramMec.GetComponent<MeshCollider>(); if (mc) Object.DestroyImmediate(mc); EditorUtility.SetDirty(ramMec); log.Append("SM_Rampa_ReeloMecanica: só óleo; "); }
    foreach (var g in apagar) Object.DestroyImmediate(g);
    var velho = mv.transform.Find("R2_Meiofio_Vila"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var pai = new GameObject("R2_Meiofio_Vila"); pai.transform.SetParent(mv.transform, false); var flags = GameObjectUtility.GetStaticEditorFlags(cal);
    foreach (var gb in kit.GroupBy(q => q.bloco)) { var bgo = new GameObject("R2_" + gb.Key); bgo.transform.SetParent(pai.transform, false); bgo.layer = cal.layer; GameObjectUtility.SetStaticEditorFlags(bgo, flags);
      var porLod = new List<Renderer>[3] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
      foreach (var (bloco, lod, mat, m) in gb) { Grava(m); var go = new GameObject(m.name); go.transform.SetParent(bgo.transform, false); go.layer = cal.layer; GameObjectUtility.SetStaticEditorFlags(go, flags);
        go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats.TryGetValue(mat, out var mt) ? mt : mats["R2_Guia"];
        if (mat == "R2_Pneu") mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; else if (lod == 0) go.AddComponent<MeshCollider>().sharedMesh = m;
        porLod[lod].Add(mr); }
      var lg = bgo.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(0.30f, porLod[0].ToArray()), new LOD(0.10f, porLod[1].ToArray()), new LOD(0.012f, porLod[2].ToArray()) }); lg.RecalculateBounds(); }
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena);
    return "APLICADO: " + log + " salva=" + EditorSceneManager.SaveScene(cena);
  } }

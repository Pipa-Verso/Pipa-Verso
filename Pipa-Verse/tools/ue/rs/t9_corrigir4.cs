// T9 20/10/2026 (4ª passada, liberada pelo coordenador). Atômico, só fora do Play: aplica, salva a cena, mede.
//  A) Meio-fio da CIDADE TODA: faces verticais das submalhas Meio_fio* com a frente virada para dentro da calçada (material de duas faces →
//     aparecem escuras da rua) são viradas para a rua (vértices duplicados, normal invertida, tangente com w invertido; material/UV iguais).
//     Fora: nomes com _T14, LN_RuaCurva_*, e malhas criadas hoje por outros agentes (asset com data de criação 20/10), exceto a Calcadas.
//  B) Rampas da mecânica: as abas (laterais inclinadas) refeitas como superfície lisa (smoothstep, grade de 1,5 cm, normais contínuas, sem
//     vinco) e as duas abas do pilar UNIDAS num só rebaixo (x -6,50..-5,50) que passa por cima da faixa branca.
//  C) Pedras da guia: tirada a guia em todo o trecho rebaixado (x -10,45..-1,60); as 2 pedras das pontas cortadas com a ponta CHANFRADA
//     (guia descendo, sem face escura em pé); juntas de 3 cm entre pedras fechadas (as faces das juntas apareciam como riscos pretos).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ANTES = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T9/antes4/";
  const float YM1 = 58.95f, BASE = -0.05f, ASF = 0.03f, CH = 0.16f;
  static int[] par; static int Raiz(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; } static void Une(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) par[a] = b; }
  static List<Vector2> linha;
  static float ZC(float x) { if (x <= linha[0].x) return linha[0].y; for (int i = 1; i < linha.Count; i++) if (x <= linha[i].x) return Mathf.Lerp(linha[i-1].y, linha[i].y, (x - linha[i-1].x) / (linha[i].x - linha[i-1].x)); return linha[linha.Count-1].y; }
  static float S(float s) { s = Mathf.Clamp01(s); return s * s * (3f - 2f * s); }
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  static void Backup(string assetPath) { if (string.IsNullOrEmpty(assetPath)) return; var dst = ANTES + assetPath.Replace('/', '_'); if (!File.Exists(dst)) File.Copy(Path.GetFullPath(assetPath), dst); }

  // ------------------------------------------------ A) meio-fio
  static int Virar(Mesh cm, Matrix4x4 CM, int sMF, out int ja) {
    var v = new List<Vector3>(); cm.GetVertices(v); var n = new List<Vector3>(); cm.GetNormals(n); var tg = new List<Vector4>(); cm.GetTangents(tg);
    var uvs = new List<List<Vector2>>(); for (int c = 0; c < 8; c++) { var u = new List<Vector2>(); cm.GetUVs(c, u); uvs.Add(u); } var cor = new List<Color>(); cm.GetColors(cor);
    var t = cm.GetTriangles(sMF); int vir = 0; ja = 0;
    for (int i = 0; i < t.Length; i += 3) {
      Vector3 a = CM.MultiplyPoint3x4(v[t[i]]), b = CM.MultiplyPoint3x4(v[t[i+1]]), c = CM.MultiplyPoint3x4(v[t[i+2]]);
      var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-10f) continue; nn.Normalize(); if (Mathf.Abs(nn.y) > 0.3f) continue;
      var ce = (a + b + c) / 3f; float yt = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
      var p = ce + nn * 0.15f; p.y = yt + 1f; var q = ce - nn * 0.15f; q.y = yt + 1f;
      if (!Physics.Raycast(p, Vector3.down, out var h1, 3f) || !Physics.Raycast(q, Vector3.down, out var h2, 3f)) continue;
      if (!(h1.point.y > h2.point.y + 0.05f)) { ja++; continue; }
      int[] nv = new int[3];
      for (int k = 0; k < 3; k++) { int o = t[i + k]; nv[k] = v.Count; v.Add(v[o]); n.Add(n.Count > o ? -n[o] : -nn); if (tg.Count > 0) tg.Add(new Vector4(tg[o].x, tg[o].y, tg[o].z, -tg[o].w)); for (int u = 0; u < 8; u++) if (uvs[u].Count > 0) uvs[u].Add(uvs[u][o]); if (cor.Count > 0) cor.Add(cor[o]); }
      t[i] = nv[0]; t[i+1] = nv[2]; t[i+2] = nv[1]; vir++;
    }
    if (vir > 0) {
      if (v.Count > 65000) cm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
      cm.SetVertices(v); if (n.Count == v.Count) cm.SetNormals(n); if (tg.Count == v.Count) cm.SetTangents(tg); for (int u = 0; u < 8; u++) if (uvs[u].Count == v.Count) cm.SetUVs(u, uvs[u]); if (cor.Count == v.Count) cm.SetColors(cor);
      cm.SetTriangles(t, sMF, false); EditorUtility.SetDirty(cm);
    }
    return vir;
  }

  // ------------------------------------------------ B) peça lisa (aba / rebaixo do pilar)
  class Constr { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>(); }
  static void Tri(Constr k, int a, int b, int c, Vector3 fora) { var cr = Vector3.Cross(k.v[b] - k.v[a], k.v[c] - k.v[a]); if (Vector3.Dot(cr, fora) >= 0) { k.t.Add(a); k.t.Add(b); k.t.Add(c); } else { k.t.Add(a); k.t.Add(c); k.t.Add(b); } }
  static int V(Constr k, Vector3 p, Vector3 n, Vector2 uv) { k.v.Add(p); k.n.Add(n); k.uv.Add(uv); return k.v.Count - 1; }
  static void Peca(Constr k, float xa, float xb, System.Func<float, float> hc) {
    System.Func<float, float, Vector3> Pt = (x, tt) => { float z0 = ZC(x); return new Vector3(x, ASF + (hc(x) - ASF) * (1f - tt), z0 + tt * (YM1 - z0)); };
    int nx = Mathf.CeilToInt((xb - xa) / 0.015f), nz = 16; var id = new int[nx + 1, nz + 1];
    for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) {
      float x = Mathf.Lerp(xa, xb, i / (float)nx), tt = j / (float)nz; const float e = 0.002f;
      var tx = Pt(x + e, tt) - Pt(x - e, tt); var tz = Pt(x, Mathf.Min(1, tt + e)) - Pt(x, Mathf.Max(0, tt - e));
      var nn = Vector3.Cross(tz, tx).normalized; if (nn.y < 0) nn = -nn; var p = Pt(x, tt); id[i, j] = V(k, p, nn, new Vector2(p.x, p.z));
    }
    for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { int a = id[i,j], b = id[i+1,j], c = id[i+1,j+1], d = id[i,j+1]; Tri(k, a, b, c, Vector3.up); Tri(k, a, c, d, Vector3.up); }
    // frente (t=1, +z), fundo (t=0, -z): faixas de x
    foreach (var lado in new[]{ 1f, 0f }) { var fora = lado > 0.5f ? Vector3.forward : Vector3.back; int ant0 = -1, ant1 = -1;
      for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(xa, xb, i / (float)nx); var top = Pt(x, lado); var bot = new Vector3(top.x, BASE, top.z);
        int a = V(k, top, fora, new Vector2(top.x, top.y)), b = V(k, bot, fora, new Vector2(bot.x, bot.y)); if (ant0 >= 0) { Tri(k, ant0, a, b, fora); Tri(k, ant0, b, ant1, fora); } ant0 = a; ant1 = b; } }
    // pontas (x=xa, -x) e (x=xb, +x)
    foreach (var (x, fora) in new[]{ (xa, Vector3.left), (xb, Vector3.right) }) { int ant0 = -1, ant1 = -1;
      for (int j = 0; j <= nz; j++) { var top = Pt(x, j / (float)nz); var bot = new Vector3(top.x, BASE, top.z);
        int a = V(k, top, fora, new Vector2(top.z, top.y)), b = V(k, bot, fora, new Vector2(bot.z, bot.y)); if (ant0 >= 0) { Tri(k, ant0, a, b, fora); Tri(k, ant0, b, ant1, fora); } ant0 = a; ant1 = b; } }
    // fundo (-y)
    { int ant0 = -1, ant1 = -1; for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(xa, xb, i / (float)nx); var p0 = new Vector3(x, BASE, ZC(x)); var p1 = new Vector3(x, BASE, YM1);
        int a = V(k, p0, Vector3.down, new Vector2(p0.x, p0.z)), b = V(k, p1, Vector3.down, new Vector2(p1.x, p1.z)); if (ant0 >= 0) { Tri(k, ant0, a, b, Vector3.down); Tri(k, ant0, b, ant1, Vector3.down); } ant0 = a; ant1 = b; } }
  }

  public static string Run(){
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: Play/compilando";
    var sb = new StringBuilder(); var cena = EditorSceneManager.GetActiveScene(); if (cena.name != "ReeloCity") return "ABORTADO cena " + cena.name;
    Directory.CreateDirectory(ANTES); if (!File.Exists(ANTES + "ReeloCity.unity")) File.Copy(Path.GetFullPath(cena.path), ANTES + "ReeloCity.unity");
    var hoje = System.DateTime.Now.Date;
    var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas");
    // linha do meio-fio na frente da mecânica (antes de mexer em qualquer coisa)
    { var cm = cal.GetComponent<MeshFilter>().sharedMesh; var CM = cal.transform.localToWorldMatrix; int s = System.Array.FindIndex(cal.GetComponent<MeshRenderer>().sharedMaterials, m => m && m.name.StartsWith("Meio_fio"));
      var v = cm.vertices; var pts = new Dictionary<int, Vector2>(); foreach (var i in cm.GetTriangles(s)) { var p = CM.MultiplyPoint3x4(v[i]); if (p.x < -16 || p.x > 4 || p.z < 57.9f || p.z > 58.5f || Mathf.Abs(p.y - CH) > 0.01f) continue; pts[Mathf.RoundToInt(p.x * 100)] = new Vector2(p.x, p.z); }
      linha = pts.Values.OrderBy(p => p.x).ToList(); }

    // ================= A) meio-fio da cidade
    var feitos = new HashSet<Mesh>(); int totVir = 0; var rel = new List<string>(); var pulados = new List<string>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var mr = mf.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; if (!mr || !m || feitos.Contains(m)) continue;
      int sMF = System.Array.FindIndex(mr.sharedMaterials, q => q && q.name.StartsWith("Meio_fio")); if (sMF < 0 || sMF >= m.subMeshCount || m.vertexCount == 0) continue;
      string cam = P(mf.transform), ap = AssetDatabase.GetAssetPath(m);
      bool ehCalcadas = cam == "ReeloCityBairros/MalhaViaria/Calcadas";
      if (mf.name.Contains("_T14") || m.name.Contains("_T14") || mf.name.StartsWith("LN_RuaCurva_") || m.name.StartsWith("LN_RuaCurva_")) { pulados.Add(cam + " (nome)"); continue; }
      if (!ehCalcadas && !string.IsNullOrEmpty(ap) && File.Exists(Path.GetFullPath(ap)) && new FileInfo(Path.GetFullPath(ap)).CreationTime.Date == hoje) { pulados.Add(cam + " (criada hoje: " + ap + ")"); continue; }
      if (!m.isReadable || string.IsNullOrEmpty(ap) || !ap.StartsWith("Assets/")) { pulados.Add(cam + " (não editável)"); continue; }
      feitos.Add(m); Backup(ap);
      int vir = Virar(m, mf.transform.localToWorldMatrix, sMF, out int ja);
      if (vir > 0) { var mc = mf.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == m) { mc.sharedMesh = null; mc.sharedMesh = m; } rel.Add($"{mf.name}: {vir}"); totVir += vir; }
    }
    sb.AppendLine($"A) meio-fio: {totVir} faces viradas para a rua em {rel.Count} malhas — " + string.Join("; ", rel));
    sb.AppendLine("   não tocados: " + string.Join("; ", pulados));

    // ================= B) rampas
    var rt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica");
    var rmf = rt.GetComponent<MeshFilter>(); var rmc = rt.GetComponent<MeshCollider>(); var rmr = rt.GetComponent<MeshRenderer>();
    int sc = System.Array.FindIndex(rmr.sharedMaterials, q => q.name.Contains("Concreto"));
    var R0 = rmf.sharedMesh; var RM = rt.transform.localToWorldMatrix; var RI = rt.transform.worldToLocalMatrix;
    if (R0.name.EndsWith("_v4")) sb.AppendLine("B) rampa já refeita");
    else {
      Backup(AssetDatabase.GetAssetPath(R0));
      // altura da faixa branca no vão do pilar (para o rebaixo passar por cima)
      var sw = GameObject.Find("ReeloCityBairros/MalhaViaria/Sinalizacao_branca"); var sm = sw.GetComponent<MeshFilter>().sharedMesh; var SM = sw.transform.localToWorldMatrix; var sv = sm.vertices; var st = sm.triangles;
      float ymarca = 0f, tmarca = 0f;
      for (int i = 0; i < st.Length; i += 3) { Vector3 a = SM.MultiplyPoint3x4(sv[st[i]]), b = SM.MultiplyPoint3x4(sv[st[i+1]]), c = SM.MultiplyPoint3x4(sv[st[i+2]]);
        float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x)), z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
        if (x1 < -6.6f || x0 > -5.4f || z1 < 58.15f || z0 > 59.0f) continue; float y = Mathf.Max(a.y, Mathf.Max(b.y, c.y)); if (y > ymarca) { ymarca = y; tmarca = Mathf.InverseLerp(ZC(-6f), YM1, Mathf.Min(z1, YM1)); } }
      tmarca = Mathf.Min(tmarca, 0.97f);
      float hmid = ymarca > 0 ? Mathf.Max(0.045f, ASF + (ymarca + 0.004f - ASF) / (1f - tmarca)) : 0.045f; hmid = Mathf.Min(hmid, 0.12f);
      sb.AppendLine($"B) faixa branca no vão do pilar: y {ymarca:F3} (t {tmarca:F2}) → fundo do rebaixo do pilar {hmid:F3}");
      var M = Object.Instantiate(R0); M.name = "SM_Rampa_ReeloMecanica_v4";
      var vv = new List<Vector3>(); R0.GetVertices(vv); var nn = new List<Vector3>(); R0.GetNormals(nn); var uu = new List<Vector2>(); R0.GetUVs(0, uu);
      var principais = new[]{ new Vector2(-10.45f, -6.50f), new Vector2(-5.50f, -1.60f) };
      var mant = new List<int>(); var tri = R0.GetTriangles(sc); int tirados = 0;
      for (int i = 0; i < tri.Length; i += 3) { float cx = (RM.MultiplyPoint3x4(vv[tri[i]]).x + RM.MultiplyPoint3x4(vv[tri[i+1]]).x + RM.MultiplyPoint3x4(vv[tri[i+2]]).x) / 3f;
        if (principais.Any(r => cx >= r.x - 0.005f && cx <= r.y + 0.005f)) { mant.Add(tri[i]); mant.Add(tri[i+1]); mant.Add(tri[i+2]); } else tirados++; }
      var k = new Constr();
      Peca(k, -10.80f, -10.45f, x => ASF + (CH - ASF) * S((x + 10.80f) / 0.35f));
      Peca(k, -6.50f, -5.50f, x => hmid + (CH - hmid) * S(Mathf.Abs(x + 6f) / 0.5f));
      Peca(k, -1.60f, -1.25f, x => ASF + (CH - ASF) * S((-1.25f - x) / 0.35f));
      int b0 = vv.Count; foreach (var p in k.v) vv.Add(RI.MultiplyPoint3x4(p)); foreach (var q in k.n) nn.Add(RI.MultiplyVector(q).normalized); uu.AddRange(k.uv);
      M.SetVertices(vv); M.SetNormals(nn); M.SetUVs(0, uu);
      mant.AddRange(k.t.Select(i => i + b0)); M.SetTriangles(mant, sc, false); M.RecalculateTangents(); M.RecalculateBounds();
      string pa = "Assets/PipaVerse/Environment/Shops/ReeloMecanica/Models/SM_Rampa_ReeloMecanica_v4.asset"; AssetDatabase.DeleteAsset(pa); AssetDatabase.CreateAsset(M, pa);
      rmf.sharedMesh = M; rmc.sharedMesh = null; rmc.sharedMesh = M;
      try { string pf = "Assets/PipaVerse/Environment/Shops/ReeloMecanica/Prefabs/PF_Shop_ReeloMecanica.prefab"; Backup(pf); PrefabUtility.ApplyObjectOverride(rmf, pf, InteractionMode.AutomatedAction); PrefabUtility.ApplyObjectOverride(rmc, pf, InteractionMode.AutomatedAction); } catch (System.Exception e) { sb.AppendLine("   prefab: " + e.Message); }
      sb.AppendLine($"   abas antigas tiradas ({tirados} tri); 3 peças lisas novas: {k.t.Count / 3} tri, {k.v.Count} vértices; asset {pa}");
    }

    // ================= C) pedras
    {
      var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var pmf = pt.GetComponent<MeshFilter>(); var pmc = pt.GetComponent<MeshCollider>();
      Backup(AssetDatabase.GetAssetPath(pmf.sharedMesh));
      Mesh po = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Rua.asset").OfType<Mesh>().First(x => x.name == "Objeto_4_Pedras");
      var pv = po.vertices; var pn = po.normals; var PM = pt.transform.localToWorldMatrix; var PI = pt.transform.worldToLocalMatrix;
      par = Enumerable.Range(0, pv.Length).ToArray();
      var pos = new Dictionary<Vector3Int, int>(); for (int i = 0; i < pv.Length; i++) { var kk = Vector3Int.RoundToInt(pv[i] * 1000f); if (pos.TryGetValue(kk, out var j)) Une(i, j); else pos[kk] = i; }
      for (int s = 0; s < po.subMeshCount; s++) { var t = po.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { Une(t[i], t[i+1]); Une(t[i], t[i+2]); } }
      var W = pv.Select(p => PM.MultiplyPoint3x4(p)).ToArray(); var N = pn.Select(q => PM.MultiplyVector(q).normalized).ToArray();
      var ilhas = Enumerable.Range(0, pv.Length).GroupBy(Raiz).Select(g => new { r = g.Key, ids = g.ToList(), x0 = g.Min(i => W[i].x), x1 = g.Max(i => W[i].x), zc = g.Average(i => W[i].z), y1 = g.Max(i => W[i].y), eixoX = (g.Max(i => W[i].x) - g.Min(i => W[i].x)) >= (g.Max(i => W[i].z) - g.Min(i => W[i].z)) }).ToList();
      var Z = new Vector2(-10.45f, -1.60f); var sai = new HashSet<int>(); int cort = 0, juntas = 0; var log = new List<string>();
      // 1) trecho rebaixado
      foreach (var il in ilhas) {
        if (il.zc < 57.4f || il.zc > 58.6f || il.x1 <= Z.x || il.x0 >= Z.y) continue;
        if (il.x0 >= Z.x - 0.001f && il.x1 <= Z.y + 0.001f) { sai.Add(il.r); continue; }
        bool ficaEsq = il.x0 < Z.x; float corte = ficaEsq ? Z.x : Z.y, sg = ficaEsq ? 1f : -1f;   // sg: direção da ponta cortada
        foreach (var i in il.ids) if (ficaEsq ? W[i].x > corte : W[i].x < corte) W[i].x = corte;
        // chanfro: os vértices de cima da ponta recuam 0,15 m; a face da ponta vira rampa (normal inclinada para cima)
        var nCh = new Vector3(sg * (il.y1 - 0.0f), 0.15f, 0f).normalized;
        foreach (var i in il.ids) { bool naPonta = Mathf.Abs(W[i].x - corte) < 0.001f; if (!naPonta) continue;
          if (W[i].y > il.y1 - 0.001f) W[i].x -= sg * 0.15f;
          if (Vector3.Dot(N[i], new Vector3(sg, 0, 0)) > 0.9f) N[i] = nCh; }
        cort++; log.Add($"cortada+chanfro {il.x0:F2}..{il.x1:F2} em {corte:F2}");
      }
      // 2) juntas: pedras vizinhas na mesma fiada (mesmo z), vão < 6 cm → cada uma avança metade
      var fiadas = ilhas.Where(il => !sai.Contains(il.r) && il.eixoX).GroupBy(il => Mathf.RoundToInt(il.zc * 20f));
      foreach (var f in fiadas) { var l = f.OrderBy(il => il.x0).ToList();
        for (int a = 0; a + 1 < l.Count; a++) { var A = l[a]; var B = l[a+1];
          float ax1 = A.ids.Max(i => W[i].x), bx0 = B.ids.Min(i => W[i].x), gap = bx0 - ax1; if (gap <= 0.0005f || gap > 0.06f) continue;
          // não fecha junta da ponta chanfrada (a ponta do corte fica no rebaixo)
          foreach (var i in A.ids) if (W[i].x > ax1 - 0.001f) W[i].x += gap / 2f;
          foreach (var i in B.ids) if (W[i].x < bx0 + 0.001f) W[i].x -= gap / 2f;
          juntas++; } }
      var nova = Object.Instantiate(po); nova.vertices = W.Select(p => PI.MultiplyPoint3x4(p)).ToArray(); nova.normals = N.Select(q => PI.MultiplyVector(q).normalized).ToArray();
      for (int s = 0; s < nova.subMeshCount; s++) { var t = nova.GetTriangles(s); var fica = new List<int>(); for (int i = 0; i < t.Length; i += 3) { if (sai.Contains(Raiz(t[i]))) continue; fica.Add(t[i]); fica.Add(t[i+1]); fica.Add(t[i+2]); } nova.SetTriangles(fica, s); }
      nova.RecalculateTangents(); nova.RecalculateBounds(); nova.name = "Objeto_4_Pedras_mecanica";
      string pc = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Objeto_4_Pedras_mecanica.asset"; var velha = AssetDatabase.LoadAssetAtPath<Mesh>(pc);
      EditorUtility.CopySerialized(nova, velha); velha.name = "Objeto_4_Pedras_mecanica"; EditorUtility.SetDirty(velha);
      pmf.sharedMesh = velha; pmc.sharedMesh = null; pmc.sharedMesh = velha;
      sb.AppendLine($"C) guia: {sai.Count} pedras tiradas no rebaixo, {cort} cortadas com chanfro ({string.Join("; ", log)}), {juntas} juntas fechadas");
    }
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); sb.AppendLine("cena salva; backups em " + ANTES);

    // ================= D) medição
    Physics.SyncTransforms();
    { int resta = 0, totv = 0; var porObj = new List<string>();
      foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { var m = mf.sharedMesh; if (!feitos.Contains(m)) continue; var mr = mf.GetComponent<MeshRenderer>(); int s = System.Array.FindIndex(mr.sharedMaterials, q => q && q.name.StartsWith("Meio_fio"));
        var v = m.vertices; var t = m.GetTriangles(s); var M = mf.transform.localToWorldMatrix; int r = 0;
        for (int i = 0; i < t.Length; i += 3) { Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i+1]]), c = M.MultiplyPoint3x4(v[t[i+2]]); var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue; totv++;
          var ce = (a + b + c) / 3f; float yt = Mathf.Max(a.y, Mathf.Max(b.y, c.y)); var p = ce + n * 0.15f; p.y = yt + 1f; var q = ce - n * 0.15f; q.y = yt + 1f;
          if (Physics.Raycast(p, Vector3.down, out var h1, 3f) && Physics.Raycast(q, Vector3.down, out var h2, 3f) && h1.point.y > h2.point.y + 0.05f) r++; }
        if (r > 0) porObj.Add(mf.name + " " + r); resta += r; }
      sb.AppendLine($"D) faces verticais de meio-fio medidas: {totv}; ainda viradas para dentro: {resta} {string.Join("; ", porObj)}"); }
    { int raios = 0, furo = 0, fora = 0; var ex = new List<string>();
      for (float x = -12.5f; x <= 0.5f; x += 0.05f) for (float z = 57.6f; z <= 59.0f; z += 0.01f) { raios++;
        var hs = Physics.RaycastAll(new Vector3(x, 3, z), Vector3.down, 6).Where(h => h.collider.GetComponentInParent<Rigidbody>() == null && h.point.y < 0.5f).OrderBy(h => h.distance).ToArray();
        if (hs.Length == 0 || hs[0].point.y < 0.01f) { furo++; if (ex.Count < 8) ex.Add($"furo ({x:F2},{z:F2})"); continue; }
        float y = hs[0].point.y, zc = ZC(x), esp;
        if (z < zc - 0.015f) { if (Mathf.Abs(y - CH) <= 0.02f || Mathf.Abs(y - 0.20f) <= 0.025f || (y > CH && y < 0.205f)) continue; fora++; if (ex.Count < 8) ex.Add($"calçada ({x:F2},{z:F2}) {hs[0].collider.name}@{y:F3}"); continue; }
        if (z > YM1 + 0.01f) { if (Mathf.Abs(y - ASF) > 0.02f) { fora++; if (ex.Count < 8) ex.Add($"asfalto ({x:F2},{z:F2}) {hs[0].collider.name}@{y:F3}"); } continue; }
        float tt = Mathf.InverseLerp(zc, YM1, z); float hc;
        if (x >= -10.45f && x <= -6.50f || x >= -5.50f && x <= -1.60f) hc = CH; else if (x > -10.80f && x < -10.45f) hc = ASF + (CH - ASF) * S((x + 10.80f) / 0.35f);
        else if (x > -6.50f && x < -5.50f) hc = -1; else if (x > -1.60f && x < -1.25f) hc = ASF + (CH - ASF) * S((-1.25f - x) / 0.35f); else hc = ASF;
        if (hc < 0) { if (y < ASF - 0.005f || y > CH + 0.01f) { fora++; if (ex.Count < 8) ex.Add($"pilar ({x:F2},{z:F2}) {y:F3}"); } continue; }
        esp = ASF + (hc - ASF) * (1f - tt); if (Mathf.Abs(y - esp) > 0.02f) { fora++; if (ex.Count < 8) ex.Add($"rampa ({x:F2},{z:F2}) {hs[0].collider.name}@{y:F3} esp {esp:F3}"); } }
      sb.AppendLine($"D) faixa da guia: {raios} raios; furos {furo}; fora do nível esperado (±2 cm) {fora}  {string.Join(" | ", ex)}"); }
    return sb.ToString();
  }
}

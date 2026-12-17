// 05/11/2026 agente Z (casas-suspeitas) — RODAPÉ (embasamento) das casas que flutuam em parte do contorno: as arestas de baixo
// das paredes EXTERNAS da própria malha (LOD0) descem, na mesma face, mesmo material e UV estendida, até 3 cm dentro do chão
// medido do lado de fora (terreno inclinado: a parte alta já encosta, o resto ganha base). A casa não é esticada nem movida.
// Alvos: Z_casas/rodape_lista.txt (nome da unidade por linha). Modo: Z_casas/rodape_modo.txt = simular | aplicar | desfazer.
// Leitura das unidades e do chão: igual ao z_varrer.cs. Texto original do cabeçalho do z_varrer: Varre TODAS as casas/prédios/barracões da ReeloCity e mede o vão real
// entre a MALHA da base (LOD0 de perto, contorno do PÉ do corpo — células de 0,5 m cuja face mais baixa está a ≤ 0,6 m da
// base da unidade; beiral/marquise/varanda alta ficam de fora) e a superfície mais alta de QUALQUER outra malha visível embaixo
// (chão, calçada, grama, patamar, muro, arrimo, laje do vizinho), por interseção raio×triângulo; mais o raio nos colisores.
// Unidades: regras em tools/agentes_2026-11-05/Z_casas/unidades.txt, uma por linha:
//   <caminho do pai>|<regex do nome do filho>|<regex de agrupamento (grupo 1 = chave) ou vazio>
// Saída: Z_casas/varredura.jsonl (+ resumo). Uso: bash rs.sh z_varrer.cs 900 (fora do Play).
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Z_casas/";
  static string F(float v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
  static string Q(string s) => "\"" + s.Replace("\\", "/").Replace("\"", "'") + "\"";
  static bool EhLodNome(Transform t) { for (int k = 0; k < 4 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("LOD2") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  class Unid { public string nome, grupo; public List<Transform> ts = new List<Transform>(); }
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
    var t0 = System.DateTime.Now; var ci = System.Globalization.CultureInfo.InvariantCulture;
    string filtro = System.IO.File.Exists(DIR + "filtro.txt") ? System.IO.File.ReadAllText(DIR + "filtro.txt").Trim() : "";
    // ---------- unidades ----------
    var unids = new List<Unid>(); var global = new Dictionary<string, Unid>();
    foreach (var linha in System.IO.File.ReadAllLines(DIR + "unidades.txt")) {
      var l = linha.Trim(); if (l.Length == 0 || l.StartsWith("#")) continue; var p = l.Split(new[] { " ~ " }, System.StringSplitOptions.None);
      var pai = GameObject.Find(p[0]); if (!pai) { continue; }
      var rx = new Regex(p[1]); Regex rg = p.Length > 2 && p[2].Length > 0 ? new Regex(p[2]) : null;
      string pref = p.Length > 3 ? p[3] : null; var porChave = pref != null && pref.Length > 0 ? global : new Dictionary<string, Unid>();
      foreach (Transform c in pai.transform) {
        if (!c.gameObject.activeInHierarchy || !rx.IsMatch(c.name)) continue;
        string k = c.name; if (rg != null) { var m = rg.Match(c.name); if (!m.Success) continue; k = m.Groups[1].Value; } if (pref != null && pref.Length > 0) k = pref + k;
        if (!porChave.TryGetValue(k, out var u)) { porChave[k] = u = new Unid { nome = k, grupo = p[0] }; unids.Add(u); }
        u.ts.Add(c);
      }
    }
    if (filtro.Length > 0) { var fl = filtro.Split('|'); unids = unids.Where(u => fl.Any(f => (u.grupo + "/" + u.nome).Contains(f))).ToList(); }
    // renderers de perto de cada unidade (LOD0 ou fora de LODGroup, sem nomes de LOD)
    var dono = new Dictionary<Renderer, int>(); var perto = new List<MeshRenderer[]>();
    var lodAlto = new HashSet<Renderer>();
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { var ls = lg.GetLODs(); for (int li = 1; li < ls.Length; li++) foreach (var r in ls[li].renderers) if (r) lodAlto.Add(r); }
    for (int i = 0; i < unids.Count; i++) {
      var lst = new List<MeshRenderer>();
      foreach (var t in unids[i].ts) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { dono[r] = i; if (r is MeshRenderer mr && r.enabled && r.gameObject.activeInHierarchy && !lodAlto.Contains(r) && !EhLodNome(r.transform)) lst.Add(mr); }
      perto.Add(lst.ToArray());
    }
    // ---------- grade de triângulos de TODAS as outras malhas visíveis perto das unidades ----------
    const float CEL = 4f; long Ch(int ix, int iz) => ((long)ix << 32) ^ (uint)iz;
    var celUsadas = new HashSet<long>(); var caixas = new List<Bounds>();
    foreach (var pr in perto) { if (pr.Length == 0) { caixas.Add(new Bounds()); continue; } var bb = pr[0].bounds; foreach (var r in pr) bb.Encapsulate(r.bounds); caixas.Add(bb); bb.Expand(new Vector3(2, 0, 2));
      for (int ix = Mathf.FloorToInt(bb.min.x / CEL); ix <= Mathf.FloorToInt(bb.max.x / CEL); ix++) for (int iz = Mathf.FloorToInt(bb.min.z / CEL); iz <= Mathf.FloorToInt(bb.max.z / CEL); iz++) celUsadas.Add(Ch(ix, iz)); }
    var nomesChao = new List<string>(); var idxNome = new Dictionary<string, int>();
    var grade = new Dictionary<long, List<(Vector3 a, Vector3 b, Vector3 c, int n, int dono)>>();
    long triTot = 0; int malhasChao = 0;
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var r = mf.GetComponent<MeshRenderer>(); if (!r || !r.enabled || !mf.sharedMesh || lodAlto.Contains(r) || EhLodNome(r.transform)) continue;
      var bnd = r.bounds; bool toca = false;
      for (int ix = Mathf.FloorToInt(bnd.min.x / CEL); ix <= Mathf.FloorToInt(bnd.max.x / CEL) && !toca; ix++) for (int iz = Mathf.FloorToInt(bnd.min.z / CEL); iz <= Mathf.FloorToInt(bnd.max.z / CEL); iz++) if (celUsadas.Contains(Ch(ix, iz))) { toca = true; break; }
      if (!toca) continue;
      int dn = dono.TryGetValue(r, out var dd) ? dd : -1;
      Vector3[] vs; int[] ts; try { vs = mf.sharedMesh.vertices; ts = mf.sharedMesh.triangles; } catch { continue; }
      if (vs.Length == 0) continue; malhasChao++;
      string nm = r.transform.parent ? r.transform.parent.name + "/" + r.name : r.name; if (!idxNome.TryGetValue(nm, out int ni)) { ni = nomesChao.Count; nomesChao.Add(nm); idxNome[nm] = ni; }
      var M = r.transform.localToWorldMatrix; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
      for (int k = 0; k + 2 < ts.Length; k += 3) {
        Vector3 a = vs[ts[k]], b2 = vs[ts[k + 1]], c = vs[ts[k + 2]];
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b2.x, c.x) / CEL), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b2.x, c.x) / CEL);
        int z0 = Mathf.FloorToInt(Mathf.Min(a.z, b2.z, c.z) / CEL), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b2.z, c.z) / CEL);
        if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
        for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = Ch(ix, iz); if (!celUsadas.Contains(kk)) continue;
          if (!grade.TryGetValue(kk, out var lst)) grade[kk] = lst = new List<(Vector3, Vector3, Vector3, int, int)>(); lst.Add((a, b2, c, ni, dn)); triTot++; }
      }
    }
    // superfície mais alta de malha que NÃO é da unidade, abaixo de yMax, no ponto (x,z)
    float? Chao(float x, float z, float yMax, int eu, out int quem) {
      quem = -1; float? melhor = null;
      if (!grade.TryGetValue(Ch(Mathf.FloorToInt(x / CEL), Mathf.FloorToInt(z / CEL)), out var l)) return null;
      foreach (var (a, bb, c, ni, dn) in l) {
        if (dn == eu) continue;
        if (Mathf.Max(a.x, bb.x, c.x) < x || Mathf.Min(a.x, bb.x, c.x) > x || Mathf.Max(a.z, bb.z, c.z) < z || Mathf.Min(a.z, bb.z, c.z) > z) continue;
        float d = (bb.z - c.z) * (a.x - c.x) + (c.x - bb.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) continue;
        float w1 = ((bb.z - c.z) * (x - c.x) + (c.x - bb.x) * (z - c.z)) / d, w2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, w3 = 1 - w1 - w2;
        if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
        float y = w1 * a.y + w2 * bb.y + w3 * c.y; if (y > yMax) continue;
        if (melhor == null || y > melhor) { melhor = y; quem = ni; }
      }
      return melhor;
    }
    // ---------- rodapé ----------
    string modo = System.IO.File.ReadAllText(DIR + "rodape_modo.txt").Trim();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (modo == "desfazer") { int nd = 0; foreach (var u in unids) foreach (var t in u.ts) foreach (var tr in t.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Z_Rodape").ToArray()) { Object.DestroyImmediate(tr.gameObject); nd++; }
      UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); return "desfeitos " + nd + (UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena) ? " CENA SALVA" : " ERRO AO SALVAR"); }
    var pontos = new List<(string u, float x, float z, float r)>();
    if (System.IO.File.Exists(DIR + "rodape_pontos.txt")) foreach (var lp in System.IO.File.ReadAllLines(DIR + "rodape_pontos.txt")) { var q = lp.Trim().Split(' '); if (q.Length < 4) continue; var ic = System.Globalization.CultureInfo.InvariantCulture; pontos.Add((q[0], float.Parse(q[1], ic), float.Parse(q[2], ic), float.Parse(q[3], ic))); }
    bool chanfroOk = System.IO.File.Exists(DIR + "rodape_chanfro.txt");
    bool soPontos = modo.EndsWith("_pontos"); if (soPontos) modo = modo.Replace("_pontos", "");
    var alvos = new HashSet<string>(System.IO.File.ReadAllLines(DIR + "rodape_lista.txt").Select(x => x.Trim()).Where(x => x.Length > 0));
    var sb = new StringBuilder(); int nObj = 0, nQuad = 0;
    var lodDe = new Dictionary<Renderer, LODGroup>(); foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { var ls = lg.GetLODs(); if (ls.Length > 0) foreach (var r in ls[0].renderers) if (r) lodDe[r] = lg; }
    for (int i = 0; i < unids.Count; i++) {
      var u = unids[i]; if (!alvos.Contains(u.nome)) continue; var rends = perto[i]; if (rends.Length == 0) continue;
      if (!soPontos && rends.Any(r => r.name == "Z_Rodape")) { sb.AppendLine("JA_TEM " + u.nome); continue; }
      var meus = pontos.Where(pp => pp.u == u.nome).ToList(); if (soPontos && meus.Count == 0) continue;
      if (modo == "testar") foreach (var r in rends) if (r.name == "Z_Rodape") r.enabled = false;
      rends = rends.Where(r => r.name != "Z_Rodape").ToArray();
      const float C = 0.5f; var fundo = new Dictionary<long, float>();
      var malhas = new List<(MeshRenderer r, Vector3[] w, Vector2[] uv, Mesh m)>();
      foreach (var r in rends) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh; Vector3[] vs; int[] ts; try { vs = m.vertices; ts = m.triangles; } catch { continue; }
        var M = r.transform.localToWorldMatrix; var w = new Vector3[vs.Length]; for (int k = 0; k < vs.Length; k++) w[k] = M.MultiplyPoint3x4(vs[k]);
        malhas.Add((r, w, m.uv, m));
        for (int k = 0; k + 2 < ts.Length; k += 3) { Vector3 a = w[ts[k]], bb = w[ts[k+1]], c = w[ts[k+2]]; float ymin = Mathf.Min(a.y, bb.y, c.y);
          int x0 = Mathf.FloorToInt(Mathf.Min(a.x, bb.x, c.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(a.x, bb.x, c.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(a.z, bb.z, c.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(a.z, bb.z, c.z) / C);
          if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
          for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = Ch(ix, iz); if (!fundo.TryGetValue(kk, out var f0) || ymin < f0) fundo[kk] = ymin; } } }
      if (fundo.Count == 0) continue;
      var fs = fundo.Values.OrderBy(v => v).ToList(); float baseU = fs[Mathf.FloorToInt(0.05f * (fs.Count - 1))];
      // fora = célula sem PÉ da casa (fundo até 0,6 m acima da base); beiral/telhado por cima não conta como planta
      bool Fora(Vector3 p) => !(fundo.TryGetValue(Ch(Mathf.FloorToInt(p.x / C), Mathf.FloorToInt(p.z / C)), out var fz) && fz <= baseU + 0.6f);
      // a aresta é o ponto mais baixo da casa ali (janela/peitoril/porta acima de outra peça não descem)
      bool Fundo(Vector3 p, float y) { float best = float.PositiveInfinity; if (fundo.TryGetValue(Ch(Mathf.FloorToInt(p.x / C), Mathf.FloorToInt(p.z / C)), out var fz) && fz < best) best = fz; return y <= best + 0.01f; }
      float dMax = 0; int qU = 0; int nGrande = 0;
      foreach (var (r, w, uv, m) in malhas) {
        var W2L = r.transform.worldToLocalMatrix; var pos = new List<Vector3>(); var uvs = new List<Vector2>(); var subs = new List<List<int>>();
        bool temUv = uv != null && uv.Length == w.Length; float yMinMalha = w.Length > 0 ? w.Min(x => x.y) : 0f;
        // arestas de contorno (usadas por 1 triângulo só, vértices soldados por posição): borda de laje/piso sem face lateral
        string K(Vector3 v) => Mathf.RoundToInt(v.x * 200) + "," + Mathf.RoundToInt(v.y * 200) + "," + Mathf.RoundToInt(v.z * 200);
        var usoAresta = new Dictionary<string, int>();
        for (int s = 0; s < m.subMeshCount; s++) { var tri = m.GetTriangles(s); for (int k = 0; k + 2 < tri.Length; k += 3) for (int e = 0; e < 3; e++) { string ka = K(w[tri[k + e]]), kb = K(w[tri[k + (e + 1) % 3]]); string kk = string.CompareOrdinal(ka, kb) < 0 ? ka + "|" + kb : kb + "|" + ka; usoAresta[kk] = usoAresta.TryGetValue(kk, out var c0) ? c0 + 1 : 1; } }
        bool Contorno(Vector3 a, Vector3 b) { string ka = K(a), kb = K(b); string kk = string.CompareOrdinal(ka, kb) < 0 ? ka + "|" + kb : kb + "|" + ka; return usoAresta.TryGetValue(kk, out var c1) && c1 == 1; }
        for (int s = 0; s < m.subMeshCount; s++) { var tri = m.GetTriangles(s); var lst = new List<int>();
          for (int k = 0; k + 2 < tri.Length; k += 3) {
            int[] id = { tri[k], tri[k + 1], tri[k + 2] }; Vector3 p0 = w[id[0]], p1 = w[id[1]], p2 = w[id[2]];
            var n = Vector3.Cross(p1 - p0, p2 - p0); if (n.sqrMagnitude < 1e-10f) continue; n.Normalize();
            bool laje = Mathf.Abs(n.y) > 0.7f; bool chanfro = !laje && Mathf.Abs(n.y) > 0.3f; if (chanfro && !chanfroOk) continue;   // chanfro/curva inclinada: só com rodape_chanfro.txt
            var nh0 = new Vector3(n.x, 0, n.z).normalized; var n0 = n;
            Vector3 e1 = p1 - p0, e2 = p2 - p0; float d11 = Vector3.Dot(e1, e1), d12 = Vector3.Dot(e1, e2), d22 = Vector3.Dot(e2, e2), den = d11 * d22 - d12 * d12;
            Vector2 UV(Vector3 x) { if (!temUv || Mathf.Abs(den) < 1e-12f) return Vector2.zero; var q = x - p0; float q1 = Vector3.Dot(q, e1), q2 = Vector3.Dot(q, e2); float aa = (d22 * q1 - d12 * q2) / den, bb2 = (d11 * q2 - d12 * q1) / den; return uv[id[0]] + aa * (uv[id[1]] - uv[id[0]]) + bb2 * (uv[id[2]] - uv[id[0]]); }
            for (int e = 0; e < 3; e++) {
              Vector3 A = w[id[e]], B = w[id[(e + 1) % 3]], Cc = w[id[(e + 2) % 3]]; var nh = nh0; n = n0;
              if (laje) {   // borda solta de laje/piso: desce a partir da borda, virada para fora (longe do 3º vértice)
                if (Mathf.Abs(A.y - B.y) > 0.02f || Mathf.Max(A.y, B.y) > baseU + 0.6f || !Contorno(A, B)) continue;
                var ab = B - A; var perp = new Vector3(-ab.z, 0, ab.x).normalized; if (Vector3.Dot(perp, Cc - A) > 0) perp = -perp; nh = perp; n = perp;
              } else
              if (Mathf.Abs(A.y - B.y) > 0.02f || Cc.y < Mathf.Max(A.y, B.y) + 0.05f || Mathf.Max(A.y, B.y) > baseU + 0.6f) continue;   // aresta de baixo, horizontal, perto da base
              var mid = (A + B) * 0.5f; bool duplo = false;
              bool forcado = meus.Any(pp => (mid.x - pp.x) * (mid.x - pp.x) + (mid.z - pp.z) * (mid.z - pp.z) <= pp.r * pp.r);
              if (soPontos && !forcado) continue;
              if (forcado) { duplo = true; if (u.nome.StartsWith("PF_loja") && Mathf.Max(A.y, B.y) > baseU + 0.05f) continue; }   // forçado: só aresta no nível da base (móvel/balcão interno não desce)
              if (!laje && !Fora(mid + nh * 0.6f) && Fora(mid - nh * 0.6f)) { nh = -nh; duplo = true; }   // casca interna (normal para dentro) na borda externa: rodapé dos dois lados
              bool livre = forcado && !u.nome.StartsWith("PF_loja");   // Predio_137: base sobre peça mais baixa da própria unidade — vale toda aresta que é a mais baixa DESTA malha
              if (livre && (yMinMalha > baseU + 0.25f || Mathf.Max(A.y, B.y) > yMinMalha + 0.03f)) continue;   // só a malha de base (a mais baixa), não as paredes apoiadas em cima dela
              if (!forcado && !Fora(mid + nh * 0.6f)) continue;
              if (!forcado && !Fundo(mid - nh * 0.05f, Mathf.Max(A.y, B.y))) continue;   // só parede externa (do lado de fora não há planta da casa)
              int nseg = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(A, B) / 0.5f));
              for (int sg = 0; sg < nseg; sg++) {
                Vector3 ta = Vector3.Lerp(A, B, (float)sg / nseg), tb = Vector3.Lerp(A, B, (float)(sg + 1) / nseg);
                float G(Vector3 t) { float best = float.NegativeInfinity; foreach (var off in new[] { 0.15f, 0.35f }) { var g = Chao(t.x + nh.x * off, t.z + nh.z * off, t.y + 1.0f, i, out _); if (g != null && g.Value > best) best = g.Value; } return best; }
                float ga = G(ta), gb = G(tb); if (float.IsNegativeInfinity(ga) || float.IsNegativeInfinity(gb)) continue;
                float da = ta.y - ga, db = tb.y - gb; if (Mathf.Max(da, db) <= 0.015f) continue;
                if (Mathf.Max(da, db) > 1.0f) { nGrande++; continue; }   // vão > 1 m não vira rodapé (relatado à parte)
                dMax = Mathf.Max(dMax, Mathf.Max(da, db));
                var ba = new Vector3(ta.x, Mathf.Min(ta.y, ga - 0.03f), ta.z); var bbv = new Vector3(tb.x, Mathf.Min(tb.y, gb - 0.03f), tb.z);
                int b0 = pos.Count; Vector3[] q4 = { ta, tb, bbv, ba };
                var nn0 = n0;   // UV: ponto projetado no plano do triângulo (parede reta: igual; chanfro/curva: continua a textura da face)
                Vector2 UVp(Vector3 qv) { if (laje) return UV(new Vector3(qv.x, Mathf.Max(ta.y, tb.y), qv.z) + nh * Mathf.Max(0f, Mathf.Max(ta.y, tb.y) - qv.y)); return UV(qv - nn0 * Vector3.Dot(qv - p0, nn0)); }
                foreach (var qv in q4) { pos.Add(W2L.MultiplyPoint3x4(qv)); uvs.Add(UVp(qv)); }
                var nq = Vector3.Cross(q4[1] - q4[0], q4[2] - q4[0]);
                bool frente = Vector3.Dot(nq, nh) >= 0;   // a face de fora aponta para fora (nh), nunca para dentro
                if (frente) lst.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 }); else lst.AddRange(new[] { b0, b0 + 2, b0 + 1, b0, b0 + 3, b0 + 2 });
                if (duplo) {   // verso com vértices PRÓPRIOS (vértice compartilhado pelos dois lados zera a normal = placa preta)
                  int b1 = pos.Count; foreach (var qv in q4) { pos.Add(W2L.MultiplyPoint3x4(qv)); uvs.Add(UVp(qv)); }
                  if (frente) lst.AddRange(new[] { b1, b1 + 2, b1 + 1, b1, b1 + 3, b1 + 2 }); else lst.AddRange(new[] { b1, b1 + 1, b1 + 2, b1, b1 + 2, b1 + 3 }); }
                qU++;
              }
            }
          }
          subs.Add(lst); }
        if (pos.Count == 0) continue;
        nObj++;
        if (modo == "aplicar" || modo == "testar") {
          var go = new GameObject("Z_Rodape"); go.transform.SetParent(r.transform, false); go.layer = r.gameObject.layer;
          var mesh = new Mesh { name = "Z_Rodape_" + u.nome + "_" + r.name }; mesh.indexFormat = pos.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
          mesh.SetVertices(pos); mesh.SetUVs(0, uvs); var usados = new List<int>(); for (int s = 0; s < subs.Count; s++) if (subs[s].Count > 0) usados.Add(s);
          mesh.subMeshCount = usados.Count; for (int k = 0; k < usados.Count; k++) mesh.SetTriangles(subs[usados[k]], k);
          mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
          go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>();
          var mats = r.sharedMaterials; mr.sharedMaterials = usados.Select(s => s < mats.Length ? mats[s] : mats[mats.Length - 1]).ToArray();
          mr.shadowCastingMode = r.shadowCastingMode; mr.receiveShadows = r.receiveShadows;
          UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, UnityEditor.GameObjectUtility.GetStaticEditorFlags(r.gameObject));
          if (lodDe.TryGetValue(r, out var lg)) { var ls = lg.GetLODs(); ls[0].renderers = ls[0].renderers.Concat(new Renderer[] { mr }).ToArray(); lg.SetLODs(ls); }
        }
      }
      nQuad += qU; sb.AppendLine($"{u.nome} quads={qU} vaoMax={dMax * 1000:F0} mm" + (nGrande > 0 ? $" (trechos >1 m ignorados={nGrande})" : ""));
    }
    string fim = "";
    if (modo == "aplicar") { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); fim = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena) ? " CENA SALVA" : " ERRO AO SALVAR"; }
    return $"modo={modo} objetos={nObj} quads={nQuad}{fim} t={(System.DateTime.Now - t0).TotalSeconds:F0}s" + System.Environment.NewLine + sb.ToString();
  }
}

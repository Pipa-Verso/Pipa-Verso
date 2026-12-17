// tampa3 (12/12 02:50): igual à tampa2, mas o Play mostrou a guia da meia-volta escura e mudando de cor nas emendas (RecalculateNormals fazia a média
// entre guia, topo e sarjeta). Agora as normais da malha original ficam; nos vértices recortados são interpoladas; cada segmento do perfil na meia-volta
// tem vértices próprios com as normais do trecho reto no plano da emenda (lidas dos vértices recortados), giradas com a seção.
// Pedido 11/12 item 8 (CORRETOR, 12/12, CQ: "a guia e a sarjeta das duas emendas têm que encontrar o trecho reto exatamente; desencontro em mm = 0").
// A tampa anterior (cen_item8_tampa.cs) usava um perfil fixo (guia vertical em 3,52 m, 0,5 m de sobreposição 3 mm acima): o trecho reto tem a
// guia inclinada e de topo arredondado em outra posição, e por isso ficava salto/degrau nas emendas. Agora, por regra (LOD0/1/2):
// 1) a rua é CORTADA exatamente no plano da emenda (perpendicular ao eixo, 23,2°, em O): triângulos que cruzam o plano são recortados;
// 2) a seção verdadeira do trecho reto nesse plano (todas as arestas que o cruzam: asfalto, sarjeta, guia, calçada e saia) é lida de cada lado
//    (galhos escondidos sob a sarjeta são podados: ficam só as duas pontas de fora);
// 3) a tampa redonda gira essa seção em volta de O, passando do perfil esquerdo (−90°) para o direito (+90°) trecho por trecho (mesma ordem de
//    materiais; cada lado com os seus próprios vértices). Nas duas emendas a tampa começa com OS MESMOS vértices do trecho reto: desencontro 0.
// Rodar sobre as malhas de antes da tampa (git HEAD: LN_R1_Q2_4_LOD*_2026-12-11.asset). ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static readonly Vector3 D = new Vector3(Mathf.Cos(23.2f * Mathf.Deg2Rad), 0, Mathf.Sin(23.2f * Mathf.Deg2Rad)), Wd = new Vector3(-Mathf.Sin(23.2f * Mathf.Deg2Rad), 0, Mathf.Cos(23.2f * Mathf.Deg2Rad));
  static readonly Vector3 O = new Vector3(146.46f, 0, 263.63f) + D * 4f; static int N = 32; const float RZONA = 14f;   // estações da meia-volta por LOD: 32 / 20 / 12 (polígonos otimizados)
  class Pt { public float r, y; public int sub; public Vector2 nrm, nIn, nOut; }   /* nIn/nOut = normal de vértice do trecho que chega / que sai */   // r = distância lateral para fora (do lado), y; sub e normal (r, y) do trecho que SAI deste ponto
  public static string Run() { bool ap = "@ARG@" == "APLICAR"; string res = "";
    for (int L = 0; L < 3; L++) { N = L == 0 ? 32 : L == 1 ? 20 : 12;
      var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(x => x.name == "LN_R1_Q2_4_LOD" + L);
      var W = go.transform.localToWorldMatrix; var I = W.inverse; var m = go.GetComponent<MeshFilter>().sharedMesh;
      var v = m.vertices.ToList(); var uv = m.uv.ToList(); bool temUv2 = m.uv2 != null && m.uv2.Length == m.vertexCount; var uv2 = temUv2 ? m.uv2.ToList() : null;
      var w = v.Select(p => W.MultiplyPoint3x4(p)).ToList(); var nr = m.normals.Select(n => W.MultiplyVector(n).normalized).ToList(); var nvSec = new List<(Vector3 p, int sub, Vector3 fn, Vector3 vn)>();
      float Dd(Vector3 p) => Vector3.Dot(p - O, D);
      int Novo(Vector3 pw, Vector2 u, Vector2 u2, Vector3 nw) { v.Add(I.MultiplyPoint3x4(pw)); w.Add(pw); nr.Add(nw.normalized); uv.Add(u); if (temUv2) uv2.Add(u2); return v.Count - 1; }
      // 1) recorte no plano Dd = 0 (fica o lado Dd <= 0) + seção
      var subs = new List<List<int>>(); var secao = new List<(Vector3 a, Vector3 b, int sub, Vector3 n)>(); int recort = 0, tir = 0;
      var cache = new Dictionary<long, int>();
      int Corte(int ia, int ib) { long k = ((long)Mathf.Min(ia, ib) << 32) | (uint)Mathf.Max(ia, ib); if (cache.TryGetValue(k, out int j)) return j; float da = Dd(w[ia]), db = Dd(w[ib]); float t = da / (da - db);
        j = Novo(Vector3.Lerp(w[ia], w[ib], t), Vector2.Lerp(uv[ia], uv[ib], t), temUv2 ? Vector2.Lerp(uv2[ia], uv2[ib], t) : Vector2.zero, Vector3.Lerp(nr[ia], nr[ib], t)); cache[k] = j; return j; }
      for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var keep = new List<int>();
        for (int i = 0; i < t.Length; i += 3) { int[] q = { t[i], t[i+1], t[i+2] }; var c = (w[q[0]] + w[q[1]] + w[q[2]]) / 3f; var dc = c - O; dc.y = 0;
          if (dc.magnitude > RZONA) { keep.AddRange(q); continue; }
          var dd = q.Select(x => Dd(w[x])).ToArray(); int fora = dd.Count(x => x > 1e-5f);
          if (fora == 0) { keep.AddRange(q); continue; } if (fora == 3) { tir++; continue; }
          recort++; var poly = new List<int>();
          for (int e = 0; e < 3; e++) { int a = q[e], b = q[(e + 1) % 3]; float da = dd[e], db = dd[(e + 1) % 3]; if (da <= 1e-5f) poly.Add(a); if ((da <= 1e-5f) != (db <= 1e-5f)) poly.Add(Corte(a, b)); }
          for (int k = 1; k + 1 < poly.Count; k++) keep.AddRange(new[]{ poly[0], poly[k], poly[k+1] });
          var nn = Vector3.Cross(w[q[1]] - w[q[0]], w[q[2]] - w[q[0]]).normalized; var noPlano = poly.Where(x => Mathf.Abs(Dd(w[x])) < 1e-4f).ToList();
          if (s <= 3 && noPlano.Count == 2) { secao.Add((w[noPlano[0]], w[noPlano[1]], s, nn)); foreach (var x in noPlano) nvSec.Add((w[x], s, nn, nr[x])); } }
        subs.Add(keep); }
      // 2) seção encadeada: de uma ponta à outra (um caminho só), cortada no eixo
      // junções em T (LOD2: a sarjeta termina no meio da face da guia): parte cada segmento nos pontos de outros que caem sobre ele (< 3 mm; o corte é feito no próprio ponto do outro)
      { var todos = secao.SelectMany(x => new[]{ x.a, x.b }).ToList();
        var ext = todos.Where(pp => todos.Count(zz => (zz - pp).sqrMagnitude < 1e-6f) == 1).ToList();   /* só pontas soltas (fim de um segmento que não liga em nada) */ var nov = new List<(Vector3 a, Vector3 b, int sub, Vector3 n)>();
        foreach (var sg in secao) { var ab = sg.b - sg.a; float l2 = ab.sqrMagnitude; var cortes = new List<(float t, Vector3 q)>();
          if (l2 > 1e-10f) foreach (var q in ext) { float t = Vector3.Dot(q - sg.a, ab) / l2; if (t <= 1e-3f || t >= 1 - 1e-3f) continue; if ((sg.a + ab * t - q).magnitude < 3e-3f) cortes.Add((t, q)); }
          cortes = cortes.OrderBy(x => x.t).ToList(); var ant0 = sg.a; foreach (var (t, q) in cortes) { if ((q - ant0).sqrMagnitude < 1e-8f) continue; nov.Add((ant0, q, sg.sub, sg.n)); ant0 = q; } nov.Add((ant0, sg.b, sg.sub, sg.n)); }
        secao = nov; }
      var pts = new List<Vector3>(); int Id(Vector3 p) { for (int i = 0; i < pts.Count; i++) if ((pts[i] - p).sqrMagnitude < 1e-6f) return i; pts.Add(p); return pts.Count - 1; }
      var adj = new Dictionary<int, List<(int o, int sub, Vector3 n)>>();
      foreach (var sg in secao) { int a = Id(sg.a), b = Id(sg.b); if (a == b) continue; if (!adj.ContainsKey(a)) adj[a] = new List<(int, int, Vector3)>(); if (!adj.ContainsKey(b)) adj[b] = new List<(int, int, Vector3)>();
        if (adj[a].Any(x => x.o == b)) continue; adj[a].Add((b, sg.sub, sg.n)); adj[b].Add((a, sg.sub, sg.n)); }
      // galhos escondidos (a face da guia continua por baixo da sarjeta até y 0,22): poda as pontas que não são as duas de fora (pé da saia)
      int podados = 0;
      { float LatP(int i) => Vector3.Dot(pts[i] - O, Wd);
        while (true) { var fol = adj.Where(kv => kv.Value.Count == 1).Select(kv => kv.Key).ToList(); if (fol.Count <= 2) break;
          int esq = fol.OrderBy(LatP).First(), dir = fol.OrderBy(LatP).Last(); var tira = fol.Where(x => x != esq && x != dir).ToList(); if (tira.Count == 0) break;
          foreach (var x in tira) { foreach (var e in adj[x]) adj[e.o].RemoveAll(z => z.o == x); adj.Remove(x); podados++; } } }
      var pontas = adj.Where(kv => kv.Value.Count == 1).Select(kv => kv.Key).ToList(); int ramos = adj.Count(kv => kv.Value.Count > 2);
      if (pontas.Count != 2 || ramos > 0) { res += $"LOD{L}: seção não é um caminho só (pontas {pontas.Count}, ramos {ramos}, segmentos {secao.Count}) — não aplicado; "; continue; }
      float Lat(Vector3 p) => Vector3.Dot(p - O, Wd);
      Vector3 NV(Vector3 p, Vector3 fn) { foreach (var e in nvSec) if ((e.p - p).sqrMagnitude < 1e-6f && Vector3.Dot(e.fn, fn) > 0.99f) return e.vn; return fn; }   /* normal de vértice do trecho reto neste ponto, para a face fn */
      int ini = Lat(pts[pontas[0]]) < Lat(pts[pontas[1]]) ? pontas[0] : pontas[1];   // começa na ponta esquerda (−Wd)
      var cam = new List<int>{ ini }; var camSub = new List<int>(); var camN = new List<Vector3>(); int ant = -1, at = ini;
      while (true) { var prox = adj[at].Where(x => x.o != ant).ToList(); if (prox.Count == 0) break; ant = at; at = prox[0].o; cam.Add(at); camSub.Add(prox[0].sub); camN.Add(prox[0].n); }
      // corta no eixo (Lat = 0) num trecho de asfalto
      int kx = -1; for (int k = 0; k + 1 < cam.Count; k++) { float a = Lat(pts[cam[k]]), b = Lat(pts[cam[k+1]]); if (a <= 0 && b > 0 && camSub[k] == 0) { kx = k; break; } }
      if (kx < 0) { res += $"LOD{L}: eixo não cruza o asfalto — não aplicado; "; continue; }
      { float a = Lat(pts[cam[kx]]), b = Lat(pts[cam[kx+1]]); var pc = Vector3.Lerp(pts[cam[kx]], pts[cam[kx+1]], -a / (b - a)); pts.Add(pc); cam.Insert(kx + 1, pts.Count - 1); camSub.Insert(kx + 1, camSub[kx]); camN.Insert(kx + 1, camN[kx]); kx++; }
      var centro = pts[cam[kx]];
      // perfil de cada lado, do eixo para fora: (r, y) com o sub e a normal (em r,y) do trecho seguinte
      List<Pt> Lado(int sinal) { var l = new List<Pt>(); var dir = Wd * sinal;
        if (sinal > 0) for (int k = kx; k < cam.Count; k++) { var p = pts[cam[k]]; var n = k < camSub.Count ? camN[k] : Vector3.zero; var nI = k > kx ? NV(p, camN[k-1]) : Vector3.up; var nO = k < camSub.Count ? NV(p, camN[k]) : nI; if (k == kx) nI = nO; l.Add(new Pt{ r = Vector3.Dot(p - O, dir), y = p.y, sub = k < camSub.Count ? camSub[k] : -1, nrm = new Vector2(Vector3.Dot(n, dir), n.y), nIn = new Vector2(Vector3.Dot(nI, dir), nI.y), nOut = new Vector2(Vector3.Dot(nO, dir), nO.y) }); }
        else for (int k = kx; k >= 0; k--) { var p = pts[cam[k]]; var n = k > 0 ? camN[k-1] : Vector3.zero; var nI = k < kx ? NV(p, camN[k]) : Vector3.up; var nO = k > 0 ? NV(p, camN[k-1]) : nI; if (k == kx) nI = nO; l.Add(new Pt{ r = Vector3.Dot(p - O, dir), y = p.y, sub = k > 0 ? camSub[k-1] : -1, nrm = new Vector2(Vector3.Dot(n, dir), n.y), nIn = new Vector2(Vector3.Dot(nI, dir), nI.y), nOut = new Vector2(Vector3.Dot(nO, dir), nO.y) }); }
        return l; }
      var Le = Lado(-1); var Ld = Lado(1);
      // trechos por material (mesma ordem dos dois lados)
      List<(int sub, List<Pt> p)> Runs(List<Pt> l) { var rr = new List<(int, List<Pt>)>(); for (int k = 0; k + 1 < l.Count; k++) { if (rr.Count == 0 || rr[rr.Count - 1].Item1 != l[k].sub) rr.Add((l[k].sub, new List<Pt>{ l[k] })); rr[rr.Count - 1].Item2.Add(l[k+1]); } return rr; }
      var Re = Runs(Le); var Rd = Runs(Ld);
      string seq(List<(int sub, List<Pt> p)> r) => string.Join(",", r.Select(x => x.sub));
      if (seq(Re) != seq(Rd)) { res += $"LOD{L}: ordem de materiais diferente nos dois lados (esq {seq(Re)} / dir {seq(Rd)}) — não aplicado; "; continue; }
      // reamostra cada trecho nas frações de comprimento dos DOIS lados (cada lado mantém todos os seus vértices)
      var perfE = new List<(Pt a, Pt b)>(); var perfil = new List<(int sub, List<(Pt e, Pt d)> pares, Vector2 nE, Vector2 nD)>();
      Pt Em(List<Pt> l, float f) { var c = new float[l.Count]; for (int k = 1; k < l.Count; k++) c[k] = c[k-1] + new Vector2(l[k].r - l[k-1].r, l[k].y - l[k-1].y).magnitude; float tot = Mathf.Max(1e-6f, c[l.Count - 1]), alvo = f * tot;
        for (int k = 1; k < l.Count; k++) if (alvo <= c[k] + 1e-7f) { float t = c[k] - c[k-1] < 1e-7f ? 0 : (alvo - c[k-1]) / (c[k] - c[k-1]); if (t <= 1e-6f) return l[k-1]; if (t >= 1 - 1e-6f) return l[k]; var nm = Vector2.Lerp(l[k-1].nOut, l[k].nIn, t); return new Pt{ r = Mathf.Lerp(l[k-1].r, l[k].r, t), y = Mathf.Lerp(l[k-1].y, l[k].y, t), sub = l[k-1].sub, nrm = l[k-1].nrm, nIn = nm, nOut = nm }; } return l[l.Count - 1]; }
      List<float> Fr(List<Pt> l) { var c = new List<float>{ 0 }; for (int k = 1; k < l.Count; k++) c.Add(c[k-1] + new Vector2(l[k].r - l[k-1].r, l[k].y - l[k-1].y).magnitude); float tot = Mathf.Max(1e-6f, c[c.Count - 1]); return c.Select(x => x / tot).ToList(); }
      for (int g = 0; g < Re.Count; g++) { var fs = Fr(Re[g].p).Concat(Fr(Rd[g].p)).Select(x => Mathf.Round(x * 1e5f) / 1e5f).Distinct().OrderBy(x => x).ToList();
        perfil.Add((Re[g].sub, fs.Select(f => (Em(Re[g].p, f), Em(Rd[g].p, f))).ToList(), Re[g].p[0].nrm, Rd[g].p[0].nrm)); }
      // 3) tampa: N+1 estações de −90° (lado esquerdo, −Wd) a +90° (direito, +Wd)
      Vector3 Dir(int i) { float a = -90f + 180f * i / N; return Quaternion.AngleAxis(-a, Vector3.up) * D; }
      float erro = 0f; int novos = 0, inv = 0;
      var estacoes = new List<List<Vector3>>[N + 1];
      foreach (var (sub, pares, nE, nD) in perfil) {
        var col = new List<Vector3>[N + 1];
        for (int i = 0; i <= N; i++) { float t = (float)i / N; var d = Dir(i); col[i] = new List<Vector3>();
          foreach (var (e, dd) in pares) { float r = Mathf.Lerp(e.r, dd.r, t), y = Mathf.Lerp(e.y, dd.y, t); var p = O + d * r; p.y = y; if (r < 1e-5f) { p = centro; p.y = y; }
            col[i].Add(p); } }
        var vc = new Dictionary<(int, int, int), int>();
        int VX(int i, int k, bool saida) { if (vc.TryGetValue((i, k, saida ? 1 : 0), out int j)) return j; float t = (float)i / N; var p = col[i][k];
          var n2 = saida ? Vector2.Lerp(pares[k].e.nOut, pares[k].d.nOut, t) : Vector2.Lerp(pares[k].e.nIn, pares[k].d.nIn, t);
          Vector2 u = sub == 0 ? new Vector2(p.x / 6, p.z / 6) : new Vector2(p.x / 2, p.z / 2);
          j = Novo(p, u, Vector2.zero, Dir(i).normalized * n2.x + Vector3.up * n2.y); vc[(i, k, saida ? 1 : 0)] = j; return j; }
        // faces entre estações
        for (int i = 0; i < N; i++) for (int k = 0; k + 1 < pares.Count; k++) {
          int a0 = VX(i, k, true), a1 = VX(i, k+1, false), b0 = VX(i+1, k, true), b1 = VX(i+1, k+1, false);
          float t = (i + 0.5f) / N; var nAlvo2 = Vector2.Lerp(nE, nD, t); var dm = Dir(i).normalized * 0.5f + Dir(i + 1).normalized * 0.5f; var alvo = nr[a0] + nr[a1] + nr[b0] + nr[b1];
          foreach (var tri in new[]{ new[]{ a0, b0, b1 }, new[]{ a0, b1, a1 } }) { var A = w[tri[0]]; var B = w[tri[1]]; var C = w[tri[2]]; var n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-12f) continue;
            if (Vector3.Dot(n, alvo) < 0) { (tri[1], tri[2]) = (tri[2], tri[1]); inv++; } subs[sub].AddRange(tri); novos++; } } 
        estacoes[0] = estacoes[0] ?? new List<List<Vector3>>(); estacoes[0].Add(col[0]); estacoes[N] = estacoes[N] ?? new List<List<Vector3>>(); estacoes[N].Add(col[N]); }
      // 4) desencontro nas emendas: cada vértice da seção do trecho reto (lado esquerdo e direito) contra o vértice mais perto da 1ª/última estação
      foreach (var (lado, idx) in new[]{ (Le, 0), (Ld, N) }) { var ests = estacoes[idx].SelectMany(x => x).ToList();
        foreach (var p in lado) { var pw = O + (idx == 0 ? -Wd : Wd) * p.r; pw.y = p.y; if (p.r < 1e-5f) continue; float dmin = ests.Min(q => (q - pw).magnitude); erro = Mathf.Max(erro, dmin); } }
      res += $"LOD{L}: podados {podados}, recortados {recort}, tirados {tir}, seção {secao.Count} segmentos, materiais {seq(Re)}, larg. esq {Le.Max(x => x.r):F3} m / dir {Ld.Max(x => x.r):F3} m, faces novas {novos}, desencontro máx {erro * 1000f:F2} mm, normais trocadas de sentido {inv}; ";
      if (ap) { m.SetVertices(v); m.SetUVs(0, uv); if (temUv2) m.SetUVs(1, uv2); for (int k = 0; k < subs.Count; k++) m.SetTriangles(subs[k], k); m.SetNormals(nr.Select(n => I.MultiplyVector(n).normalized).ToList()); m.RecalculateBounds(); m.RecalculateTangents(); EditorUtility.SetDirty(m); } }
    if (ap) AssetDatabase.SaveAssets(); return res; } }

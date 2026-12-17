/* Pedido 11/12 item 9 (CORRETOR, 12/12 de madrugada, depois do Play das 03:1x). Entalhes na curva da guia da img07, medidos (c_raio, c_quem, c_contorno, c_planta_guias, c_vaos):
   a guia da esquina é feita de pedaços da guia velha (MalhaViaria/Calcadas, sub 4, topo 0,16) e da guia de cada Calcada_quadra_* (Meio_fio, topo 0,15).
   Entalhe 1 (281,2;472,2): a guia velha acaba em (280,88;472,03) e a guia lisa da quadra só recomeça em (281,31;472,26), com pedaços tortos no meio.
   Entalhe 2 (277,3;471,4): vão de 0,79 m na guia velha (277,51–278,30) onde o contorno da quadra recua 17 cm.
   Regra única (só na esquina da img07: x 262–292, z 462–492), sobre as quadras de antes de cen_item9_pontinhos (cópias antes_pontinhos):
   1) DUPLICATA: sai a parede da guia da quadra que a guia velha cobre de fato (as 2 pontas da aresta de cima projetam DENTRO de um segmento da guia velha
      e ficam de 15 cm atrás a 8 cm à frente dela); o topo da quadra que passa à frente da guia velha é recortado no plano dela.
   2) VÃO: cada ponta da guia velha liga-se à ponta da guia velha em frente (< 2 m) ou ao 1º ponto da guia lisa da quadra adiante (< 0,8 m, aresta seguinte
      ≥ 15 cm, ângulos < 35°): nova parede da guia (Meio_fio da velha, do pé ao topo) numa curva de Hermite com as tangentes das duas pontas + faixa de topo
      de 0,25 m para dentro (cobre o recuo). Saem as faces da guia da quadra no vão que ficam na frente da curva nova (lascas).
   ARG = ANALISAR | APLICAR | DUPLICATAS (2ª passada, depois de APLICAR: só a regra 1, com as paredes novas e até 25 cm à frente,
   para os pedaços da guia da quadra que avançam na rua fora dos vãos) | ACABAMENTO (3ª passada, 12/12: faixa de topo a 0,152 em toda a borda e
   paredes da guia escondidas sob o topo tiradas, ver o bloco ACABAMENTO; ACABAMENTO_ANALISAR só conta) */
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static bool Caixa(Vector3 p) => p.x > 262 && p.x < 292 && p.z > 462 && p.z < 492;
  static Vector2 H(Vector3 p) => new Vector2(p.x, p.z);
  class Mal { public Transform t; public Mesh m; public Matrix4x4 W, I; public List<Vector3> v, w, nr; public List<Vector2> uv; public List<List<int>> subs; public string[] mats; public bool mudou; }
  static Mal Ler(Transform t) { var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; var x = new Mal{ t = t, m = m, W = t.localToWorldMatrix, I = t.worldToLocalMatrix };
    x.v = m.vertices.ToList(); x.w = x.v.Select(p => x.W.MultiplyPoint3x4(p)).ToList(); x.nr = m.normals.ToList(); x.uv = m.uv.ToList(); x.subs = Enumerable.Range(0, m.subMeshCount).Select(s => m.GetTriangles(s).ToList()).ToList();
    x.mats = mr.sharedMaterials.Select(z => z ? z.name : "").ToArray(); return x; }
  static int Novo(Mal x, Vector3 pw, Vector3 nw, Vector2 u) { x.v.Add(x.I.MultiplyPoint3x4(pw)); x.w.Add(pw); if (x.nr.Count > 0) x.nr.Add(x.I.MultiplyVector(nw).normalized); if (x.uv.Count > 0) x.uv.Add(u); return x.v.Count - 1; }
  public static string Run() { bool dup = "@ARG@".EndsWith("DUPLICATAS"); bool ap = "@ARG@" == "APLICAR" || "@ARG@" == "DUPLICATAS";   /* ANALISAR_DUPLICATAS = só conta */ float FR = dup ? 0.25f : 0.08f; string r = "";
    var V = Ler(GameObject.Find("MalhaViaria/Calcadas").transform);
    if (V.m.uv2 != null && V.m.uv2.Length > 0 || V.m.colors.Length > 0) return "malha velha com uv2/cores: não previsto";
    var Q = new List<Mal>(); foreach (Transform t in GameObject.Find("ReeloCityBairros/Bairro_Centro").transform) if (t.name.StartsWith("Calcada_quadra_") && t.GetComponent<MeshFilter>()) { var q = Ler(t); if (q.m.uv2.Length > 0 || q.m.colors.Length > 0) return $"{t.name} com uv2/cores: não previsto"; Q.Add(q); }
    if ("@ARG@".StartsWith("ACABAMENTO")) {   /* 3ª passada (12/12, pontinhos no Play das 03:55, medidos com c_ponto): ACABAMENTO grava, ACABAMENTO_ANALISAR só conta */
      bool apA = "@ARG@" == "ACABAMENTO"; const float YF = 0.152f; var todas = Q.Append(V).ToList(); int nFaixa = 0, nSub = 0, nViz = 0, nOcultas = 0;
      /* (a) FAIXA DE TOPO da regra 2: a borda saía na altura do topo da guia velha (0,150), no MESMO plano do topo da quadra (0,150) por baixo
         dela: os dois brigavam na tela (pontinhos). Todo vértice da faixa (triângulo de topo com vértice em 0,152) sobe para 0,152, e o topo da parede
         nova no mesmo ponto sobe junto (sem fresta entre a parede e a faixa); vértice de topo da quadra não sobe. */
      var subidos = new List<Vector3>();
      foreach (var x in todas) for (int s = 0; s < x.subs.Count; s++) { if (x == V && s > 3 && s != 4) continue; var tr = x.subs[s]; var vs = new HashSet<int>();
        for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ x.w[tr[i]], x.w[tr[i+1]], x.w[tr[i+2]] }; if (!Caixa((P[0] + P[1] + P[2]) / 3f)) continue; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]);
          if (n.sqrMagnitude < 1e-12f || n.normalized.y < 0.9f || !P.Any(p => Mathf.Abs(p.y - YF) < 2e-4f)) continue; nFaixa++; vs.Add(tr[i]); vs.Add(tr[i+1]); vs.Add(tr[i+2]); }
        foreach (var j in vs) if (x.w[j].y < YF - 1e-4f && x.w[j].y > 0.1f) { subidos.Add(x.w[j]); var p = x.w[j]; p.y = YF; x.w[j] = p; x.v[j] = x.I.MultiplyPoint3x4(p); x.mudou = true; nSub++; } }
      foreach (var x in todas) { var deTopo = new HashSet<int>();   /* só sobe vértice que é SÓ de parede: o topo da quadra no mesmo ponto fica em 0,150 (subir o topo junto recriava o mesmo plano na borda) */
        for (int s = 0; s < x.subs.Count; s++) { var tr = x.subs[s]; for (int i = 0; i < tr.Count; i += 3) { var n = Vector3.Cross(x.w[tr[i+1]] - x.w[tr[i]], x.w[tr[i+2]] - x.w[tr[i]]); if (n.sqrMagnitude > 1e-12f && Mathf.Abs(n.normalized.y) > 0.3f) { deTopo.Add(tr[i]); deTopo.Add(tr[i+1]); deTopo.Add(tr[i+2]); } } }
      for (int j = 0; j < x.w.Count; j++) { var p = x.w[j]; if (deTopo.Contains(j) || !Caixa(p) || p.y < 0.1f || p.y >= YF - 1e-4f) continue;
        foreach (var s0 in subidos) if ((H(s0) - H(p)).sqrMagnitude < 1e-6f && Mathf.Abs(s0.y - p.y) < 1e-3f) { p.y = YF; x.w[j] = p; x.v[j] = x.I.MultiplyPoint3x4(p); x.mudou = true; nViz++; break; } } }
      /* (b) PAREDE ESCONDIDA: face de parede da guia (velha sub 4 ou Meio_fio da quadra) cuja FRENTE fica embaixo de um topo de calçada (a 3 cm da face,
         nos 3 pontos da aresta dos 2 vértices mais altos, topo de calçada (≤ 0,20) na altura da aresta ou acima): a aresta de cima dela fica no plano do topo e briga com ele. Sai. */
      var topos = new List<(Vector2 a, Vector2 b, Vector2 c, float y)>();
      bool Encosta(Vector3[] P) => P.Max(p => p.x) > 262 && P.Min(p => p.x) < 292 && P.Max(p => p.z) > 462 && P.Min(p => p.z) < 492;   /* face que encosta na caixa da esquina */
      var preenche = new List<Mal>(); foreach (Transform t in GameObject.Find("ReeloCityBairros/Bairro_Centro").transform) if (t.name.StartsWith("Calcada_q") && t.name.Contains("preenche") && t.GetComponent<MeshFilter>()) preenche.Add(Ler(t));   /* topos de preenchimento: só leitura */
      foreach (var x in todas.Concat(preenche)) for (int s = 0; s < x.subs.Count; s++) { var tr = x.subs[s];
        for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ x.w[tr[i]], x.w[tr[i+1]], x.w[tr[i+2]] }; if (!Encosta(P)) continue; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]);
          if (n.sqrMagnitude < 1e-12f || n.normalized.y < 0.9f || P.Min(p => p.y) < 0.1f) continue; topos.Add((H(P[0]), H(P[1]), H(P[2]), P.Max(p => p.y))); } }
      bool Em(Vector2 p, Vector2 a, Vector2 b, Vector2 c) { float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y); return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)); }
      foreach (var x in todas) for (int s = 0; s < x.subs.Count; s++) { bool guia = x == V ? s == 4 : (s < x.mats.Length && x.mats[s].StartsWith("Meio_fio")); if (!guia) continue; var tr = x.subs[s]; var fica = new List<int>();
        for (int i = 0; i < tr.Count; i += 3) { int[] f = { tr[i], tr[i+1], tr[i+2] }; var P = f.Select(j => x.w[j]).ToArray(); var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]);
          if (!Encosta(P) || n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > 0.3f) { fica.AddRange(f); continue; }
          var nh = new Vector2(n.x, n.z).normalized; var alto = P.OrderByDescending(p => p.y).Take(2).ToArray(); if (alto[0].y < 0.1f) { fica.AddRange(f); continue; }   /* aresta dos 2 vértices mais altos (o triângulo de baixo do quadrado da parede tem só 1 no alto) */
          var e0 = alto[0]; var e1 = alto[1]; bool oculta = true;
          foreach (var t in new[]{ 0.2f, 0.5f, 0.8f }) { var e = Vector3.Lerp(e0, e1, t); var pp = H(e) + nh * 0.03f; if (!topos.Any(tp => tp.y >= e.y - 0.004f && tp.y <= 0.2f && Em(pp, tp.a, tp.b, tp.c))) { oculta = false; break; } }
          if (oculta) { nOcultas++; x.mudou = true; continue; } fica.AddRange(f); }
        x.subs[s] = fica; }
      string ra = $"ACABAMENTO: (a) triângulos de faixa {nFaixa}, vértices da faixa subidos para 0,152: {nSub}, vértices de parede/topo no mesmo ponto subidos: {nViz}; (b) faces de parede escondidas sob topo tiradas: {nOcultas}";
      if (apA) { foreach (var x in todas) { if (!x.mudou || !AssetDatabase.Contains(x.m)) continue; var m = x.m; m.SetVertices(x.v); if (x.nr.Count > 0) m.SetNormals(x.nr); if (x.uv.Count > 0) m.SetUVs(0, x.uv); for (int s = 0; s < x.subs.Count; s++) m.SetTriangles(x.subs[s], s); m.RecalculateBounds(); EditorUtility.SetDirty(m); ra += $" | gravado {x.t.name}"; }
        AssetDatabase.SaveAssets(); }
      return ra; }
    // --- guia velha: segmentos de cima das paredes (com a normal para a rua) e o pé
    var segV = new List<(Vector3 a, Vector3 b, Vector3 n)>(); var tv = V.subs[4];
    for (int i = 0; i < tv.Count; i += 3) { var P = new[]{ V.w[tv[i]], V.w[tv[i+1]], V.w[tv[i+2]] }; if (!Caixa((P[0] + P[1] + P[2]) / 3f)) continue; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue;
      for (int e = 0; e < 3; e++) { var a = P[e]; var b = P[(e + 1) % 3]; if (a.y > 0.1f && b.y > 0.1f && (H(a) - H(b)).magnitude > 1e-3f) segV.Add((a, b, new Vector3(n.x, 0, n.z).normalized)); } }
    /* normal de cada segmento orientada para a RUA medindo (raio vertical a 20 cm de cada lado: calçada y ≈ 0,15, rua ≈ 0,02); sem diferença, fica a do desenho */
    { float AltV(Vector3 p) => Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, out var hh, 10f) ? hh.point.y : -9f; int vir = 0;
      for (int i = 0; i < segV.Count; i++) { var sg = segV[i]; var mid = (sg.a + sg.b) / 2f; float hf = AltV(mid + sg.n * 0.2f), ht = AltV(mid - sg.n * 0.2f); if (hf > ht + 0.05f) { segV[i] = (sg.a, sg.b, -sg.n); vir++; } }
      r += $"normais da guia velha viradas para a rua: {vir} de {segV.Count} | "; }
    float peV = 9; for (int i = 0; i < tv.Count; i++) if (Caixa(V.w[tv[i]])) peV = Mathf.Min(peV, V.w[tv[i]].y);
    // 1) duplicatas da guia das quadras + abas do topo
    int tiradas = 0, recort = 0, inteiros = 0;
    float Fren(Vector3 p, (Vector3 a, Vector3 b, Vector3 n) s) => Vector3.Dot(p - s.a, s.n);
    bool Dentro(Vector3 p, (Vector3 a, Vector3 b, Vector3 n) s, float tol) { var ab = H(s.b) - H(s.a); float t = Vector2.Dot(H(p) - H(s.a), ab) / ab.sqrMagnitude; float l = ab.magnitude; return t > -tol / l && t < 1 + tol / l && Mathf.Abs(Fren(p, s)) < 0.3f; }
    foreach (var q in Q) for (int s = 0; s < q.subs.Count; s++) { if (s >= q.mats.Length || !q.mats[s].StartsWith("Meio_fio")) continue; var tr = q.subs[s]; var fica = new List<int>();
      for (int i = 0; i < tr.Count; i += 3) { int[] f = { tr[i], tr[i+1], tr[i+2] }; var P = f.Select(j => q.w[j]).ToArray(); var c = (P[0] + P[1] + P[2]) / 3f; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]);
        if (!Caixa(c) || n.sqrMagnitude < 1e-12f) { fica.AddRange(f); continue; } n.Normalize();
        if (Mathf.Abs(n.y) < 0.3f) { /* parede: coberta se as pontas de cima (ou, sem aresta alta, todas) projetam dentro de um segmento da velha, de 15 cm atrás a 8 cm à frente */
          var alto = P.Where(p => p.y > 0.1f).ToArray(); if (alto.Length == 0) alto = P;
          bool cob = alto.All(p => segV.Any(sg => Dentro(p, sg, 0.01f) && Fren(p, sg) > -0.15f && Fren(p, sg) < FR));
          if (cob) { tiradas++; continue; } fica.AddRange(f); continue; }
        if (n.y > 0.9f) { /* topo: recorta no plano da velha mais próxima onde passa à frente 3 mm–8 cm */
          var sg = segV.Where(z => Dentro(c, z, 0.05f)).OrderBy(z => Mathf.Abs(Fren(c, z))).FirstOrDefault();
          if (sg.n != Vector3.zero) { var dd = P.Select(p => Fren(p, sg)).ToArray(); if (dd.Min() >= -1e-4f && dd.Max() > 0.003f && dd.Max() < FR) { inteiros++; continue; }   /* topo todo na frente da guia: sai */
            if (dd.Max() > 0.003f && dd.Max() < FR && dd.Min() < -1e-4f) { recort++; var poly = new List<int>();
            for (int e = 0; e < 3; e++) { int ia = f[e], ib = f[(e + 1) % 3]; float da = dd[e], db = dd[(e + 1) % 3]; if (da <= 0) poly.Add(ia); if ((da <= 0) != (db <= 0)) { float tt = da / (da - db); poly.Add(Novo(q, Vector3.Lerp(q.w[ia], q.w[ib], tt), Vector3.up, q.uv.Count > 0 ? Vector2.Lerp(q.uv[ia], q.uv[ib], tt) : Vector2.zero)); } }
            for (int k = 1; k + 1 < poly.Count; k++) fica.AddRange(new[]{ poly[0], poly[k], poly[k+1] }); continue; } } }
        fica.AddRange(f); }
      if (fica.Count != tr.Count || q.v.Count != q.m.vertexCount) q.mudou = true; q.subs[s] = fica; }
    r += $"1) paredes de quadra cobertas pela guia velha tiradas: {tiradas}; topos recortados: {recort}; topos todos na frente tirados: {inteiros} | ";
    // --- pontas da guia velha
    var pts = new List<Vector3>(); int Id(Vector3 p) { for (int i = 0; i < pts.Count; i++) if ((H(pts[i]) - H(p)).sqrMagnitude < 4e-4f) return i; pts.Add(p); return pts.Count - 1; }
    var adj = new Dictionary<int, List<(int o, Vector3 n)>>(); foreach (var sg in segV) { int a = Id(sg.a), b = Id(sg.b); if (a == b) continue; foreach (var (x, y) in new[]{ (a, b), (b, a) }) { if (!adj.ContainsKey(x)) adj[x] = new List<(int, Vector3)>(); if (!adj[x].Any(z => z.o == y)) adj[x].Add((y, sg.n)); } }
    var pontas = adj.Where(kv => kv.Value.Count == 1).Select(kv => kv.Key).ToList();
    Vector3 Fora(int p) { var d = pts[p] - pts[adj[p][0].o]; d.y = 0; return d.normalized; }
    // guia lisa das quadras: arestas de cima das paredes que ficaram
    var segQ = new List<(Vector3 a, Vector3 b)>(); foreach (var q in Q) for (int s = 0; s < q.subs.Count; s++) { if (s >= q.mats.Length || !q.mats[s].StartsWith("Meio_fio")) continue; var tr = q.subs[s];
      for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ q.w[tr[i]], q.w[tr[i+1]], q.w[tr[i+2]] }; if (!Caixa((P[0] + P[1] + P[2]) / 3f)) continue; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > 0.3f) continue;
        for (int e = 0; e < 3; e++) { var a = P[e]; var b = P[(e + 1) % 3]; if (a.y > 0.1f && b.y > 0.1f && (H(a) - H(b)).magnitude > 1e-3f) segQ.Add((a, b)); } } }
    if (dup) pontas.Clear();   /* 2ª passada: sem preencher vãos */
    var pares = new List<(Vector3 A, Vector3 tA, Vector3 nA, Vector3 B, Vector3 tB, string tipo)>(); var usado = new HashSet<int>();
    foreach (var a in pontas) { if (usado.Contains(a)) continue; var A = pts[a]; var dA = Fora(a); var nA = adj[a][0].n;
      int mb = -1; float md = 2f; foreach (var b in pontas) { if (b == a || usado.Contains(b)) continue; var ab = pts[b] - A; ab.y = 0; float d = ab.magnitude; if (d < 0.01f || d >= md) continue; if (Vector3.Angle(dA, ab) < 35f && Vector3.Angle(Fora(b), -ab) < 35f) { mb = b; md = d; } }
      if (mb >= 0) { usado.Add(a); usado.Add(mb); pares.Add((A, dA, nA, pts[mb], -Fora(mb), "velha")); continue; }
      (Vector3 B, Vector3 t)? melhor = null; float mq = 0.8f;
      foreach (var sg in segQ) foreach (var (p0, p1) in new[]{ (sg.a, sg.b), (sg.b, sg.a) }) { var ab = p0 - A; ab.y = 0; float d = ab.magnitude; if (d < 0.1f || d >= mq) continue; var dir = p1 - p0; dir.y = 0; if (dir.magnitude < 0.15f) continue;
        if (Vector3.Angle(dA, ab) < 35f && Vector3.Angle(dA, dir) < 35f && Vector3.Angle(ab, dir) < 35f) { melhor = (p0, dir.normalized); mq = d; } }
      if (melhor.HasValue) { usado.Add(a); pares.Add((A, dA, nA, melhor.Value.B, melhor.Value.t, "quadra")); } }
    // 2) preenche cada vão
    /* topo da calçada mais perto da ponta (face de cima, y > 0,1): na velha (sub 0–3) ou numa quadra (qualquer submalha) */
    (Mal X, int sub) TopoPerto(Vector3 P0) { Mal bx = null; int bs = -1; float md = 1.5f;
      foreach (var x in Q.Append(V)) for (int s = 0; s < x.subs.Count; s++) { if (x == V && s > 3) continue;   /* na quadra vale também o topo da guia (Meio_fio, n.y = 1) */ var tr = x.subs[s];
        for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ x.w[tr[i]], x.w[tr[i+1]], x.w[tr[i+2]] }; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (n.sqrMagnitude < 1e-12f || n.normalized.y < 0.9f || P[0].y < 0.1f) continue;
          float d = P.Min(p => (H(p) - H(P0)).magnitude); if (d < md) { md = d; bx = x; bs = s; } } }
      return (bx, bs); }
    int faces = 0, lascas = 0, topoFora = 0;
    foreach (var (A, tA, nA, B, tB, tipo) in pares) { float L = (H(B) - H(A)).magnitude; int M = Mathf.Max(4, Mathf.CeilToInt(L / 0.08f));
      var cur = new List<Vector3>(); var tg = new List<Vector3>();
      for (int i = 0; i <= M; i++) { float s = (float)i / M, s2 = s * s, s3 = s2 * s; var p = (2*s3 - 3*s2 + 1) * A + (s3 - 2*s2 + s) * L * tA + (-2*s3 + 3*s2) * B + (s3 - s2) * L * tB; p.y = Mathf.Lerp(A.y, B.y, s); cur.Add(p);
        var d = (6*s2 - 6*s) * A + (3*s2 - 4*s + 1) * L * tA + (-6*s2 + 6*s) * B + (3*s2 - 2*s) * L * tB; d.y = 0; tg.Add(d.normalized); }
      /* lado da rua MEDIDO: raio vertical a 20 cm de cada lado do meio da curva (calçada y ≈ 0,15; rua ≈ 0,02) */
      float Alt(Vector3 p) => Physics.Raycast(new Vector3(p.x, 5f, p.z), Vector3.down, out var hh, 10f) ? hh.point.y : -9f;
      int km = M / 2; var pm = new Vector3(-tg[km].z, 0, tg[km].x); float hA = Alt(cur[km] + pm * 0.2f), hB = Alt(cur[km] - pm * 0.2f);
      if (Mathf.Abs(hA - hB) < 0.05f) { r += $"vão ({A.x:F2};{A.z:F2}) sem lado da rua claro (y {hA:F3} / {hB:F3}) — não preenchido; "; continue; }
      float sinal = hA < hB ? 1f : -1f;   /* pm aponta para a rua se ali é mais baixo */
      Vector3 Rua(int i) { var pp = new Vector3(-tg[i].z, 0, tg[i].x); return pp * sinal; }
      // lascas da quadra no vão: faces da guia da quadra com o centro perto da curva nova (< 30 cm), dentro do vão, e na frente dela (ou a menos de 2 cm atrás)
      foreach (var q in Q) for (int s = 0; s < q.subs.Count; s++) { bool eGuia = s < q.mats.Length && q.mats[s].StartsWith("Meio_fio"); var tr = q.subs[s]; var fica = new List<int>();
        for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ q.w[tr[i]], q.w[tr[i+1]], q.w[tr[i+2]] }; var c = (P[0] + P[1] + P[2]) / 3f; var ab = H(B) - H(A); float t = Vector2.Dot(H(c) - H(A), ab) / ab.sqrMagnitude;
          bool sai = false; if (eGuia && t > 0.001f && t < 0.999f) { int k = Enumerable.Range(0, cur.Count).OrderBy(j => (H(cur[j]) - H(c)).sqrMagnitude).First(); float dist = (H(cur[k]) - H(c)).magnitude; float fr = P.Max(p => Vector3.Dot(p - cur[k], Rua(k)));
            var fn = Vector3.Cross(P[1] - P[0], P[2] - P[0]).normalized; bool parede = Mathf.Abs(fn.y) < 0.3f;
            bool coberta = P.All(p => Enumerable.Range(0, cur.Count).Min(j => (H(cur[j]) - H(p)).magnitude) < 0.24f);   /* topo só se a faixa nova cobre a face toda */
            if (dist < 0.3f && fr > -0.02f && (parede || coberta)) sai = true; }
          if (sai) { lascas++; q.mudou = true; continue; }
          /* topo da quadra no vão que passa da curva nova para a rua: recortado no plano tangente da curva (sai o que fica todo na frente) */
          { var fn2 = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (t > -0.05f && t < 1.05f && fn2.sqrMagnitude > 1e-12f && fn2.normalized.y > 0.9f) { int k2 = Enumerable.Range(0, cur.Count).OrderBy(j => (H(cur[j]) - H(c)).sqrMagnitude).First();
              if ((H(cur[k2]) - H(c)).magnitude < 0.4f) { int[] f3 = { tr[i], tr[i+1], tr[i+2] }; var dd = P.Select(p => Vector3.Dot(p - cur[k2], Rua(k2))).ToArray();
                if (dd.Min() > -1e-4f && dd.Max() > 0.003f) { topoFora++; q.mudou = true; continue; }
                if (dd.Max() > 0.003f) { topoFora++; q.mudou = true; var poly = new List<int>();
                  for (int e = 0; e < 3; e++) { int ia = f3[e], ib = f3[(e + 1) % 3]; float da = dd[e], db = dd[(e + 1) % 3]; if (da <= 0) poly.Add(ia); if ((da <= 0) != (db <= 0)) { float tt = da / (da - db); poly.Add(Novo(q, Vector3.Lerp(q.w[ia], q.w[ib], tt), Vector3.up, q.uv.Count > 0 ? Vector2.Lerp(q.uv[ia], q.uv[ib], tt) : Vector2.zero)); } }
                  for (int k = 1; k + 1 < poly.Count; k++) { fica.Add(poly[0]); fica.Add(poly[k]); fica.Add(poly[k+1]); } continue; } } } }
          fica.Add(tr[i]); fica.Add(tr[i+1]); fica.Add(tr[i+2]); }
        q.subs[s] = fica; }
      float pe = peV; float acc = 0;
      var (X, subTopo) = TopoPerto(A); if (X == null) { r += $"vão ({A.x:F2};{A.z:F2}) sem topo de calçada perto — não preenchido; "; continue; }
      var top = new List<int>(); var bot = new List<int>(); var dentroT = new List<int>(); var bordaT = new List<int>();
      for (int i = 0; i <= M; i++) { if (i > 0) acc += (H(cur[i]) - H(cur[i-1])).magnitude; var n = Rua(i); var p = cur[i];
        top.Add(Novo(V, p, n, new Vector2(acc / 2f, p.y))); bot.Add(Novo(V, new Vector3(p.x, pe, p.z), n, new Vector2(acc / 2f, pe)));
        bordaT.Add(Novo(X, p, Vector3.up, new Vector2(p.x / 2f, p.z / 2f))); var pi = p - n * 0.25f; pi.y = 0.152f; dentroT.Add(Novo(X, pi, Vector3.up, new Vector2(pi.x / 2f, pi.z / 2f))); }
      for (int i = 0; i < M; i++) { var n = Rua(i);
        foreach (var tri in new[]{ new[]{ top[i], bot[i], bot[i+1] }, new[]{ top[i], bot[i+1], top[i+1] } }) { var fn = Vector3.Cross(V.w[tri[1]] - V.w[tri[0]], V.w[tri[2]] - V.w[tri[0]]); if (Vector3.Dot(fn, n) < 0) (tri[1], tri[2]) = (tri[2], tri[1]); V.subs[4].AddRange(tri); faces++; }
        foreach (var tri in new[]{ new[]{ bordaT[i], dentroT[i], dentroT[i+1] }, new[]{ bordaT[i], dentroT[i+1], bordaT[i+1] } }) { var fn = Vector3.Cross(X.w[tri[1]] - X.w[tri[0]], X.w[tri[2]] - X.w[tri[0]]); if (fn.y < 0) (tri[1], tri[2]) = (tri[2], tri[1]); X.subs[subTopo].AddRange(tri); faces++; } }
      V.mudou = true; X.mudou = true; r += $"vão {tipo} ({A.x:F2};{A.z:F2})→({B.x:F2};{B.z:F2}) {L:F2} m, {M} trechos, topo em {X.t.name}/{X.mats[subTopo]}; "; }
    r += $"| 2) vãos {pares.Count}, faces novas {faces}, lascas da quadra tiradas {lascas}, topos da quadra recortados na curva nova {topoFora}";
    if (ap) { foreach (var x in Q.Append(V)) { if (!x.mudou || !AssetDatabase.Contains(x.m)) continue; var m = x.m; if (x.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(x.v); if (x.nr.Count > 0) m.SetNormals(x.nr); if (x.uv.Count > 0) m.SetUVs(0, x.uv); for (int s = 0; s < x.subs.Count; s++) m.SetTriangles(x.subs[s], s); m.RecalculateBounds(); m.RecalculateTangents(); EditorUtility.SetDirty(m); r += $" | gravado {x.t.name}"; }
      AssetDatabase.SaveAssets(); }
    return r; } }

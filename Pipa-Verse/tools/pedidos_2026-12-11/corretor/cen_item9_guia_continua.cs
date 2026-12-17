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
      /* (c) ABA e (d) TOPO DA GUIA (12/12, 2ª reprovação do CQ: calombo na curva sul em (273,4–274,0; 471,8) e retângulo na curva norte em (278,3; 487,5),
         medidos com c_dump.cs + planta.py): o topo da quadra não acompanhava a parede da guia. No sul, o leque de topo da Calcada_quadra_20 passava
         3 cm à frente da parede nova, sem parede embaixo (aba); no norte, parava 1–3 cm antes dela (fresta), e só a faixa encostava (o "retângulo").
         Para TODA parede de guia visível da esquina (lado da rua MEDIDO: sem topo a 12 cm de um lado e com topo do outro):
         (c) topo de calçada que passa à frente da parede entre 3 mm e 10 cm, ao lado dela, é recortado no plano da parede;
         (d) a parede ganha um topo de guia contínuo de 25 cm para dentro, em 0,154 (vértices das pontas unidos, direção média das paredes vizinhas),
             onde ainda não há faixa nem topo de guia mais alto (≥ 0,1515) a 5 cm; o topo da parede no mesmo ponto sobe junto para 0,154. */
      const float YG = 0.154f; string abasOnde = ""; int nAbas = 0, nTampa = 0, nSobeG = 0;
      bool Enc2(Vector3[] P) => P.Max(p => p.x) > 262 && P.Min(p => p.x) < 292 && P.Max(p => p.z) > 462 && P.Min(p => p.z) < 492;
      bool Em2(Vector2 p, Vector2 a, Vector2 b, Vector2 c) { float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y); return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)); }
      var leitura = new List<Mal>(); foreach (Transform t in GameObject.Find("ReeloCityBairros/Bairro_Centro").transform) if (t.name.StartsWith("Calcada_q") && t.name.Contains("preenche") && t.GetComponent<MeshFilter>()) leitura.Add(Ler(t));
      List<(Vector2 a, Vector2 b, Vector2 c, float y)> Topos2() { var l = new List<(Vector2, Vector2, Vector2, float)>();
        foreach (var x in todas.Concat(leitura)) for (int s = 0; s < x.subs.Count; s++) { var tr = x.subs[s];
          for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ x.w[tr[i]], x.w[tr[i+1]], x.w[tr[i+2]] }; if (!Enc2(P)) continue; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]);
            if (n.sqrMagnitude < 1e-12f || n.normalized.y < 0.9f || P.Min(p => p.y) < 0.1f || P.Max(p => p.y) > 0.2f) continue; l.Add((H(P[0]), H(P[1]), H(P[2]), P.Max(p => p.y))); } }
        return l; }
      var T2 = Topos2(); float Alt(Vector2 p) { float mx = -9f; foreach (var tp in T2) if (Em2(p, tp.a, tp.b, tp.c)) mx = Mathf.Max(mx, tp.y); return mx; }
      var ares = new List<(Vector3 a, Vector3 b, Vector2 rua)>(); var chv = new HashSet<string>();
      string Kp(Vector3 p) => Mathf.RoundToInt(p.x * 1000) + "_" + Mathf.RoundToInt(p.z * 1000);
      foreach (var x in todas) for (int s = 0; s < x.subs.Count; s++) { bool guia = x == V ? s == 4 : (s < x.mats.Length && x.mats[s].StartsWith("Meio_fio")); if (!guia) continue; var tr = x.subs[s];
        for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ x.w[tr[i]], x.w[tr[i+1]], x.w[tr[i+2]] }; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (!Enc2(P) || n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > 0.3f) continue;
          var alto = P.OrderByDescending(p => p.y).Take(2).ToArray(); if (alto[1].y < 0.1f || (H(alto[0]) - H(alto[1])).magnitude < 0.005f) continue;
          var ka = Kp(alto[0]); var kb = Kp(alto[1]); if (!chv.Add(string.CompareOrdinal(ka, kb) < 0 ? ka + "|" + kb : kb + "|" + ka)) continue;
          var dir = (H(alto[1]) - H(alto[0])).normalized; var nl = new Vector2(-dir.y, dir.x); var md = (H(alto[0]) + H(alto[1])) / 2f;
          bool c1 = Alt(md + nl * 0.12f) > 0.1f, c2 = Alt(md - nl * 0.12f) > 0.1f; if (c1 == c2) continue; ares.Add((alto[0], alto[1], c1 ? -nl : nl)); } }
      float DistSeg(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-9f)); return (a + ab * t - p).magnitude; }
      float DistMin(Vector2 p) { float m = 9f; foreach (var e in ares) m = Mathf.Min(m, DistSeg(p, H(e.a), H(e.b))); return m; }
      float LadoRua(Vector2 p) { float m = 9f, lado = 0f; foreach (var e in ares) { float d = DistSeg(p, H(e.a), H(e.b)); if (d < m) { m = d; lado = Vector2.Dot(p - H(e.a), e.rua); } } return lado; }
      /* (e) VÃO NA PAREDE DA GUIA (12/12 11:2x, foto perto1 das 11:15: céu aparecendo por um vão de ~24 cm entre (276,86; 471,4) e (277,10; 471,4)):
         ponta solta de parede visível (vértice de cima usado por um só trecho) a 2–40 cm de outra ponta solta, na mesma direção da guia e sem parede no meio,
         ganha um trecho de parede de −0,08 a 0,154 entre as duas, virado para o lado da rua dos vizinhos. O trecho novo entra na lista das paredes visíveis. */
      int nVao = 0, nSolda = 0; var solda = new List<(Vector3 de, Vector3 para)>(); string eOnde = ""; var uso = new Dictionary<string, int>(); foreach (var e in ares) foreach (var k in new[]{ Kp(e.a), Kp(e.b) }) uso[k] = (uso.TryGetValue(k, out var u0) ? u0 : 0) + 1;
      var soltas = new List<(Vector3 p, int w)>(); for (int i = 0; i < ares.Count; i++) { if (uso[Kp(ares[i].a)] == 1) soltas.Add((ares[i].a, i)); if (uso[Kp(ares[i].b)] == 1) soltas.Add((ares[i].b, i)); }
      var usadas = new HashSet<int>(); var novas = new List<(Vector3 a, Vector3 b, Vector2 rua)>();
      for (int i = 0; i < soltas.Count; i++) { if (usadas.Contains(i)) continue; int melhor = -1; float dm = 0.40f;
        for (int j = 0; j < soltas.Count; j++) { if (j == i || usadas.Contains(j) || soltas[j].w == soltas[i].w) continue; var ab = H(soltas[j].p) - H(soltas[i].p); float d = ab.magnitude; if (d < 0.0005f || d >= dm) continue;   /* 12/12 13:5x: também frestas de 0,5 mm a 2 cm entre pedaços (CQ rodada 4) */
          var wi = ares[soltas[i].w]; var di = (H(wi.b) - H(wi.a)).normalized; if (Mathf.Abs(Vector2.Dot(ab / d, di)) < 0.8f) continue;
          var md = (H(soltas[i].p) + H(soltas[j].p)) / 2f; if (DistMin(md) < Mathf.Min(0.02f, d * 0.4f)) continue; melhor = j; dm = d; }
        if (melhor < 0) continue; usadas.Add(i); usadas.Add(melhor);
        if ((H(soltas[melhor].p) - H(soltas[i].p)).magnitude < 0.005f) { solda.Add((soltas[melhor].p, soltas[i].p)); nSolda++; continue; }   /* fresta < 5 mm: as pontas se juntam (os vértices de uma vão para a outra) */
        var pa = soltas[i].p; var pb = soltas[melhor].p; var rua = (ares[soltas[i].w].rua + ares[soltas[melhor].w].rua).normalized;
        var nrm = new Vector3(rua.x, 0, rua.y); var q = new[]{ new Vector3(pa.x, -0.08f, pa.z), new Vector3(pb.x, -0.08f, pb.z), new Vector3(pb.x, YG, pb.z), new Vector3(pa.x, YG, pa.z) };
        var id = q.Select(p => Novo(V, p, nrm, new Vector2((p.x + p.z) / 2f, p.y / 2f))).ToArray();
        foreach (var tri in new[]{ new[]{ id[0], id[1], id[2] }, new[]{ id[0], id[2], id[3] } }) { var fn = Vector3.Cross(V.w[tri[1]] - V.w[tri[0]], V.w[tri[2]] - V.w[tri[0]]); if (Vector3.Dot(fn, nrm) < 0) (tri[1], tri[2]) = (tri[2], tri[1]); V.subs[4].AddRange(tri); }
        novas.Add((new Vector3(pa.x, YG, pa.z), new Vector3(pb.x, YG, pb.z), rua)); nVao++; if (eOnde.Length < 500) eOnde += $" ({pa.x:F4};{pa.z:F4})-({pb.x:F4};{pb.z:F4})"; V.mudou = true; }
      ares.AddRange(novas);
      if (solda.Count > 0) { foreach (var x in todas) for (int j = 0; j < x.w.Count; j++) { var w = x.w[j]; if (!Caixa(w)) continue; foreach (var (de, para) in solda) if (Mathf.Abs(w.x - de.x) < 0.0005f && Mathf.Abs(w.z - de.z) < 0.0005f) { w.x = para.x; w.z = para.z; x.w[j] = w; x.v[j] = x.I.MultiplyPoint3x4(w); x.mudou = true; break; } }
        for (int i = 0; i < ares.Count; i++) { var e = ares[i]; foreach (var (de, para) in solda) { if (Mathf.Abs(e.a.x - de.x) < 0.0005f && Mathf.Abs(e.a.z - de.z) < 0.0005f) e.a = new Vector3(para.x, e.a.y, para.z); if (Mathf.Abs(e.b.x - de.x) < 0.0005f && Mathf.Abs(e.b.z - de.z) < 0.0005f) e.b = new Vector3(para.x, e.b.y, para.z); } ares[i] = e; } }
      /* (c) abas */
      foreach (var x in todas) for (int s = 0; s < x.subs.Count; s++) { var tr = x.subs[s]; var fica = new List<int>(); bool mud = false;
        for (int i = 0; i < tr.Count; i += 3) { int[] f = { tr[i], tr[i+1], tr[i+2] }; var P = f.Select(j => x.w[j]).ToArray(); var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]);
          if (!Enc2(P) || n.sqrMagnitude < 1e-12f || n.normalized.y < 0.9f || P.Min(p => p.y) < 0.1f || P.Max(p => p.y) > 0.153f) { fica.AddRange(f); continue; }   /* só topo de calçada/faixa (≤ 0,152); topo de guia (0,154 e 0,16) não é aba */
          var poly = f.ToList(); bool cortou = false;
          for (int volta = 0, ant = -1; volta < 4 && poly.Count >= 3; volta++) { int cortes = 0;   /* repete até nenhum trecho cortar mais: o corte por um trecho pode deixar ponta passando do vizinho */
          foreach (var e in ares) { var ab = H(e.b) - H(e.a); float L2 = ab.sqrMagnitude; var ea = e.a; var er = e.rua;
            var dd = poly.Select(j => Vector2.Dot(H(x.w[j]) - H(ea), er)).ToArray(); if (dd.Max() <= 0.003f || dd.Max() > 0.25f) continue;   /* 12/12 11:2x: até 25 cm (a aba da Calcada_quadra_21 em (276,8–277,4; 471,4), foto perto1 das 11:15, passa ~16 cm) */
            bool perto = true; for (int k = 0; k < poly.Count; k++) if (dd[k] > 0.003f) { var pk = H(x.w[poly[k]]); float de = DistSeg(pk, H(e.a), H(e.b)); if (de > 0.30f || LadoRua(pk) <= 0.001f) perto = false; } if (!perto) continue;   /* o ponto que passa tem que estar a ≤ 15 cm deste trecho e do lado da rua também do trecho de parede mais perto dele (na curva, o ponto além da ponta de um trecho pode estar dentro pelo trecho vizinho) */   /* a parte cortada fica a ≤ 15 cm deste trecho da parede */
            var np = new List<int>(); for (int k = 0; k < poly.Count; k++) { int ia = poly[k], ib = poly[(k + 1) % poly.Count]; float da = dd[k], db = dd[(k + 1) % poly.Count]; if (da <= 0) np.Add(ia);
              if ((da <= 0) != (db <= 0)) { float tt = da / (da - db); np.Add(Novo(x, Vector3.Lerp(x.w[ia], x.w[ib], tt), Vector3.up, x.uv.Count > 0 ? Vector2.Lerp(x.uv[ia], x.uv[ib], tt) : Vector2.zero)); } }
            if (abasOnde.Length < 900) abasOnde += $" <parede ({e.a.x:F3},{e.a.y:F3},{e.a.z:F3})-({e.b.x:F3},{e.b.y:F3},{e.b.z:F3}) rua ({er.x:F2},{er.y:F2}) dmax {dd.Max():F4}>"; poly = np; cortou = true; cortes++; if (poly.Count < 3) break; }
          if (cortes == 0) break; ant = cortes; }
          if (!cortou) { fica.AddRange(f); continue; } nAbas++; if (abasOnde.Length < 600) abasOnde += $" [{x.t.name} s{s} ({P[0].x:F3},{P[0].y:F3},{P[0].z:F3})({P[1].x:F3},{P[1].z:F3})({P[2].x:F3},{P[2].z:F3}) → {poly.Count}]"; mud = true; for (int k = 1; k + 1 < poly.Count; k++) fica.AddRange(new[]{ poly[0], poly[k], poly[k+1] }); }
        if (mud) { x.subs[s] = fica; x.mudou = true; } }
      /* (d) topo da guia */
      T2 = Topos2(); var usa = ares.Where(e => Alt((H(e.a) + H(e.b)) / 2f - e.rua * 0.05f) < 0.1515f).ToList();
      var dentro = new Dictionary<string, Vector2>(); foreach (var e in usa) foreach (var p in new[]{ e.a, e.b }) { var k = Kp(p); dentro[k] = (dentro.TryGetValue(k, out var d0) ? d0 : Vector2.zero) - e.rua; }
      var vfora = new Dictionary<string, int>(); var vdentro = new Dictionary<string, int>(); var subidosG = new List<Vector3>();
      int Vf(Vector3 p) { var k = Kp(p); if (!vfora.TryGetValue(k, out var j)) { var q = new Vector3(p.x, YG, p.z); j = Novo(V, q, Vector3.up, new Vector2(q.x / 2f, q.z / 2f)); vfora[k] = j; subidosG.Add(p); } return j; }
      int Vd(Vector3 p) { var k = Kp(p); if (!vdentro.TryGetValue(k, out var j)) { var dn = dentro[k].normalized; var q = new Vector3(p.x + dn.x * 0.25f, YG, p.z + dn.y * 0.25f);   /* dn já aponta para dentro (soma de −rua) */ j = Novo(V, q, Vector3.up, new Vector2(q.x / 2f, q.z / 2f)); vdentro[k] = j; } return j; }
      foreach (var e in usa) { int a0 = Vf(e.a), b0 = Vf(e.b), a1 = Vd(e.a), b1 = Vd(e.b);
        foreach (var tri in new[]{ new[]{ a0, b0, b1 }, new[]{ a0, b1, a1 } }) { var fn = Vector3.Cross(V.w[tri[1]] - V.w[tri[0]], V.w[tri[2]] - V.w[tri[0]]); if (fn.y < 0) (tri[1], tri[2]) = (tri[2], tri[1]); V.subs[4].AddRange(tri); }
        nTampa++; V.mudou = true; }
      foreach (var x in todas) { var deTopo2 = new HashSet<int>();
        for (int s = 0; s < x.subs.Count; s++) { var tr = x.subs[s]; for (int i = 0; i < tr.Count; i += 3) { var n = Vector3.Cross(x.w[tr[i+1]] - x.w[tr[i]], x.w[tr[i+2]] - x.w[tr[i]]); if (n.sqrMagnitude > 1e-12f && Mathf.Abs(n.normalized.y) > 0.3f) { deTopo2.Add(tr[i]); deTopo2.Add(tr[i+1]); deTopo2.Add(tr[i+2]); } } }
        for (int j = 0; j < x.w.Count; j++) { var p = x.w[j]; if (deTopo2.Contains(j) || !Caixa(p) || p.y < 0.1f || p.y >= YG - 1e-4f) continue;
          foreach (var s0 in subidosG) if ((H(s0) - H(p)).sqrMagnitude < 1e-6f && Mathf.Abs(s0.y - p.y) < 0.006f) { p.y = YG; x.w[j] = p; x.v[j] = x.I.MultiplyPoint3x4(p); x.mudou = true; nSobeG++; break; } } }
      /* (b) PAREDE ESCONDIDA: face de parede da guia (velha sub 4 ou Meio_fio da quadra) com topo de calçada DOS DOIS LADOS (parede interna; a 3 cm da face,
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
          foreach (var t in new[]{ 0.2f, 0.5f, 0.8f }) { var e = Vector3.Lerp(e0, e1, t); foreach (var sg in new[]{ 1f, -1f }) { var pp = H(e) + nh * 0.03f * sg; if (!topos.Any(tp => tp.y >= e.y - 0.004f && tp.y <= 0.2f && Em(pp, tp.a, tp.b, tp.c))) { oculta = false; break; } } if (!oculta) break; }   /* 12/12 (2ª volta): os DOIS lados cobertos = parede interna (a ordem dos vértices não diz o lado da rua: a guia visível tem faces viradas para dentro) */
          if (oculta) { nOcultas++; x.mudou = true; continue; } fica.AddRange(f); }
        x.subs[s] = fica; }
      /* (f) FACE DE PAREDE VIRADA (depois de (d): a parede subida para 0,154 muda o que cobre o quê) (12/12 11:4x, foto perto1 das 11:41: risco escuro na guia em (277,02–277,51; 471,37), c_raio + c_dump):
         triângulo de parede visível da guia (a ≤ 3 cm de um trecho da lista) com a frente para a calçada em vez da rua. Se outro triângulo de parede
         virado para a rua já cobre o mesmo ponto (no mesmo plano, a ≤ 1 cm), ele é duplicado e sai; senão, a ordem dos vértices é invertida. */
      int nVira = 0, nDup = 0;
      bool Dentro3(Vector3 p, Vector3 a, Vector3 b, Vector3 c) { var v0 = b - a; var v1 = c - a; var v2 = p - a; float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d11 = Vector3.Dot(v1, v1), d20 = Vector3.Dot(v2, v0), d21 = Vector3.Dot(v2, v1); float den = d00 * d11 - d01 * d01; if (Mathf.Abs(den) < 1e-12f) return false; float bv = (d11 * d20 - d01 * d21) / den, bw = (d00 * d21 - d01 * d20) / den; return bv >= -0.01f && bw >= -0.01f && bv + bw <= 1.01f; }
      var certas = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n)>(); var viradas = new List<(Mal x, int s, int i)>();
      foreach (var x in todas) for (int s = 0; s < x.subs.Count; s++) { bool guia = x == V ? s == 4 : (s < x.mats.Length && x.mats[s].StartsWith("Meio_fio")); if (!guia) continue; var tr = x.subs[s];
        for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ x.w[tr[i]], x.w[tr[i+1]], x.w[tr[i+2]] }; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (!Enc2(P) || n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > 0.3f) continue;
          var cg = H((P[0] + P[1] + P[2]) / 3f); float m = 9f; Vector2 rua = Vector2.zero; foreach (var e in ares) { float d = DistSeg(cg, H(e.a), H(e.b)); if (d < m) { m = d; rua = e.rua; } } if (m > 0.03f) continue;
          float lado = Vector2.Dot(new Vector2(n.x, n.z).normalized, rua); if (lado > 0.5f) certas.Add((P[0], P[1], P[2], n.normalized)); else if (lado < -0.5f) viradas.Add((x, s, i)); } }
      foreach (var g in viradas.GroupBy(v => (v.x, v.s))) { var x = g.Key.x; var tr = x.subs[g.Key.s]; var tira = new HashSet<int>();
        foreach (var v in g) { var P = new[]{ x.w[tr[v.i]], x.w[tr[v.i+1]], x.w[tr[v.i+2]] }; var cc = (P[0] + P[1] + P[2]) / 3f;
          if (certas.Any(w => Mathf.Abs(Vector3.Dot(cc - w.a, w.n)) < 0.01f && Dentro3(cc - w.n * Vector3.Dot(cc - w.a, w.n), w.a, w.b, w.c))) { tira.Add(v.i); nDup++; }
          else { var nf = -Vector3.Cross(P[1] - P[0], P[2] - P[0]).normalized; int[] nv = new int[3]; for (int k = 0; k < 3; k++) { int j = tr[v.i+k]; nv[k] = Novo(x, x.w[j], nf, x.uv.Count > 0 ? x.uv[j] : Vector2.zero); } tr[v.i] = nv[0]; tr[v.i+1] = nv[2]; tr[v.i+2] = nv[1]; nVira++; }   /* vértices próprios com a normal para a rua (os antigos podem ser de outras faces) */ x.mudou = true; }
        if (tira.Count > 0) { var fica = new List<int>(); for (int i = 0; i < tr.Count; i += 3) if (!tira.Contains(i)) { fica.Add(tr[i]); fica.Add(tr[i+1]); fica.Add(tr[i+2]); } x.subs[g.Key.s] = fica; } }
      /* (g) TRECHO DE PAREDE INCOMPLETO (12/12 13:0x, CQ 3ª rodada, foto z2c: cunha de asfalto na guia da curva norte em (281,16–281,31; 486,6), onde da
         parede da Calcada_quadra_21 só ficou o triângulo de cima): para cada trecho de parede visível da lista, 9 pontos da face (3 ao longo × 3 de altura)
         têm que estar cobertos por um triângulo de parede virado para a rua. Se algum não estiver, os triângulos de parede da guia em cima desse trecho saem
         e entra um quadrado inteiro de −0,08 até o topo, virado para a rua. */
      int nTrecho = 0; string gOnde = ""; var certas2 = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n)>();
      foreach (var x in todas) for (int s = 0; s < x.subs.Count; s++) { bool guia = x == V ? s == 4 : (s < x.mats.Length && x.mats[s].StartsWith("Meio_fio")); if (!guia) continue; var tr = x.subs[s];
        for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ x.w[tr[i]], x.w[tr[i+1]], x.w[tr[i+2]] }; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (!Enc2(P) || n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > 0.3f) continue;
          var cg = H((P[0] + P[1] + P[2]) / 3f); float m = 9f; Vector2 rua = Vector2.zero; foreach (var e in ares) { float d = DistSeg(cg, H(e.a), H(e.b)); if (d < m) { m = d; rua = e.rua; } } if (m > 0.03f) continue;
          if (Vector2.Dot(new Vector2(n.x, n.z).normalized, rua) > 0.5f) certas2.Add((P[0], P[1], P[2], n.normalized)); } }
      bool Coberto(Vector3 p) => certas2.Any(w => Mathf.Abs(Vector3.Dot(p - w.a, w.n)) < 0.01f && Dentro3(p - w.n * Vector3.Dot(p - w.a, w.n), w.a, w.b, w.c));
      Dictionary<string, float> topoMm = null; float TopoEm(Vector3 p) { if (topoMm == null) { topoMm = new Dictionary<string, float>(); foreach (var x in todas) for (int j = 0; j < x.w.Count; j++) { var w = x.w[j]; if (w.y > 0.1f && w.y < 0.2f && Caixa(w)) { var kk = Kp(w); topoMm[kk] = topoMm.TryGetValue(kk, out var y0) ? Mathf.Max(y0, w.y) : w.y; } } }
        return topoMm.TryGetValue(Kp(p), out var yt) ? Mathf.Max(yt, p.y) : p.y; }   /* maior altura de vértice no mesmo ponto (mm) */
      var refazer = new List<(Vector3 a, Vector3 b, Vector2 rua)>();
      foreach (var e in ares) { if ((H(e.b) - H(e.a)).magnitude < 0.01f) continue; bool ok = true; float yt = Mathf.Min(e.a.y, e.b.y);
        foreach (var t in new[]{ 0.15f, 0.5f, 0.85f }) { foreach (var y in new[]{ -0.05f, 0.03f, yt - 0.02f }) { var q2 = Vector2.Lerp(H(e.a), H(e.b), t); if (!Coberto(new Vector3(q2.x, y, q2.y))) { ok = false; break; } } if (!ok) break; }
        if (!ok) { refazer.Add(e); gOnde += $" ({e.a.x:F3};{e.a.z:F3})-({e.b.x:F3};{e.b.z:F3})"; } }
      foreach (var e in refazer) { var a2 = H(e.a); var ab = H(e.b) - a2; float L = ab.magnitude; var dir = ab / L;
        bool NoTrecho(Vector3 p) { var r = H(p) - a2; float t = Vector2.Dot(r, dir); return t > -0.01f && t < L + 0.01f && Mathf.Abs(dir.x * r.y - dir.y * r.x) < 0.01f; }
        foreach (var x in todas) for (int s = 0; s < x.subs.Count; s++) { bool guia = x == V ? s == 4 : (s < x.mats.Length && x.mats[s].StartsWith("Meio_fio")); if (!guia) continue; var tr = x.subs[s]; var fica = new List<int>(); bool mud = false;
          for (int i = 0; i < tr.Count; i += 3) { var P = new[]{ x.w[tr[i]], x.w[tr[i+1]], x.w[tr[i+2]] }; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]);
            if (n.sqrMagnitude > 1e-12f && Mathf.Abs(n.normalized.y) <= 0.3f && P.All(NoTrecho)) { mud = true; continue; } fica.Add(tr[i]); fica.Add(tr[i+1]); fica.Add(tr[i+2]); }
          if (mud) { x.subs[s] = fica; x.mudou = true; } }
        var nrm = new Vector3(e.rua.x, 0, e.rua.y); var ta = TopoEm(e.a); var tb = TopoEm(e.b); var q = new[]{ new Vector3(e.a.x, -0.08f, e.a.z), new Vector3(e.b.x, -0.08f, e.b.z), new Vector3(e.b.x, tb, e.b.z), new Vector3(e.a.x, ta, e.a.z) };   /* topo = o mais alto dos vértices de guia no mesmo ponto (0,152 ou 0,154 depois de (d)): sem degrau com o vizinho */
        var id = q.Select(p => Novo(V, p, nrm, new Vector2((p.x + p.z) / 2f, p.y / 2f))).ToArray();
        foreach (var tri in new[]{ new[]{ id[0], id[1], id[2] }, new[]{ id[0], id[2], id[3] } }) { var fn = Vector3.Cross(V.w[tri[1]] - V.w[tri[0]], V.w[tri[2]] - V.w[tri[0]]); if (Vector3.Dot(fn, nrm) < 0) (tri[1], tri[2]) = (tri[2], tri[1]); V.subs[4].AddRange(tri); }
        nTrecho++; V.mudou = true; }
      /* (h) MESMA TEXTURA NA FACE DA GUIA (12/12 13:4x, CQ rodada 3, relatorio_cq.md linhas 62 e 67: na emenda da curva norte a face era lisa de um lado
         (MalhaViaria/Calcadas) e riscada na vertical do outro (Calcada_quadra_21 e trechos novos com U = (x+z)/2, que quase não anda onde a guia corre na
         diagonal)). TODA face de parede visível da guia das duas curvas (a ≤ 3 cm de um trecho da lista) passa para a MalhaViaria/Calcadas, submalha 4 (o
         material Meio_fio da guia velha), com vértices próprios e a MESMA projeção de UV: U = distância acumulada ao longo da guia, V = altura, na escala
         medida na guia velha fora da esquina. As normais de cada vértice ficam as que eram (a luz e a cor geral das curvas não mudam). Conta só o que muda. */
      int nMov = 0, nUV = 0; int iU = 0, iV = 1; float kU = 0, kV = 0; string uvFaixa = "";
      { var lu = new List<float>(); var lv = new List<float>(); var trv = V.subs[4]; var swap = 0; float umin = 1e9f, umax = -1e9f;
        for (int i = 0; i + 2 < trv.Count && lu.Count < 4000; i += 3) { var P = new[]{ V.w[trv[i]], V.w[trv[i+1]], V.w[trv[i+2]] }; if (Caixa((P[0] + P[1] + P[2]) / 3f)) continue; var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]); if (n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > 0.3f) continue;
          for (int a = 0; a < 3; a++) { int b = (a + 1) % 3; var d = P[b] - P[a]; var du = V.uv[trv[i+b]] - V.uv[trv[i+a]]; float hl = new Vector2(d.x, d.z).magnitude; umin = Mathf.Min(umin, V.uv[trv[i+a]].x, V.uv[trv[i+a]].y); umax = Mathf.Max(umax, V.uv[trv[i+a]].x, V.uv[trv[i+a]].y);
            if (Mathf.Abs(d.y) < 1e-4f && hl > 0.05f) { if (Mathf.Abs(du.y) > Mathf.Abs(du.x)) swap++; else swap--; lu.Add(Mathf.Max(Mathf.Abs(du.x), Mathf.Abs(du.y)) / hl); }
            else if (hl < 1e-4f && Mathf.Abs(d.y) > 0.05f) lv.Add(Mathf.Max(Mathf.Abs(du.x), Mathf.Abs(du.y)) / Mathf.Abs(d.y)); } }
        if (swap > 0) { iU = 1; iV = 0; } lu.Sort(); lv.Sort(); kU = lu.Count > 0 ? lu[lu.Count / 2] : 1f; kV = lv.Count > 0 ? lv[lv.Count / 2] : kU; uvFaixa = $"guia velha: {lu.Count} arestas, UV de {umin:F2} a {umax:F2}"; }
      var sK = new Dictionary<string, float>(); var cadeiaUV = new List<(Vector3 a, Vector3 b, Vector2 rua)>(); { var adjH = new Dictionary<string, List<(string k, float L)>>();
        var cadeia = ares.Where(e => !ares.Any(o => (H(o.b) - H(o.a)).magnitude > (H(e.b) - H(e.a)).magnitude + 1e-4f && DistSeg(H(e.a), H(o.a), H(o.b)) < 0.01f && DistSeg(H(e.b), H(o.a), H(o.b)) < 0.01f)).ToList();   /* trecho que fica todo em cima de outro mais comprido não entra na cadeia: a mesma cadeia nas duas passadas */
        cadeiaUV = cadeia; foreach (var e in cadeia) { var ka = Kp(e.a); var kb = Kp(e.b); float L = (H(e.b) - H(e.a)).magnitude; if (!adjH.ContainsKey(ka)) adjH[ka] = new List<(string, float)>(); if (!adjH.ContainsKey(kb)) adjH[kb] = new List<(string, float)>(); adjH[ka].Add((kb, L)); adjH[kb].Add((ka, L)); }
        foreach (var ini in adjH.Keys.OrderBy(q => adjH[q].Count).ThenBy(q => q, System.StringComparer.Ordinal).ToList()) { if (sK.ContainsKey(ini)) continue; sK[ini] = 0f; var pilha = new Stack<string>(); pilha.Push(ini);
          while (pilha.Count > 0) { var c = pilha.Pop(); foreach (var (k2, L) in adjH[c].OrderBy(q => q.k, System.StringComparer.Ordinal)) if (!sK.ContainsKey(k2)) { sK[k2] = sK[c] + L; pilha.Push(k2); } } } }
      Vector2 UvAlvo(Vector3 p) { float m = 9f; float sv = 0f; foreach (var e in cadeiaUV) { var a2 = H(e.a); var ab = H(e.b) - a2; float L2 = Mathf.Max(ab.sqrMagnitude, 1e-9f); float t = Mathf.Clamp01(Vector2.Dot(H(p) - a2, ab) / L2); float d = (a2 + ab * t - H(p)).magnitude; if (d < m) { m = d; sv = Mathf.Lerp(sK[Kp(e.a)], sK[Kp(e.b)], t); } }
        var r = Vector2.zero; r[iU] = sv * kU; r[iV] = p.y * kV; return r; }
      int nCalc = 0; string hOnde = "";
      foreach (var x in todas) for (int s = 0; s < x.subs.Count; s++) { bool guia = x == V ? s == 4 : (s < x.mats.Length && x.mats[s].StartsWith("Meio_fio")); var tr = x.subs[s]; var fica = new List<int>(); bool mud = false;   /* 12/12 13:5x: QUALQUER submalha (CQ rodada 4: remendo com a textura da calçada na face da guia em (281,16–281,31; 486,6)) */
        for (int i = 0; i < tr.Count; i += 3) { int[] f = { tr[i], tr[i+1], tr[i+2] }; var P = f.Select(j => x.w[j]).ToArray(); var n = Vector3.Cross(P[1] - P[0], P[2] - P[0]);
          bool parede = Enc2(P) && n.sqrMagnitude > 1e-12f && Mathf.Abs(n.normalized.y) <= 0.3f && P.Max(p => p.y) > 0.1f && P.Max(p => p.y) < 0.2f && P.Min(p => p.y) > -0.1f && DistMin(H((P[0] + P[1] + P[2]) / 3f)) <= 0.03f;
          if (parede) for (int q = 0; q < 3; q++) if (P[q].y > 0.1f) P[q].y = TopoEm(P[q]);   /* borda de cima = o topo mais alto no mesmo ponto (faixa 0,152 ou topo da guia 0,154): sem degrau nem dente (CQ rodada 4) */
          if (!parede || n.magnitude < 2e-5f) { fica.AddRange(f); continue; }   /* lasca sem área (< 0,1 cm²): não se vê, fica */
          var alvo = P.Select(UvAlvo).ToArray(); var nf0 = n.normalized; bool igual = x == V && s == 4 && x.uv.Count > 0 && Enumerable.Range(0, 3).All(q => (x.uv[f[q]] - alvo[q]).sqrMagnitude < 1e-6f && Mathf.Abs(x.w[f[q]].y - P[q].y) < 1e-5f && (x.nr.Count == 0 || Vector3.Dot(x.W.MultiplyVector(x.nr[f[q]]).normalized, nf0) > 0.999f));
          if (igual) { fica.AddRange(f); continue; }
          if (x == V && s == 4 && x.uv.Count > 0 && hOnde.Length < 700) { int q0 = Enumerable.Range(0, 3).First(q => !((x.uv[f[q]] - alvo[q]).sqrMagnitude < 1e-6f && Mathf.Abs(x.w[f[q]].y - P[q].y) < 1e-5f && (x.nr.Count == 0 || Vector3.Dot(x.W.MultiplyVector(x.nr[f[q]]).normalized, nf0) > 0.999f))); hOnde += $" [({P[q0].x:F3};{P[q0].z:F3}) uv {x.uv[f[q0]].x:F3},{x.uv[f[q0]].y:F3}→{alvo[q0].x:F3},{alvo[q0].y:F3} y {x.w[f[q0]].y:F4}→{P[q0].y:F4} n {Vector3.Dot(x.W.MultiplyVector(x.nr[f[q0]]).normalized, nf0):F4}]"; }
          if (!guia) nCalc++; else if (x == V) nUV++; else nMov++; mud = true; var nf = n.normalized;   /* normal da face: a mesma luz ao longo da guia (sem passar de escura para bege) */
          var nv = Enumerable.Range(0, 3).Select(q => Novo(V, P[q], nf, alvo[q])).ToArray();
          if (x == V && s == 4) fica.AddRange(nv); else V.subs[4].AddRange(nv); V.mudou = true; }
        if (mud) { x.subs[s] = fica; x.mudou = true; } }
      string ra = $"ACABAMENTO: (a) triângulos de faixa {nFaixa}, vértices da faixa subidos para 0,152: {nSub}, vértices de parede/topo no mesmo ponto subidos: {nViz}; (b) faces de parede escondidas sob topo tiradas: {nOcultas}; (e) vãos na parede da guia fechados: {nVao}{eOnde}, frestas < 5 mm soldadas: {nSolda}; (f) faces de parede viradas para a calçada: {nVira} invertidas, {nDup} duplicadas tiradas; (g) trechos de parede incompletos refeitos inteiros: {nTrecho}{gOnde}; (h) faces da guia com a mesma textura: {nMov} passadas para a Calcadas, {nCalc} faces de outro material na parede passadas para a guia e {nUV} com o UV refeito (U ao longo × {kU:F3}/m, V na altura × {kV:F3}/m, eixo U = uv{iU}; {uvFaixa}){hOnde}; (c) topos com aba recortados: {nAbas}; (d) trechos de topo da guia: {nTampa} (de {ares.Count} paredes visíveis), vértices de parede subidos para 0,154: {nSobeG}" + (nAbas > 0 && nAbas < 10 ? " | abas:" + abasOnde : "");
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

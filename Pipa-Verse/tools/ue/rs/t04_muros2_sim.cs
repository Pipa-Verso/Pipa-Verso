// T04_muros v2 (21/10/2026) — gerador único dos muros/muretas da Vila que eram planos/finos SEM colisão (malha Guias_meio_fio).
// v2: cada muro é UMA peça contínua varrida ao longo do eixo (sem emenda nos cantos): corpo de alvenaria + capa de granito com
// pingadeira, quinas da capa chanfradas, canto do muro arredondado (raio 0,15 m no eixo, 6 segmentos), pontas chanfradas,
// todas as faces fechadas. BoxCollider + NavMeshObstacle (carve) por trecho reto. Mesmo material de pedra de antes (não reestiliza).
// Também troca a Guias_meio_fio por cópia sem os muros e apaga as 8 tampas planas soltas. ARG: simular | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "simular";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Muros_T04";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/";
  const float CAPA_H = 0.06f, ABA = 0.025f, CH_CAPA = 0.015f, CH_CORPO = 0.012f, R_CANTO = 0.15f;
  class Cadeia { public string nome; public Vector2[] p; public float w, y0, y1; public bool livre0 = true, livre1 = true; }
  static Cadeia C(string n, float w, float y0, float y1, bool l0, bool l1, params float[] xz) { var c = new Cadeia { nome = n, w = w, y0 = y0, y1 = y1, livre0 = l0, livre1 = l1 }; c.p = Enumerable.Range(0, xz.Length / 2).Select(i => new Vector2(xz[2 * i], xz[2 * i + 1])).ToArray(); return c; }
  // eixos (x,z). Face externa no mesmo lugar dos muros antigos; espessura: campinho 0,20 (era 0,12), canteiro 0,80, muretas 0,40.
  static Cadeia[] Cadeias() => new[] {
    C("Muro_Campinho_Sul",   0.20f, 3f, 4.3f, true, true,   22.1f, 7.1f, 22.1f, -7.9f, 51.9f, -7.9f, 51.9f, 7.1f),
    C("Muro_Campinho_Norte", 0.20f, 3f, 4.3f, true, true,   51.9f, 8.7f, 51.9f, 23.9f, 22.1f, 23.9f, 22.1f, 8.7f),
    C("Muro_Canteiro_Fundo", 0.80f, 3f, 5.2f, true, true,   19f, -11.6f, 55f, -11.6f),
    C("Mureta_P6_Oeste",     0.40f, 6f, 6.9f, true, false,  -46.2f, -12f, -46.2f, -40f),     // termina no pilar do canto
    C("Mureta_P6_Sul_a",     0.40f, 6f, 6.9f, false, true,  -46f, -40.2f, -30f, -40.2f),
    C("Mureta_P6_Sul_b",     0.40f, 6f, 6.9f, true, true,   -22f, -40.2f, -6f, -40.2f),
    C("Mureta_P13_Fundo",    0.40f, 13f, 14f, false, false, -14f, -96.2f, 14f, -96.2f),   // entre os pilares de concreto Objeto_99/100_Laje
    C("Mureta_P13_Leste",    0.40f, 13f, 14f, false, true,  14.2f, -96f, 14.2f, -80f),
    C("Mureta_P13_Oeste",    0.40f, 13f, 14f, false, true,  -14.2f, -96f, -14.2f, -80f),
  };
  static Bounds B(float x0, float x1, float y0, float y1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0) - Vector3.one * 0.02f, new Vector3(x1, y1, z1) + Vector3.one * 0.02f); return b; }
  static Bounds[] MurosVelhos() => new[] { B(22, 52, 3, 4.3f, -8, 24), B(19, 55, 3, 5.2f, -12, -11.2f), B(19.5f, 54.5f, 3.4f, 4.8f, -11.19f, -11.15f), B(-46.4f, -30, 6, 6.9f, -40.4f, -12), B(-22, -6, 6, 6.9f, -40.4f, -40), B(-14.4f, 14.4f, 13, 14, -96.4f, -80) };
  // tampas planas (4 vértices, espessura 0) das pontas dos muros antigos + postes 0,12 do campinho + pilares de canto (refeitos abaixo)
  static readonly string[] APAGAR = { "Objeto_58_Liso", "Objeto_59_Liso", "Objeto_60_Liso", "Objeto_61_Liso", "Objeto_68_Liso", "Objeto_69_Liso", "Objeto_72_Paredes", "Objeto_73_Paredes",
    "Objeto_80_Laje", "Objeto_82_Laje", "Objeto_83_Laje", "Objeto_84_Laje", "Objeto_101_Laje", "Objeto_102_Laje", "Objeto_81_Laje", "Objeto_99_Laje", "Objeto_100_Laje" };
  // pilares de canto de concreto (mesma planta 0,40 × 0,40 e mesmo topo dos antigos Objeto_81/99/100_Laje), agora com quinas chanfradas e capa
  static readonly (string nome, float x0, float x1, float z0, float z1, float y0, float y1)[] PILARES = {
    ("Pilar_P6_Canto", -46.4f, -46f, -40.4f, -40f, 6f, 6.9f), ("Pilar_P13_Oeste", -14.4f, -14f, -96.4f, -96f, 13f, 14f), ("Pilar_P13_Leste", 14f, 14.4f, -96.4f, -96f, 13f, 14f) };
  static readonly string[] CHAO = { "inst24_1", "grama_obj", "terra_obj", "calcada_obj", "asfalto_obj", "Guias_meio_fio", "Chao_grama", "Objeto_1_Marcas" };

  // ---------- caminho com cantos arredondados
  static List<Vector2> Arredondar(Vector2[] p, float R) {
    var r = new List<Vector2> { p[0] };
    for (int i = 1; i < p.Length - 1; i++) {
      var d0 = (p[i] - p[i - 1]).normalized; var d1 = (p[i + 1] - p[i]).normalized; var a = p[i] - d0 * R; var b = p[i] + d1 * R;
      for (int k = 0; k <= 6; k++) { float t = k / 6f; var q = Vector2.Lerp(Vector2.Lerp(a, p[i], t), Vector2.Lerp(p[i], b, t), t); r.Add(q); } // Bézier quadrática ≈ arco (90°)
    }
    r.Add(p[p.Length - 1]); return r;
  }
  // varre um perfil fechado (u lateral, v altura) ao longo do caminho; pontas chanfradas; tampas nas pontas
  static void Varrer(List<Vector3> V, List<Vector3> N, List<Vector2> U, List<int> T, List<Vector2> cam, float y, List<Vector2> perfil, float ch, float ext0, float ext1) {
    var c = new List<Vector2>(cam); var dA = (c[1] - c[0]).normalized; var dB = (c[c.Count - 1] - c[c.Count - 2]).normalized;
    c[0] -= dA * ext0; c[c.Count - 1] += dB * ext1;
    // anéis: (ponto, vetor lateral de esquadro, distância, inset?)
    var aneis = new List<(Vector2 p, Vector2 m, float s, bool ins)>();
    System.Func<int, Vector2> lat = (i) => {
      Vector2 nPrev = i > 0 ? Perp((c[i] - c[i - 1]).normalized) : Perp((c[1] - c[0]).normalized);
      Vector2 nNext = i < c.Count - 1 ? Perp((c[i + 1] - c[i]).normalized) : nPrev;
      var nm = (nPrev + nNext).normalized; return nm / Mathf.Max(0.2f, Vector2.Dot(nm, nPrev)); };
    float s = 0; aneis.Add((c[0], lat(0), 0, true)); aneis.Add((c[0] + dA * ch, lat(0), ch, false));
    for (int i = 1; i < c.Count - 1; i++) { s += (c[i] - c[i - 1]).magnitude; aneis.Add((c[i], lat(i), s, false)); }
    s += (c[c.Count - 1] - c[c.Count - 2]).magnitude; aneis.Add((c[c.Count - 1] - dB * ch, lat(c.Count - 1), s - ch, false)); aneis.Add((c[c.Count - 1], lat(c.Count - 1), s, true));
    float uc = perfil.Average(q => q.x), vc = perfil.Average(q => q.y);
    System.Func<(Vector2 p, Vector2 m, float s, bool ins), Vector2, Vector3> P = (a, q) => {
      if (a.ins) q = new Vector2(q.x - Mathf.Sign(q.x - uc) * ch, q.y - Mathf.Sign(q.y - vc) * ch);
      return new Vector3(a.p.x + a.m.x * q.x, y + q.y, a.p.y + a.m.y * q.x); };
    for (int i = 0; i + 1 < aneis.Count; i++) {
      var a = aneis[i]; var b = aneis[i + 1]; var eixo = new Vector3((a.p.x + b.p.x) / 2, y + vc, (a.p.y + b.p.y) / 2);
      for (int j = 0; j < perfil.Count; j++) {
        var q0 = perfil[j]; var q1 = perfil[(j + 1) % perfil.Count];
        var quad = new[] { P(a, q0), P(a, q1), P(b, q1), P(b, q0) }; var ss = new[] { a.s, a.s, b.s, b.s };
        Poli(V, N, U, T, quad, ss, quad.Aggregate(Vector3.zero, (x, z) => x + z) / 4 - eixo);
      }
    }
    // tampas
    foreach (var (a, fora) in new[] { (aneis[0], new Vector3(-dA.x, 0, -dA.y)), (aneis[aneis.Count - 1], new Vector3(dB.x, 0, dB.y)) }) {
      var pol = perfil.Select(q => P(a, q)).ToArray(); Poli(V, N, U, T, pol, null, fora); }
  }
  static Vector2 Perp(Vector2 d) => new Vector2(d.y, -d.x);
  static void Poli(List<Vector3> V, List<Vector3> N, List<Vector2> U, List<int> T, Vector3[] p, float[] ss, Vector3 fora) {
    var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]); if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(p[2] - p[0], p[3 % p.Length] - p[0]);
    n.Normalize(); if (Vector3.Dot(n, fora) < 0) { System.Array.Reverse(p); if (ss != null) System.Array.Reverse(ss); n = -n; }
    int b0 = V.Count;
    for (int i = 0; i < p.Length; i++) { var w = p[i]; V.Add(w); N.Add(n);
      U.Add(Mathf.Abs(n.y) > 0.7f ? new Vector2(w.x, w.z) : ss != null ? new Vector2(ss[i], w.y) : new Vector2(Mathf.Abs(n.x) > Mathf.Abs(n.z) ? w.z : w.x, w.y)); }
    for (int i = 1; i + 1 < p.Length; i++) { T.Add(b0); T.Add(b0 + i); T.Add(b0 + i + 1); }
  }
  // caixa chanfrada (para a placa de 4 cm no muro do canteiro)
  static void Caixa(List<Vector3> V, List<Vector3> N, List<Vector2> U, List<int> T, Vector3 c, Vector3 e, float ch) {
    ch = Mathf.Min(ch, e.x * 0.45f, e.y * 0.45f, e.z * 0.45f); var f = e - Vector3.one * ch;
    for (int a = 0; a < 3; a++) for (int s = -1; s <= 1; s += 2) { int b = (a + 1) % 3, k = (a + 2) % 3; var p = new Vector3[4]; int i = 0;
      foreach (var (sb, sk) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { var q = Vector3.zero; q[a] = s * e[a]; q[b] = sb * f[b]; q[k] = sk * f[k]; p[i++] = q + c; }
      Poli(V, N, U, T, p, null, p.Aggregate(Vector3.zero, (x, z) => x + z) / 4 - c); }
    for (int a = 0; a < 3; a++) { int b = (a + 1) % 3, k = (a + 2) % 3;
      for (int sa = -1; sa <= 1; sa += 2) for (int sb = -1; sb <= 1; sb += 2) { var p = new Vector3[4]; Vector3 q;
        q = Vector3.zero; q[a] = sa * e[a]; q[b] = sb * f[b]; q[k] = -f[k]; p[0] = q + c; q = Vector3.zero; q[a] = sa * e[a]; q[b] = sb * f[b]; q[k] = f[k]; p[1] = q + c;
        q = Vector3.zero; q[a] = sa * f[a]; q[b] = sb * e[b]; q[k] = f[k]; p[2] = q + c; q = Vector3.zero; q[a] = sa * f[a]; q[b] = sb * e[b]; q[k] = -f[k]; p[3] = q + c;
        Poli(V, N, U, T, p, null, p.Aggregate(Vector3.zero, (x, z) => x + z) / 4 - c); } }
    for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) for (int sz = -1; sz <= 1; sz += 2) {
      var p = new[] { new Vector3(sx * e.x, sy * f.y, sz * f.z) + c, new Vector3(sx * f.x, sy * e.y, sz * f.z) + c, new Vector3(sx * f.x, sy * f.y, sz * e.z) + c };
      Poli(V, N, U, T, p, null, new Vector3(sx, sy, sz)); }
  }

  public static string Run() {
    var sb = new System.Text.StringBuilder(); bool aplicar = ARG == "aplicar";
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    var vila = GameObject.Find("ReeloCityBairros/Bairro_Vila"); var rua = vila.transform.Find("Vila_Rua");
    var guias = rua.Find("Guias_meio_fio").gameObject; var gmf = guias.GetComponent<MeshFilter>(); var gm = gmf.sharedMesh;
    var matPedra = guias.GetComponent<Renderer>().sharedMaterial;
    var matGranito = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/FrentesPedra/R3_Granito.mat");
    if (!matPedra || !matGranito) return "ABORTADO: material faltando";
    sb.AppendLine($"materiais: corpo={matPedra.name} (o mesmo de antes) capa={matGranito.name} (o das capas das FrentesPedra da Vila)");
    // 1) Guias sem os muros (se ainda não foi trocada)
    Mesh novaG = null;
    if (gm.name != "Guias_meio_fio_semMuros") {
      var gv = gm.vertices; var guv = gm.uv; var gn = gm.normals; var gt = gm.triangles; var velhos = MurosVelhos(); var M = guias.transform.localToWorldMatrix;
      var ficam = new List<int>(); int tirados = 0;
      for (int i = 0; i < gt.Length; i += 3) { var ce = M.MultiplyPoint3x4((gv[gt[i]] + gv[gt[i + 1]] + gv[gt[i + 2]]) / 3f); if (velhos.Any(b => b.Contains(ce))) { tirados++; continue; } ficam.Add(gt[i]); ficam.Add(gt[i + 1]); ficam.Add(gt[i + 2]); }
      novaG = new Mesh { name = "Guias_meio_fio_semMuros" }; novaG.SetVertices(gv.ToList()); if (gn.Length == gv.Length) novaG.SetNormals(gn.ToList()); if (guv.Length == gv.Length) novaG.SetUVs(0, guv.ToList()); novaG.SetTriangles(ficam, 0); novaG.RecalculateBounds();
      sb.AppendLine($"Guias_meio_fio: {gt.Length / 3} tris -> tira {tirados} (muros), ficam {ficam.Count / 3} (restos de platibanda de telhado, fora do tópico)");
    } else sb.AppendLine("Guias_meio_fio já sem os muros");

    // 2) malhas
    var perfilCorpo = new System.Func<float, float, List<Vector2>>((w, h) => new List<Vector2> { new Vector2(-w / 2, -0.02f), new Vector2(w / 2, -0.02f), new Vector2(w / 2, h), new Vector2(-w / 2, h) });
    var itens = new List<(Cadeia c, Mesh m, Vector3 org, List<Bounds> cols)>();
    foreach (var c in Cadeias()) {
      var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>();
      var cam = Arredondar(c.p, c.w / 2 + ABA + 0.05f); /* raio no eixo > meia capa: o lado de dentro do canto não dobra */ float h = c.y1 - c.y0, hb = h - CAPA_H, wc = c.w / 2 + ABA, k = CH_CAPA;
      Varrer(V, N, U, T0, cam, c.y0, perfilCorpo(c.w, hb), CH_CORPO, 0, 0);
      var perfilCapa = new List<Vector2> { new Vector2(-wc + k, hb), new Vector2(wc - k, hb), new Vector2(wc, hb + k), new Vector2(wc, h - k), new Vector2(wc - k, h), new Vector2(-wc + k, h), new Vector2(-wc, h - k), new Vector2(-wc, hb + k) };
      int b0 = V.Count; var V1 = new List<Vector3>(); var N1 = new List<Vector3>(); var U1 = new List<Vector2>();
      Varrer(V1, N1, U1, T1, cam, c.y0, perfilCapa, CH_CAPA, c.livre0 ? ABA : -ABA, c.livre1 ? ABA : -ABA); /* encostado no pilar: a capa para na aba da capa do pilar */
      V.AddRange(V1); N.AddRange(N1); U.AddRange(U1); T1 = T1.Select(x => x + b0).ToList();
      var bb = new Bounds(V[0], Vector3.zero); foreach (var q in V) bb.Encapsulate(q);
      var org = new Vector3(bb.center.x, c.y0, bb.center.z);
      var m = new Mesh { name = c.nome }; m.SetVertices(V.Select(q => q - org).ToList()); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = 2; m.SetTriangles(T0, 0); m.SetTriangles(T1, 1); m.RecalculateBounds(); m.RecalculateTangents();
      // colisores: um por trecho reto (eixos alinhados), espessura com a aba da capa, ponta da capa incluída
      var cols = new List<Bounds>();
      for (int i = 0; i + 1 < c.p.Length; i++) {
        var a = c.p[i]; var b = c.p[i + 1]; var d = (b - a).normalized;
        float e0 = i == 0 ? (c.livre0 ? ABA : 0) : c.w / 2 + ABA, e1 = i + 1 == c.p.Length - 1 ? (c.livre1 ? ABA : 0) : c.w / 2 + ABA;
        var pa = a - d * e0; var pb = b + d * e1; var mn = Vector2.Min(pa, pb) - new Vector2(Mathf.Abs(d.y), Mathf.Abs(d.x)) * wc; var mx = Vector2.Max(pa, pb) + new Vector2(Mathf.Abs(d.y), Mathf.Abs(d.x)) * wc;
        var bx = new Bounds(); bx.SetMinMax(new Vector3(mn.x, c.y0, mn.y), new Vector3(mx.x, c.y1, mx.y)); cols.Add(bx); }
      itens.Add((c, m, org, cols));
      sb.AppendLine($"{c.nome}: espessura corpo={c.w:F2} m (capa {2 * wc:F2}) altura={h:F2} m trechos={c.p.Length - 1} tris={(T0.Count + T1.Count) / 3} verts={V.Count}");
    }
    // placa de 4 cm (pedra, igual antes) na face do muro do canteiro
    var VP = new List<Vector3>(); var NP = new List<Vector3>(); var UP = new List<Vector2>(); var TP = new List<int>();
    var pc = new Vector3(37f, 4.1f, -11.18f); Caixa(VP, NP, UP, TP, pc, new Vector3(17.5f, 0.7f, 0.02f), 0.008f);
    var orgP = new Vector3(37f, 3.4f, -11.18f); var mp = new Mesh { name = "Muro_Canteiro_Fundo_Placa" }; mp.SetVertices(VP.Select(q => q - orgP).ToList()); mp.SetNormals(NP); mp.SetUVs(0, UP); mp.SetTriangles(TP, 0); mp.RecalculateBounds(); mp.RecalculateTangents();
    sb.AppendLine("Muro_Canteiro_Fundo_Placa: 35,0 × 1,40 × 0,04 m (placa de pedra que já existia na face do muro), caixa chanfrada fechada");
    var matConcreto = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/tri_concreto_f3e9d6_1_1_n.mat");
    { var o81 = rua.Find("Objeto_81_Laje"); if (o81) matConcreto = o81.GetComponent<Renderer>().sharedMaterial; }
    var pilares = new List<(string nome, Mesh m, Vector3 org, Bounds col)>();
    foreach (var pl in PILARES) {
      var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>();
      var mn = new Vector3(pl.x0, pl.y0 - 0.02f, pl.z0); var mx = new Vector3(pl.x1, pl.y1 - CAPA_H, pl.z1); Caixa(V, N, U, T0, (mn + mx) / 2, (mx - mn) / 2, CH_CORPO);
      var cmn = new Vector3(pl.x0 - ABA, pl.y1 - CAPA_H, pl.z0 - ABA); var cmx = new Vector3(pl.x1 + ABA, pl.y1, pl.z1 + ABA); Caixa(V, N, U, T1, (cmn + cmx) / 2, (cmx - cmn) / 2, CH_CAPA);
      var org = new Vector3((pl.x0 + pl.x1) / 2, pl.y0, (pl.z0 + pl.z1) / 2);
      var m = new Mesh { name = pl.nome }; m.SetVertices(V.Select(q => q - org).ToList()); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = 2; m.SetTriangles(T0, 0); m.SetTriangles(T1, 1); m.RecalculateBounds(); m.RecalculateTangents();
      var cb = new Bounds(); cb.SetMinMax(new Vector3(cmn.x, pl.y0, cmn.z), cmx); pilares.Add((pl.nome, m, org, cb));
      sb.AppendLine($"{pl.nome}: 0,40 × 0,40 × {pl.y1 - pl.y0:F2} m (planta e topo do pilar antigo), quinas chanfradas, capa {0.40f + 2 * ABA:F2} m");
    }
    // 3) nada entra em nada
    var velhaRaiz = vila.transform.Find("Vila_Muros_T04");
    foreach (var it in itens) foreach (var bx in it.cols) {
      var hit = Physics.OverlapBox(bx.center + Vector3.up * 0.03f, bx.extents - Vector3.one * 0.03f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
        .Where(k => !CHAO.Any(n => k.name.StartsWith(n)) && !APAGAR.Contains(k.name) && !(velhaRaiz != null && k.transform.IsChildOf(velhaRaiz))).Select(k => k.name).Distinct().ToArray();
      var real = hit.Where(n => !n.StartsWith("Muro_") && !n.StartsWith("Mureta_") && !n.StartsWith("Colisor_") && !n.StartsWith("Pilar_")).ToArray();
      if (real.Length > 0) sb.AppendLine($"  ATENCAO {it.c.nome} encosta/entra em: {string.Join(", ", real)}");
    }
    if (!aplicar) { System.IO.File.WriteAllText(SAIDA + "simular2.txt", sb.ToString()); return "SIMULADO\n" + sb; }

    // ---------- APLICAR
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity", "Muros_T04");
    if (novaG != null) { var cg = PASTA + "/Guias_meio_fio_semMuros.asset"; AssetDatabase.CreateAsset(novaG, cg); }
    else { // a Guias atual mora no Muros_T04.asset da v1: copia para arquivo próprio antes de apagar o da v1
      var cg = PASTA + "/Guias_meio_fio_semMuros.asset";
      if (AssetDatabase.GetAssetPath(gm) != cg) { var copia = Object.Instantiate(gm); copia.name = "Guias_meio_fio_semMuros"; AssetDatabase.CreateAsset(copia, cg); novaG = copia; } else novaG = gm; }
    gmf.sharedMesh = novaG; var gmc = guias.GetComponent<MeshCollider>(); if (gmc) gmc.sharedMesh = novaG;
    var raiz = vila.transform.Find("Vila_Muros_T04"); if (raiz) Object.DestroyImmediate(raiz.gameObject);
    var caminho = PASTA + "/Muros_T04.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(caminho)) AssetDatabase.DeleteAsset(caminho);
    AssetDatabase.CreateAsset(itens[0].m, caminho); foreach (var it in itens.Skip(1)) AssetDatabase.AddObjectToAsset(it.m, caminho); AssetDatabase.AddObjectToAsset(mp, caminho); foreach (var pl in pilares) AssetDatabase.AddObjectToAsset(pl.m, caminho); AssetDatabase.SaveAssets();
    var rgo = new GameObject("Vila_Muros_T04"); rgo.transform.SetParent(vila.transform, false); rgo.layer = guias.layer;
    var flags = GameObjectUtility.GetStaticEditorFlags(guias); GameObjectUtility.SetStaticEditorFlags(rgo, flags);
    foreach (var it in itens) {
      var go = new GameObject(it.c.nome); go.layer = guias.layer; go.transform.SetParent(rgo.transform, false); go.transform.position = it.org;
      go.AddComponent<MeshFilter>().sharedMesh = it.m; go.AddComponent<MeshRenderer>().sharedMaterials = new[] { matPedra, matGranito }; GameObjectUtility.SetStaticEditorFlags(go, flags);
      int i = 0; foreach (var bx in it.cols) {
        var cg = new GameObject("Colisor_" + (i++)); cg.layer = guias.layer; cg.transform.SetParent(go.transform, false); cg.transform.position = bx.center; GameObjectUtility.SetStaticEditorFlags(cg, flags);
        var bc = cg.AddComponent<BoxCollider>(); bc.size = bx.size;
        var ob = cg.AddComponent<UnityEngine.AI.NavMeshObstacle>(); ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.size = bx.size; ob.carving = true; ob.carveOnlyStationary = true; }
    }
    { var go = new GameObject("Muro_Canteiro_Fundo_Placa"); go.layer = guias.layer; go.transform.SetParent(rgo.transform, false); go.transform.position = orgP;
      go.AddComponent<MeshFilter>().sharedMesh = mp; go.AddComponent<MeshRenderer>().sharedMaterial = matPedra; GameObjectUtility.SetStaticEditorFlags(go, flags);
      var bc = go.AddComponent<BoxCollider>(); bc.center = pc - orgP; bc.size = new Vector3(35f, 1.4f, 0.04f); }
    foreach (var pl in pilares) { var go = new GameObject(pl.nome); go.layer = guias.layer; go.transform.SetParent(rgo.transform, false); go.transform.position = pl.org;
      go.AddComponent<MeshFilter>().sharedMesh = pl.m; go.AddComponent<MeshRenderer>().sharedMaterials = new[] { matConcreto, matGranito }; GameObjectUtility.SetStaticEditorFlags(go, flags);
      var bc = go.AddComponent<BoxCollider>(); bc.center = pl.col.center - pl.org; bc.size = pl.col.size;
      var ob = go.AddComponent<UnityEngine.AI.NavMeshObstacle>(); ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.center = bc.center; ob.size = bc.size; ob.carving = true; ob.carveOnlyStationary = true; }
    int apagados = 0; foreach (var n in APAGAR) { var t = rua.Find(n); if (t) { Object.DestroyImmediate(t.gameObject); apagados++; } }
    sb.AppendLine($"APLICADO v2: {itens.Count} muros contínuos + placa em Bairro_Vila/Vila_Muros_T04; malhas em {caminho}; Guias em {AssetDatabase.GetAssetPath(novaG)}; tampas planas apagadas agora: {apagados}");
    EditorSceneManager.MarkSceneDirty(vila.scene); bool ok = EditorSceneManager.SaveScene(vila.scene); sb.AppendLine("cena salva=" + ok);
    System.IO.File.WriteAllText(SAIDA + "aplicar2.txt", sb.ToString());
    return sb.ToString();
  }
}

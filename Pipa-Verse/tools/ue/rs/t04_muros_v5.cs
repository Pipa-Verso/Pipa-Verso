// T04_muros v4 (21/10/2026, 3ª correção) — gerador ÚNICO dos muros/muretas/platibandas da Vila que eram planos/finos SEM colisão.
// v3 (2ª tentativa, depois da reprovação):
//  - campinho volta a ser o retângulo FECHADO original (sem as passagens que a v2 inventou), uma peça só, cantos arredondados;
//  - cantos com pilar viraram UMA varredura contínua (P6 em L, P13 em U): a capa não é mais cortada/encostada = sem sulco;
//  - a placa de 4 cm do muro do canteiro foi INTEGRADA ao volume do muro (faixa em relevo de 5 cm no próprio perfil);
//  - platibandas oeste dos telhados G82 e G107 (planos de espessura zero na Guias_meio_fio) refeitas sólidas, mesmas medidas
//    das outras 3 platibandas de cada laje (corpo 0,15 de concreto + capa de pedra 0,27 × 0,08), com colisor;
//  - Guias_meio_fio (só sobrava lixo: 12 triângulos de platibanda) APAGADA; NavMeshObstacles tirados; NavMesh da Vila refeito.
// v4 (decisão do coordenador, final): campinho com muro sólido E as duas passagens abertas (meio das laterais oeste/leste, onde a
//  v2 tinha posto); marcadores Passagem_Campinho_Oeste/Leste e Campinho_Interior para a PeladaPES entrar/sair a pé;
//  resto da cidade (varredura por triângulo): guarda-corpos de ferro sem colisão (Fer_forgé das casas da Praça/Quadras,
//  CF_Ferro_grade da Laje Nova) ganham MeshCollider da própria malha; 42 Canteiro_palma da Arena refeitos com bevel + colisor;
//  painel de 4 mm do Hall da Fama com espessura até a parede + colisor; paredes/fachadas das lojas Reelo da Vila com colisor;
//  bases de concreto da subestação com colisor; vaso do telhado G107 afastado da platibanda (folha entrava nela).
// v5 (26/10/2026, pedido do Eduardo: "as paredes que eram pra engrossar eram as dos muros do campo de futebol da vila"):
//  muros do campinho (Norte e Sul, inclusive o lado sul que separa do canteiro de terra) de 0,20 -> 0,30 m de alvenaria, capa
//  chanfrada 0,25 -> 0,36 m (aba 0,03), mesma altura (1,30), mesmo traçado, mesmos vãos de 1,6 m (oeste x≈22, leste x≈52, z 7,1..8,7).
//  Engrossa para FORA do campo: o eixo sai 5,5 cm (x 22,1->22,045 / 51,9->51,955, z -7,9->-7,955 / 23,9->23,955); a face de dentro
//  do corpo fica em 22,195/51,805/-7,805/23,805 (5 mm para fora da v4) e a borda de dentro da capa em 22,225/51,775/-7,775/23,775
//  (IGUAL à v4) = o campo não diminui. Colisores: base 10 cm dentro do chão (igual ao t04_v4_canteiro_nav aplicou na cena).
//  As outras peças (canteiro, P6, P13, platibandas) e o "resto da cidade" (Outros) já estão aplicados na v4 e NÃO são refeitos.
// ARG: simular | aplicar_campinho   ("aplicar" inteiro desativado: apagaria o volume NaoAndavel_Muro e refaria a v4 toda)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Muros_T04";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/";
  const float CH_CAPA = 0.015f, CH_CORPO = 0.012f;
  const float W_CAMP = 0.30f, ABA_CAMP = 0.03f, DESL = 0.055f, COL_ENTERRA = 0.10f;   // v5: muro do campinho
  const float PZ = 7.9f, PL = 1.6f, PS = PZ - PL / 2f, PN = PZ + PL / 2f;   // passagens do campinho
  class Cadeia { public string nome; public Vector2[] p; public float w, y0, yCapa, y1, aba, enterra = 0.02f; public bool fechado, livre0 = true, livre1 = true, relevo;
    public float capaExt0, capaExt1, corpoExt0, corpoExt1; public string mCorpo = "pedra", mCapa = "granito"; }
  static Vector2[] XZ(params float[] a) => Enumerable.Range(0, a.Length / 2).Select(i => new Vector2(a[2 * i], a[2 * i + 1])).ToArray();
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

  // ---------- caminho com cantos arredondados (Bézier quadrática ≈ arco de 90°, 6 segmentos)
  static List<Vector2> Arredondar(Vector2[] p, float R, bool fechado) {
    var r = new List<Vector2>(); int n = p.Length;
    for (int i = 0; i < n; i++) {
      bool canto = fechado || (i > 0 && i < n - 1);
      if (!canto) { r.Add(p[i]); continue; }
      // arco de círculo VERDADEIRO de raio R (raio de curvatura constante > meia capa: o lado de dentro não dobra), passos ≤ 5°
      var pa = p[(i - 1 + n) % n]; var pb = p[(i + 1) % n];
      var d0 = (p[i] - pa).normalized; var d1 = (pb - p[i]).normalized; float giro = Vector2.SignedAngle(d0, d1) * Mathf.Deg2Rad; float th = Mathf.Abs(giro);
      float Lt = R * Mathf.Tan(th / 2); var a = p[i] - d0 * Lt; var nT = giro > 0 ? new Vector2(-d0.y, d0.x) : new Vector2(d0.y, -d0.x); var cen = a + nT * R;
      int seg = Mathf.Max(2, Mathf.CeilToInt(th * Mathf.Rad2Deg / 5f)); var va = a - cen;
      for (int k = 0; k <= seg; k++) { float ang = giro * k / seg; float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang); r.Add(cen + new Vector2(va.x * cs - va.y * sn, va.x * sn + va.y * cs)); }
    }
    return r;
  }
  static Vector2 Perp(Vector2 d) => new Vector2(d.y, -d.x);
  // varre um perfil fechado (u lateral, v altura) ao longo do caminho. Aberto: pontas com chanfro ch0/ch1 (0 = ponta reta, encosta
  // em outra peça) e prolongamento ext0/ext1; tampas em leque a partir do centro do perfil. Fechado: sem pontas.
  static void Varrer(List<Vector3> V, List<Vector3> N, List<Vector2> U, List<int> T, List<Vector2> cam, bool fechado, float y, List<Vector2> perfil, float ch0, float ch1, float ext0, float ext1) {
    var c = new List<Vector2>(cam); int n = c.Count;
    var aneis = new List<(Vector2 p, Vector2 m, float s, float ins)>();
    System.Func<int, Vector2> lat = (i) => {
      Vector2 dPrev = fechado ? (c[i] - c[(i - 1 + n) % n]).normalized : (i > 0 ? (c[i] - c[i - 1]).normalized : (c[1] - c[0]).normalized);
      Vector2 dNext = fechado ? (c[(i + 1) % n] - c[i]).normalized : (i < n - 1 ? (c[i + 1] - c[i]).normalized : dPrev);
      var nPrev = Perp(dPrev); var nm = (nPrev + Perp(dNext)).normalized; return nm / Mathf.Max(0.2f, Vector2.Dot(nm, nPrev)); };
    if (fechado) {
      float s = 0; for (int i = 0; i < n; i++) { if (i > 0) s += (c[i] - c[i - 1]).magnitude; aneis.Add((c[i], lat(i), s, 0)); }
      s += (c[0] - c[n - 1]).magnitude; aneis.Add((c[0], lat(0), s, 0));
    } else {
      var dA = (c[1] - c[0]).normalized; var dB = (c[n - 1] - c[n - 2]).normalized; c[0] -= dA * ext0; c[n - 1] += dB * ext1;
      float s = 0; if (ch0 > 0) { aneis.Add((c[0], lat(0), 0, ch0)); aneis.Add((c[0] + dA * ch0, lat(0), ch0, 0)); } else aneis.Add((c[0], lat(0), 0, 0));
      for (int i = 1; i < n - 1; i++) { s += (c[i] - c[i - 1]).magnitude; aneis.Add((c[i], lat(i), s, 0)); }
      s += (c[n - 1] - c[n - 2]).magnitude;
      if (ch1 > 0) { aneis.Add((c[n - 1] - dB * ch1, lat(n - 1), s - ch1, 0)); aneis.Add((c[n - 1], lat(n - 1), s, ch1)); } else aneis.Add((c[n - 1], lat(n - 1), s, 0));
    }
    float uc = perfil.Average(q => q.x), vc = perfil.Average(q => q.y);
    System.Func<(Vector2 p, Vector2 m, float s, float ins), Vector2, Vector3> Pt = (a, q) => {
      if (a.ins > 0) q = new Vector2(q.x - Mathf.Sign(q.x - uc) * a.ins, q.y - Mathf.Sign(q.y - vc) * a.ins);
      return new Vector3(a.p.x + a.m.x * q.x, y + q.y, a.p.y + a.m.y * q.x); };
    for (int i = 0; i + 1 < aneis.Count; i++) {
      var a = aneis[i]; var b = aneis[i + 1]; var eixo = new Vector3((a.p.x + b.p.x) / 2, y + vc, (a.p.y + b.p.y) / 2);
      for (int j = 0; j < perfil.Count; j++) {
        var q0 = perfil[j]; var q1 = perfil[(j + 1) % perfil.Count];
        var quad = new[] { Pt(a, q0), Pt(a, q1), Pt(b, q1), Pt(b, q0) }; var ss = new[] { a.s, a.s, b.s, b.s };
        Poli(V, N, U, T, quad, ss, quad.Aggregate(Vector3.zero, (x, z) => x + z) / 4 - eixo);
      }
    }
    if (fechado) return;
    var dA2 = (c[1] - c[0]).normalized; var dB2 = (c[n - 1] - c[n - 2]).normalized;
    foreach (var (a, fora) in new[] { (aneis[0], new Vector3(-dA2.x, 0, -dA2.y)), (aneis[aneis.Count - 1], new Vector3(dB2.x, 0, dB2.y)) }) {
      var pol = perfil.Select(q => Pt(a, q)).ToArray(); var cen = Pt(a, new Vector2(uc, vc));
      for (int j = 0; j < pol.Length; j++) Poli(V, N, U, T, new[] { cen, pol[j], pol[(j + 1) % pol.Length] }, null, fora);
    }
  }
  static void Poli(List<Vector3> V, List<Vector3> N, List<Vector2> U, List<int> T, Vector3[] p, float[] ss, Vector3 fora) {
    var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]); if (n.sqrMagnitude < 1e-14f && p.Length > 3) n = Vector3.Cross(p[2] - p[0], p[3] - p[0]);
    if (n.sqrMagnitude < 1e-14f) return; // triângulo degenerado (centro alinhado com a aresta): não gera
    n.Normalize(); if (Vector3.Dot(n, fora) < 0) { System.Array.Reverse(p); if (ss != null) System.Array.Reverse(ss); n = -n; }
    int b0 = V.Count;
    for (int i = 0; i < p.Length; i++) { var w = p[i]; V.Add(w); N.Add(n);
      U.Add(Mathf.Abs(n.y) > 0.7f ? new Vector2(w.x, w.z) : ss != null ? new Vector2(ss[i], w.y) : new Vector2(Mathf.Abs(n.x) > Mathf.Abs(n.z) ? w.z : w.x, w.y)); }
    for (int i = 1; i + 1 < p.Length; i++) { T.Add(b0); T.Add(b0 + i); T.Add(b0 + i + 1); }
  }

  public static string Run() {
    var sb = new System.Text.StringBuilder(); bool aplicar = ARG.StartsWith("aplicar");
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    Physics.SyncTransforms();
    var vila = GameObject.Find("ReeloCityBairros/Bairro_Vila"); var rua = vila.transform.Find("Vila_Rua"); var casas = vila.transform.Find("Vila_Casas");
    System.Func<string, Material> MatDe = (nome) => { var g = AssetDatabase.FindAssets(nome + " t:Material").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == nome); return g != null ? AssetDatabase.LoadAssetAtPath<Material>(g) : null; };
    var mats = new Dictionary<string, Material> {
      ["pedra"] = MatDe("tri_pedra_ffffff_1_1_n"),
      ["granito"] = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/FrentesPedra/R3_Granito.mat"),
      ["concreto_laje"] = casas.Find("Casa_G82_Laje").GetComponent<Renderer>().sharedMaterial,
      ["pedra_capa"] = casas.Find("Casa_G82_Pedras").GetComponent<Renderer>().sharedMaterial };
    foreach (var kv in mats) { if (!kv.Value) return "ABORTADO: material faltando " + kv.Key; sb.AppendLine($"material {kv.Key} = {kv.Value.name}"); }

    // ---------- platibandas: medidas tiradas das outras platibandas da própria laje (raios na cena)
    var cad = new List<Cadeia> {
      // campinho: duas peças, passagens de 1,6 m no meio das laterais oeste (x 22,1) e leste (x 51,9), z 7,1..8,7
      new Cadeia { nome = "Muro_Campinho_Norte", w = W_CAMP, y0 = 3f, y1 = 4.3f, yCapa = 4.24f, aba = ABA_CAMP, p = XZ(22.1f - DESL, PN, 22.1f - DESL, 23.9f + DESL, 51.9f + DESL, 23.9f + DESL, 51.9f + DESL, PN) },
      new Cadeia { nome = "Muro_Campinho_Sul", w = W_CAMP, y0 = 3f, y1 = 4.3f, yCapa = 4.24f, aba = ABA_CAMP, p = XZ(51.9f + DESL, PS, 51.9f + DESL, -7.9f - DESL, 22.1f - DESL, -7.9f - DESL, 22.1f - DESL, PS) },
      new Cadeia { nome = "Muro_Canteiro_Fundo", w = 0.80f, y0 = 3f, y1 = 5.2f, yCapa = 5.14f, aba = 0.025f, relevo = true, p = XZ(19f, -11.6f, 55f, -11.6f) },
      new Cadeia { nome = "Mureta_P6", w = 0.40f, y0 = 6f, y1 = 6.9f, yCapa = 6.84f, aba = 0.025f, p = XZ(-46.2f, -12f, -46.2f, -40.2f, -30f, -40.2f) },
      new Cadeia { nome = "Mureta_P6_Sul_b", w = 0.40f, y0 = 6f, y1 = 6.9f, yCapa = 6.84f, aba = 0.025f, p = XZ(-22f, -40.2f, -6f, -40.2f) },
      new Cadeia { nome = "Mureta_P13", w = 0.40f, y0 = 13f, y1 = 14f, yCapa = 13.94f, aba = 0.025f, p = XZ(-14.2f, -80f, -14.2f, -96.2f, 14.2f, -96.2f, 14.2f, -80f) } };
    foreach (var (casa, xo, xi, yb, yt, yc) in new[] { ("G82", 17.85f, 18.00f, 11.40f, 12.18f, 12.26f), ("G107", 8.85f, 9.00f, 8.60f, 9.38f, 9.46f) }) {
      float xm = (xo + xi) / 2, ym = (yb + yt) / 2 + 0.2f;
      // face de dentro das platibandas sul/norte (corpo) e ponta das capas de pedra sul/norte, medidas por raio
      float zS = Raio(new Vector3(xm, ym, 34f), Vector3.back, "Casa_" + casa + "_Laje"), zN = Raio(new Vector3(xm, ym, 34f), Vector3.forward, "Casa_" + casa + "_Laje");
      float cS = Raio(new Vector3(xm, yc - 0.04f, 34f), Vector3.back, "Casa_" + casa + "_Pedras"), cN = Raio(new Vector3(xm, yc - 0.04f, 34f), Vector3.forward, "Casa_" + casa + "_Pedras");
      float zs = 34f - zS, zn = 34f + zN, cs = 34f - cS, cn = 34f + cN;
      sb.AppendLine($"platibanda {casa}: corpo sul/norte (face de dentro) z={zs:F3}/{zn:F3}; capa de pedra sul/norte termina em z={cs:F3}/{cn:F3}");
      if (float.IsNaN(zs + zn + cs + cn) || zn - zs < 10 || zn - zs > 16) return "ABORTADO: medida da platibanda " + casa + "\n" + sb;
      cad.Add(new Cadeia { nome = "Platibanda_" + casa + "_Oeste", w = xi - xo, y0 = yb, yCapa = yt, y1 = yc, aba = 0.06f, enterra = 0f, livre0 = false, livre1 = false,
        corpoExt0 = 0, corpoExt1 = 0, capaExt0 = (zs - cs), capaExt1 = (cn - zn), mCorpo = "concreto_laje", mCapa = "pedra_capa", p = XZ(xm, zs, xm, zn) });
    }

    // ---------- malhas
    var itens = new List<(Cadeia c, Mesh m, Vector3 org, List<Bounds> cols)>();
    foreach (var c in cad) {
      var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>();
      float hb = c.yCapa - c.y0, h = c.y1 - c.y0, wc = c.w / 2 + c.aba, k = CH_CAPA, w2 = c.w / 2;
      var cam = c.p.Length > 2 || c.fechado ? Arredondar(c.p, wc + 0.05f, c.fechado) : c.p.ToList();
      List<Vector2> corpo;
      if (c.relevo) { // faixa de pedra de 5 cm (y 0,40..1,80 acima da base) na face norte, parte do mesmo volume; lado -u = +z
        float r = 0.05f, a0 = 0.40f, a1 = 1.80f, q = 0.01f;
        corpo = new List<Vector2> { new Vector2(-w2, -c.enterra), new Vector2(w2, -c.enterra), new Vector2(w2, hb), new Vector2(-w2, hb), new Vector2(-w2, a1),
          new Vector2(-w2 - r + q, a1), new Vector2(-w2 - r, a1 - q), new Vector2(-w2 - r, a0 + q), new Vector2(-w2 - r + q, a0), new Vector2(-w2, a0) };
      } else corpo = new List<Vector2> { new Vector2(-w2, -c.enterra), new Vector2(w2, -c.enterra), new Vector2(w2, hb), new Vector2(-w2, hb) };
      bool corpoPontaLivre0 = c.livre0, corpoPontaLivre1 = c.livre1;
      Varrer(V, N, U, T0, cam, c.fechado, c.y0, corpo, corpoPontaLivre0 ? CH_CORPO : 0, corpoPontaLivre1 ? CH_CORPO : 0, c.corpoExt0, c.corpoExt1);
      var capa = new List<Vector2> { new Vector2(-wc + k, hb), new Vector2(wc - k, hb), new Vector2(wc, hb + k), new Vector2(wc, h - k), new Vector2(wc - k, h), new Vector2(-wc + k, h), new Vector2(-wc, h - k), new Vector2(-wc, hb + k) };
      int b0 = V.Count; var V1 = new List<Vector3>(); var N1 = new List<Vector3>(); var U1 = new List<Vector2>();
      Varrer(V1, N1, U1, T1, cam, c.fechado, c.y0, capa, c.livre0 ? 0.01f : 0, c.livre1 ? 0.01f : 0, c.livre0 ? c.aba : c.capaExt0, c.livre1 ? c.aba : c.capaExt1);
      V.AddRange(V1); N.AddRange(N1); U.AddRange(U1); T1 = T1.Select(x => x + b0).ToList();
      var bb = new Bounds(V[0], Vector3.zero); foreach (var q in V) bb.Encapsulate(q);
      var org = new Vector3(bb.center.x, c.y0, bb.center.z);
      var m = new Mesh { name = c.nome }; m.SetVertices(V.Select(q => q - org).ToList()); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = 2; m.SetTriangles(T0, 0); m.SetTriangles(T1, 1); m.RecalculateBounds(); m.RecalculateTangents();
      // colisores: um por trecho reto; largura = corpo+relevo e aba da capa; nos cantos os trechos se sobrepõem (sem fresta)
      float uMin = Mathf.Min(-wc, corpo.Min(q => q.x)), uMax = Mathf.Max(wc, corpo.Max(q => q.x));
      var cols = new List<Bounds>(); int ns = c.fechado ? c.p.Length : c.p.Length - 1;
      for (int i = 0; i < ns; i++) {
        var a = c.p[i]; var b = c.p[(i + 1) % c.p.Length]; var d = (b - a).normalized; var mm = Perp(d);
        float e0 = c.fechado || i > 0 ? wc : (c.livre0 ? c.aba : Mathf.Max(0, c.capaExt0 < 0 ? 0 : c.capaExt0)), e1 = c.fechado || i + 1 < c.p.Length - 1 ? wc : (c.livre1 ? c.aba : Mathf.Max(0, c.capaExt1));
        var pa = a - d * e0; var pb = b + d * e1;
        var ps = new[] { pa + mm * uMin, pa + mm * uMax, pb + mm * uMin, pb + mm * uMax };
        var bx = new Bounds(); bx.SetMinMax(new Vector3(ps.Min(q => q.x), c.y0, ps.Min(q => q.y)), new Vector3(ps.Max(q => q.x), c.y1, ps.Max(q => q.y))); cols.Add(bx); }
      itens.Add((c, m, org, cols));
      float L = 0; for (int i = 0; i < ns; i++) L += (c.p[(i + 1) % c.p.Length] - c.p[i]).magnitude;
      sb.AppendLine($"{c.nome}: {(c.fechado ? "FECHADO" : "aberto")} eixo {L:F2} m, espessura corpo={c.w:F2} m{(c.relevo ? " + faixa em relevo 0,05" : "")}, capa {2 * wc:F2} × {(c.y1 - c.yCapa):F2} m (quinas chanfradas {CH_CAPA * 100:F1} cm), altura {h:F2} m, tris={(T0.Count + T1.Count) / 3}, colisores={cols.Count}");
    }

    int gfora = 0; var guias = rua.Find("Guias_meio_fio"); if (guias) return "ABORTADO: Guias_meio_fio voltou a existir";

    // ---------- nada entra em nada (colisores de terceiros dentro das caixas novas, menos chão, a própria casa nas platibandas e a raiz antiga)
    var velhaRaiz = vila.transform.Find("Vila_Muros_T04");
    string[] chao = { "inst24_1", "grama_obj", "terra_obj", "calcada_obj", "asfalto_obj", "Chao_grama", "Objeto_1_Marcas" };
    foreach (var it in itens) foreach (var bx in it.cols) {
      var hit = Physics.OverlapBox(bx.center + Vector3.up * 0.03f, bx.extents - Vector3.one * 0.03f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
        .Where(k => !chao.Any(n => k.name.StartsWith(n)) && !(velhaRaiz != null && k.transform.IsChildOf(velhaRaiz))).Select(k => P(k.transform).Replace("ReeloCityBairros/Bairro_Vila/", "")).Distinct().ToArray();
      if (hit.Length > 0) sb.AppendLine($"  encosta/entra {it.c.nome} caixa {bx.min:F2}..{bx.max:F2}: {string.Join(", ", hit)}");
    }
    Passagens(sb);
    var mexidos = new List<(string bairro, Vector3 p)>();
    Faixa(sb);
    if (!aplicar) { System.IO.File.WriteAllText(SAIDA + "v5_simular.txt", sb.ToString()); return "SIMULADO\n" + sb; }
    if (ARG != "aplicar_campinho") return "ABORTADO: v5 só aplica 'aplicar_campinho'\n" + sb;
    return AplicarCampinho(sb, vila, itens);
    if (gfora > 0) return "ABORTADO: Guias com triângulos fora\n" + sb;

    // ---------- APLICAR
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity", "Muros_T04");
    var flags = velhaRaiz ? GameObjectUtility.GetStaticEditorFlags(velhaRaiz.gameObject) : (StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
    int camada = velhaRaiz ? velhaRaiz.gameObject.layer : 0;
    if (velhaRaiz) Object.DestroyImmediate(velhaRaiz.gameObject);                       // v2 (pilares, placa de 4 cm, passagens) APAGADA
    if (guias) Object.DestroyImmediate(guias.gameObject);                                // só tinha as platibandas planas
    var gAsset = PASTA + "/Guias_meio_fio_semMuros.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(gAsset)) AssetDatabase.DeleteAsset(gAsset);
    var caminho = PASTA + "/Muros_T04.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(caminho)) AssetDatabase.DeleteAsset(caminho);
    AssetDatabase.CreateAsset(itens[0].m, caminho); foreach (var it in itens.Skip(1)) AssetDatabase.AddObjectToAsset(it.m, caminho); AssetDatabase.SaveAssets();
    var rgo = new GameObject("Vila_Muros_T04"); rgo.transform.SetParent(vila.transform, false); rgo.layer = camada; GameObjectUtility.SetStaticEditorFlags(rgo, flags);
    foreach (var it in itens) {
      var go = new GameObject(it.c.nome); go.layer = camada; go.transform.SetParent(rgo.transform, false); go.transform.position = it.org;
      go.AddComponent<MeshFilter>().sharedMesh = it.m; go.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats[it.c.mCorpo], mats[it.c.mCapa] }; GameObjectUtility.SetStaticEditorFlags(go, flags);
      foreach (var bx in it.cols) { var bc = go.AddComponent<BoxCollider>(); bc.center = bx.center - it.org; bc.size = bx.size; }
    }
    // marcadores para a PeladaPES (sem componente: só posição/rotação/escala)
    foreach (var (nm, x, fx) in new[] { ("Passagem_Campinho_Oeste", 22.1f, -1f), ("Passagem_Campinho_Leste", 51.9f, 1f) }) {
      var mk = new GameObject(nm); mk.transform.SetParent(rgo.transform, false); mk.transform.position = new Vector3(x, 3.03f, PZ); mk.transform.rotation = Quaternion.LookRotation(new Vector3(fx, 0, 0)); }
    var area = new GameObject("Campinho_Interior"); area.transform.SetParent(rgo.transform, false); area.transform.position = new Vector3(37f, 3.03f, 8f); area.transform.localScale = new Vector3(51.8f - 22.2f, 4f, 23.8f + 7.8f);
    sb.AppendLine($"APLICADO v4: {itens.Count} peças em Bairro_Vila/Vila_Muros_T04 (campinho com 2 passagens de {PL:F1} m) + marcadores; malhas em {caminho}");
    Outros(sb, true, mexidos);
    sb.AppendLine("BAIRROS_MEXIDOS=" + string.Join(",", mexidos.Select(q => q.bairro).Distinct()));
    EditorSceneManager.MarkSceneDirty(vila.scene); bool ok2 = EditorSceneManager.SaveScene(vila.scene); sb.AppendLine("cena salva=" + ok2);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(vila.scene.path)), @"--- !u!115 ").Count; sb.AppendLine("blocos !u!115 na cena=" + u115);
    System.IO.File.WriteAllText(SAIDA + "v4_aplicar.txt", sb.ToString());
    return sb.ToString();
  }
  // ======================================================================= v5: o que está na faixa nova (entre a face de fora da v4 e a nova)
  static void Faixa(System.Text.StringBuilder sb) {
    string[] chao = { "inst24_1", "grama_obj", "terra_obj", "calcada_obj", "asfalto_obj", "Chao_grama", "Objeto_1_Marcas" };
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04");
    // faixa nova por lado (fora do campo, +5 cm de folga): oeste x 21,865..21,975, leste 52,025..52,135, sul z -8,135..-8,025, norte 24,025..24,135
    var lados = new (string n, Bounds b)[] { ("oeste", MM(21.80f, 3.02f, -8.2f, 21.98f, 4.30f, 24.2f)), ("leste", MM(52.02f, 3.02f, -8.2f, 52.20f, 4.30f, 24.2f)),
      ("sul (canteiro)", MM(21.8f, 3.02f, -8.20f, 52.2f, 4.30f, -8.02f)), ("norte", MM(21.8f, 3.02f, 24.02f, 52.2f, 4.30f, 24.20f)) };
    var todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
    foreach (var (n, b) in lados) {
      var cols = Physics.OverlapBox(b.center, b.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(k => !(raiz && k.transform.IsChildOf(raiz.transform)) && !chao.Any(c => k.name.StartsWith(c)))
        .Select(k => P(k.transform).Replace("ReeloCityBairros/Bairro_Vila/", "") + $"[{k.bounds.min:F2}..{k.bounds.max:F2}]").Distinct().ToArray();
      var rends = todos.Where(r => r && r.enabled && r.bounds.Intersects(b) && !(raiz && r.transform.IsChildOf(raiz.transform)) && !chao.Any(c => r.name.StartsWith(c)) && r.bounds.size.x < 60 && r.bounds.size.z < 60)
        .Select(r => P(r.transform).Replace("ReeloCityBairros/Bairro_Vila/", "") + $"[{r.bounds.min:F2}..{r.bounds.max:F2}]").Distinct().Take(15).ToArray();
      string ch = "";
      for (int i = 0; i <= 6; i++) { float t = i / 6f; Vector3 o = n == "oeste" ? new Vector3(21.70f, 8f, Mathf.Lerp(-7.5f, 23.5f, t)) : n == "leste" ? new Vector3(52.30f, 8f, Mathf.Lerp(-7.5f, 23.5f, t))
          : n.StartsWith("sul") ? new Vector3(Mathf.Lerp(22.5f, 51.5f, t), 8f, -8.30f) : new Vector3(Mathf.Lerp(22.5f, 51.5f, t), 8f, 24.30f);
        ch += Physics.Raycast(o, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore) ? $" {h.point.y:F2}({h.collider.name.Substring(0, Mathf.Min(14, h.collider.name.Length))})" : " nada"; }
      sb.AppendLine($"faixa nova {n}: colisores {(cols.Length == 0 ? "nenhum" : string.Join(", ", cols))}; malhas {(rends.Length == 0 ? "nenhuma" : string.Join(", ", rends))}; chão a 0,2 m por fora:{ch}");
    }
  }
  static Bounds MM(float x0, float y0, float z0, float x1, float y1, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return b; }

  // ======================================================================= v5: aplica SÓ os dois muros do campinho (malha no mesmo asset + colisores)
  static string AplicarCampinho(System.Text.StringBuilder sb, GameObject vila, List<(Cadeia c, Mesh m, Vector3 org, List<Bounds> cols)> itens) {
    var raiz = vila.transform.Find("Vila_Muros_T04"); if (!raiz) return "ABORTADO: sem Vila_Muros_T04\n" + sb;
    var caminho = PASTA + "/Muros_T04.asset";
    foreach (var it in itens.Where(q => q.c.nome.StartsWith("Muro_Campinho"))) {
      var go = raiz.Find(it.c.nome); if (!go) return "ABORTADO: falta " + it.c.nome + "\n" + sb;
      var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
      if (!m || AssetDatabase.GetAssetPath(m) != caminho) return $"ABORTADO: malha de {it.c.nome} não está em {caminho}\n" + sb;
      // a MESMA malha (mesmo sub-asset/fileID: nada na cena perde a referência) recebe a geometria nova do gerador
      m.Clear(); m.SetVertices(it.m.vertices); m.SetNormals(it.m.normals); m.SetUVs(0, it.m.uv); m.subMeshCount = 2;
      m.SetTriangles(it.m.GetTriangles(0), 0); m.SetTriangles(it.m.GetTriangles(1), 1); m.RecalculateBounds(); m.RecalculateTangents(); EditorUtility.SetDirty(m);
      go.position = it.org;
      foreach (var bc0 in go.GetComponents<BoxCollider>()) Object.DestroyImmediate(bc0);
      foreach (var bx in it.cols) { var bc = go.gameObject.AddComponent<BoxCollider>(); var b2 = new Bounds(); b2.SetMinMax(bx.min - Vector3.up * COL_ENTERRA, bx.max); bc.center = b2.center - it.org; bc.size = b2.size; }
      sb.AppendLine($"APLICADO {it.c.nome}: malha '{m.name}' {m.vertexCount} vért, pos {it.org:F3}, {it.cols.Count} BoxCollider (base y {3f - COL_ENTERRA:F2})");
    }
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(vila.scene); bool ok2 = EditorSceneManager.SaveScene(vila.scene); sb.AppendLine("cena salva=" + ok2);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(vila.scene.path)), @"--- !u!115 ").Count; sb.AppendLine("blocos !u!115 na cena=" + u115);
    System.IO.File.WriteAllText(SAIDA + "v5_aplicar.txt", sb.ToString());
    return sb.ToString();
  }

  // ======================================================================= v4: passagens do campinho (conferência)
  static void Passagens(System.Text.StringBuilder sb) {
    foreach (var (nm, x, fx) in new[] { ("oeste", 22.1f, -1f), ("leste", 51.9f, 1f) }) {
      string r = $"passagem {nm} (x {x}, z {PZ - PL / 2:F1}..{PZ + PL / 2:F1}):";
      foreach (float d in new[] { -1.5f, -0.6f, 0.6f, 1.5f, 3f, 5f }) { var o = new Vector3(x + fx * d, 8f, PZ);
        r += Physics.Raycast(o, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore) ? $" chão[{d:+0.0;-0.0}]={h.point.y:F2}({h.collider.name})" : $" chão[{d:+0.0;-0.0}]=nada"; }
      // corredor livre de 1,2 m de largura (0,35..1,8 m de altura) de 1,5 m dentro até 4 m fora, sem contar o próprio muro antigo/novo nem chão
      var c = new Vector3(x + fx * 1.25f, 3.03f + 1.05f, PZ);
      var hits = Physics.OverlapBox(c, new Vector3(2.75f, 0.7f, 0.6f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
        .Where(k => !(k.transform.parent && k.transform.parent.name == "Vila_Muros_T04") && !new[] { "grama_obj", "terra_obj", "inst24_1", "Chao_grama", "Objeto_1_Marcas", "calcada_obj" }.Any(g => k.name.StartsWith(g))).Select(k => P(k.transform).Replace("ReeloCityBairros/Bairro_Vila/", "")).Distinct().ToArray();
      r += " | obstáculos no corredor: " + (hits.Length == 0 ? "nenhum" : string.Join(", ", hits));
      sb.AppendLine(r);
    }
  }

  static string Bairro(Vector3 p) {
    if (p.x > -200 && p.x < 200 && p.z > -280 && p.z < 160) return "Vila";
    var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
    var dic = (Dictionary<string, (Vector3 centro, Vector2 meia)>)bt.GetField("Bairros").GetValue(null);
    foreach (var kv in dic) { var (c, m) = kv.Value; if (Mathf.Abs(p.x - c.x) <= m.x && Mathf.Abs(p.z - c.z) <= m.y) return kv.Key; }
    return "fora";
  }

  // ======================================================================= v4: resto da cidade
  static void Outros(System.Text.StringBuilder sb, bool aplicar, List<(string bairro, Vector3 p)> mexidos) {
    // ---- 1) guarda-corpos de ferro (malha 3D já existente, SEM colisor): MeshCollider da própria malha no objeto do LOD0
    int gN = 0, gJa = 0, gIleg = 0; var porMat = new Dictionary<string, int>(); var porBairro = new Dictionary<string, int>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var r = mf.GetComponent<MeshRenderer>(); if (!r || !mf.sharedMesh) continue;
      var mt = r.sharedMaterials.FirstOrDefault(m => m); if (!mt || !(mt.name.StartsWith("Fer_forg") || mt.name.StartsWith("CF_Ferro_grade"))) continue;
      var lg = mf.GetComponentInParent<LODGroup>(); if (lg) { var l = lg.GetLODs(); if (l.Length > 0 && !l[0].renderers.Contains(r)) continue; }
      if (mf.GetComponent<Collider>()) { gJa++; continue; }
      if (!mf.sharedMesh.isReadable) gIleg++;
      gN++; var k = mt.name.StartsWith("Fer") ? "Fer_forgé (casas Praça/Quadras)" : "CF_Ferro_grade (Laje Nova)"; porMat[k] = porMat.TryGetValue(k, out var q) ? q + 1 : 1;
      var bai = Bairro(r.bounds.center); porBairro[bai] = porBairro.TryGetValue(bai, out var q2) ? q2 + 1 : 1; mexidos.Add((bai, r.bounds.center));
      if (aplicar) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
    }
    sb.AppendLine($"[1] guarda-corpos de ferro sem colisor: {gN} ({string.Join(", ", porMat.Select(kv => kv.Key + "=" + kv.Value))}); já tinham: {gJa}; malha não legível: {gIleg}; por bairro: {string.Join(", ", porBairro.Select(kv => kv.Key + "=" + kv.Value))}{(aplicar ? " -> MeshCollider adicionado" : "")}");

    // ---- 2) Canteiro_palma da Arena: refeitos (mesma planta 1,60 × 1,60, parede 0,15, cantos arredondados, quina chanfrada) + BoxCollider
    var pai = GameObject.Find("ReeloCityBairros/Bairro_Arena/Paisagismo"); int cn = 0; var novas = new List<(MeshFilter mf, Mesh m, Bounds col, Mesh velha)>(); var antigos = new HashSet<string>();
    if (pai) foreach (Transform t in pai.transform) {
      if (!t.name.StartsWith("Canteiro_palma")) continue; var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); if (!mf || !mr) continue;
      var m0 = mf.sharedMesh; if (!m0) continue; antigos.Add(AssetDatabase.GetAssetPath(m0) == "" ? "(embutida na cena)" : AssetDatabase.GetAssetPath(m0));
      if (m0.name.EndsWith("_T04")) { sb.AppendLine("  " + t.name + " já refeito"); continue; }
      var b0 = m0.GetSubMesh(0).bounds; var b1 = m0.subMeshCount > 1 ? m0.GetSubMesh(1).bounds : b0;
      float x0 = b0.min.x, x1 = b0.max.x, z0 = b0.min.z, z1 = b0.max.z, yb = b0.min.y, yT = b1.max.y, w = Mathf.Clamp(b1.min.x - b0.min.x, 0.08f, 0.3f);
      float hTopo = (yT + 0.03f) - yb, k = 0.012f, Rc = 0.10f, h2 = w / 2f;
      var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>();
      var eixo = new[] { new Vector2(x0 + h2, z0 + h2), new Vector2(x1 - h2, z0 + h2), new Vector2(x1 - h2, z1 - h2), new Vector2(x0 + h2, z1 - h2) };
      var cam = Arredondar(eixo, Rc, true);
      var perfil = new List<Vector2> { new Vector2(-h2, -0.02f), new Vector2(h2, -0.02f), new Vector2(h2, hTopo - k), new Vector2(h2 - k, hTopo), new Vector2(-h2 + k, hTopo), new Vector2(-h2, hTopo - k) };
      Varrer(V, N, U, T0, cam, true, yb, perfil, 0, 0, 0, 0);
      // terra: polígono interno (mesmo centro dos arcos, raio Rc - w/2), 3 cm abaixo do topo = altura da terra original
      var dentro = Arredondar(new[] { new Vector2(x0 + w, z0 + w), new Vector2(x1 - w, z0 + w), new Vector2(x1 - w, z1 - w), new Vector2(x0 + w, z1 - w) }, Rc - h2, true);
      var cen = new Vector3((x0 + x1) / 2, yT, (z0 + z1) / 2); int b = V.Count;
      for (int i = 0; i < dentro.Count; i++) { var a = new Vector3(dentro[i].x, yT, dentro[i].y); var c2 = new Vector3(dentro[(i + 1) % dentro.Count].x, yT, dentro[(i + 1) % dentro.Count].y);
        var tri = new[] { cen, a, c2 }; if (Vector3.Cross(tri[1] - tri[0], tri[2] - tri[0]).y < 0) System.Array.Reverse(tri);
        foreach (var p in tri) { V.Add(p); N.Add(Vector3.up); U.Add(new Vector2(p.x, p.z)); } T1.Add(V.Count - 3); T1.Add(V.Count - 2); T1.Add(V.Count - 1); }
      var m = new Mesh { name = t.name + "_T04" }; m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = 2; m.SetTriangles(T0, 0); m.SetTriangles(T1, 1); m.RecalculateBounds(); m.RecalculateTangents();
      var col = new Bounds(); col.SetMinMax(new Vector3(x0, yb, z0), new Vector3(x1, yb + hTopo, z1));
      novas.Add((mf, m, col, m0)); cn++;
      if (cn == 1) sb.AppendLine($"  ex {t.name}: planta {x1 - x0:F2} × {z1 - z0:F2} m, parede {w:F2} m, altura {hTopo:F2} m (era {b0.size.y:F2}), terra em y {yT:F2} (igual), quina chanfrada {k * 100:F1} cm, cantos r {Rc + h2:F3}/{Rc - h2:F3} m, tris {(T0.Count + T1.Count) / 3} (era {m0.triangles.Length / 3})");
    }
    sb.AppendLine($"[2] Canteiro_palma da Arena: {cn} refeitos com bevel + BoxCollider; malhas antigas em: {string.Join(", ", antigos)}");
    if (aplicar && novas.Count > 0) {
      var cam2 = PASTA + "/Canteiros_Arena_T04.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(cam2)) AssetDatabase.DeleteAsset(cam2);
      AssetDatabase.CreateAsset(novas[0].m, cam2); foreach (var n in novas.Skip(1)) AssetDatabase.AddObjectToAsset(n.m, cam2); AssetDatabase.SaveAssets();
      foreach (var n in novas) { var mr = n.mf.GetComponent<MeshRenderer>(); var ms = mr.sharedMaterials; n.mf.sharedMesh = n.m; mr.sharedMaterials = new[] { ms[0], ms.Length > 1 ? ms[1] : ms[0] };
        foreach (var bc0 in n.mf.GetComponents<BoxCollider>()) Object.DestroyImmediate(bc0);
        var bc = n.mf.gameObject.AddComponent<BoxCollider>(); bc.center = n.col.center; bc.size = n.col.size; mexidos.Add(("Arena", n.mf.transform.TransformPoint(n.col.center))); }
      // substituído = APAGADO: as 42 malhas antigas saem do 09_Paisagismo.asset (cópia em T04_muros/antes2/)
      int apag = 0; foreach (var n in novas) { var pv = AssetDatabase.GetAssetPath(n.velha); if (pv.EndsWith("09_Paisagismo.asset") && n.velha.name.StartsWith("Canteiro_palma")) { AssetDatabase.RemoveObjectFromAsset(n.velha); Object.DestroyImmediate(n.velha, true); apag++; } }
      AssetDatabase.SaveAssets(); sb.AppendLine($"    malhas antigas dos canteiros apagadas do 09_Paisagismo.asset: {apag}");
    } else foreach (var n in novas) mexidos.Add(("Arena", n.mf.transform.TransformPoint(n.col.center)));

    // ---- 3) Hall da Fama: painel de 4 mm (cubo com escala z 0,004) a 2 cm da parede -> espessura até a parede (folga 0,5 mm) + BoxCollider
    var pg = GameObject.Find("ReeloCityBairros/Bairro_Praca/Hall_da_Fama/Hall_Exposicao/Painel_Exposicao_Fundo");
    if (pg) { var tp = pg.transform; var f = tp.forward; float meia = tp.lossyScale.z / 2f, dmin = 9f; int nh = 0;
      foreach (float x in new[] { -13f, -9f, -5f, -1.5f, 1.5f, 5f, 9f, 13f }) foreach (float y in new[] { -1.1f, -0.4f, 0.4f, 1.1f }) {
        var o = tp.position + tp.right * x + Vector3.up * y; if (Physics.Raycast(o, -f, out var h, 0.5f, ~0, QueryTriggerInteraction.Ignore) && h.collider.gameObject != pg) { dmin = Mathf.Min(dmin, h.distance); nh++; } }
      if (dmin > 0.3f || pg.GetComponent<BoxCollider>()) sb.AppendLine($"[3] Hall: painel já tem colisor ou parede longe (d={dmin:F3}) — nada feito");
      else { float T = dmin - 0.0005f + meia, desloca = (T / 2f) - meia;
        sb.AppendLine($"[3] Hall da Fama Painel_Exposicao_Fundo: espessura {tp.lossyScale.z * 1000:F1} mm -> {T * 1000:F1} mm (frente no mesmo lugar, costas a 0,5 mm da parede Hall_corpo; {nh} raios acharam a parede) + BoxCollider");
        if (aplicar) { var esc = tp.localScale; esc.z = T / (tp.parent ? tp.parent.lossyScale.z : 1f); tp.localScale = esc; tp.position = tp.position - f * desloca; pg.AddComponent<BoxCollider>(); }
        mexidos.Add(("Praca", tp.position)); } }

    // ---- 4) Lojas Reelo da Vila (Pipas, Wear, Barbearia): fachada e estrutura interna SEM colisor -> MeshCollider da própria malha (vãos continuam vãos)
    int ln = 0; var lnomes = new List<string>();
    var lojas = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo");
    if (lojas) foreach (var mf in lojas.GetComponentsInChildren<MeshFilter>()) {
      if (!(mf.name.StartsWith("SM_Facade_") || mf.name.StartsWith("SM_Interior_Estrutura_")) || mf.name.Contains("LOD1") || mf.name.Contains("LOD2") || mf.name.Contains("Mecanica")) continue;
      if (mf.GetComponent<Collider>() || !mf.sharedMesh) continue;
      ln++; lnomes.Add(mf.name); mexidos.Add(("Vila", mf.GetComponent<Renderer>().bounds.center));
      if (aplicar) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; } }
    sb.AppendLine($"[4] lojas Reelo da Vila: {ln} malhas com MeshCollider ({string.Join(", ", lnomes)})");

    // ---- 5) subestação: bases de concreto sem colisor -> MeshCollider
    int sn = 0; var snomes = new List<string>(); var se = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Subestacao");
    if (se) foreach (var mr in se.GetComponentsInChildren<MeshRenderer>()) {
      if (mr.GetComponent<Collider>()) continue; var ms = mr.sharedMaterials; if (ms.Length == 0 || !ms.All(x => x && x.name.Contains("Concreto"))) continue;
      var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; sn++; snomes.Add(mr.name); mexidos.Add((Bairro(mr.bounds.center), mr.bounds.center));
      if (aplicar) { var mc = mr.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; } }
    sb.AppendLine($"[5] subestação: {sn} malhas de concreto com MeshCollider ({string.Join(", ", snomes)})");

    // ---- 6) vaso no telhado da G107 (AberturasInstanciadas_2, peça PlantaGLB_strelitzia_lite): a folha passava 14 cm para dentro da
    //         platibanda norte (limite z 41,14 > face interna 41,00). Vai para (10,00; 8,78; 40,00): 19 cm da face norte e 21 cm da oeste.
    foreach (var ai in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
      if (!ai.Dados) continue; var cam = AssetDatabase.GetAssetPath(ai.Dados); var bytes = ai.Dados.bytes; int p = 0; bool mexeu = false;
      for (int q = 0; q < ai.Pecas.Length && p < bytes.Length; q++) { int n = System.BitConverter.ToInt32(bytes, p); p += 4; var pc = ai.Pecas[q];
        for (int i = 0; i < n; i++) { int ini = p; p += 64; if (!pc.Perto || pc.Perto.name != "PlantaGLB_strelitzia_lite") continue;
          float x = System.BitConverter.ToSingle(bytes, ini + 12), y = System.BitConverter.ToSingle(bytes, ini + 28), z = System.BitConverter.ToSingle(bytes, ini + 44);
          if (Mathf.Abs(x - 10.23f) > 0.06f || Mathf.Abs(z - 40.328f) > 0.06f || Mathf.Abs(y - 8.78f) > 0.06f) continue;
          var m = new Matrix4x4(); for (int k = 0; k < 16; k++) m[k / 4, k % 4] = System.BitConverter.ToSingle(bytes, ini + 4 * k);
          System.Func<Matrix4x4, Bounds> Lim = (mm) => { var b = pc.Perto.bounds; var wb = new Bounds(mm.MultiplyPoint3x4(b.center), Vector3.zero); foreach (var cx in new[] { -1, 1 }) foreach (var cy in new[] { -1, 1 }) foreach (var cz in new[] { -1, 1 }) wb.Encapsulate(mm.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(cx, cy, cz)))); return wb; };
          var antes = Lim(m); m[0, 3] = 10.00f; m[2, 3] = 40.00f; var depois = Lim(m);
          sb.AppendLine($"[6] vaso {pc.Perto.name} ({ai.name} inst {i}): ({x:F3}; {y:F3}; {z:F3}) -> (10,000; {y:F3}; 40,000); limites {antes.min:F2}..{antes.max:F2} -> {depois.min:F2}..{depois.max:F2}; folga até a face interna norte (z 41,00) {41f - depois.max.z:F2} m e oeste (x 9,00) {depois.min.x - 9f:F2} m");
          if (aplicar) { System.Array.Copy(System.BitConverter.GetBytes(10.00f), 0, bytes, ini + 12, 4); System.Array.Copy(System.BitConverter.GetBytes(40.00f), 0, bytes, ini + 44, 4); mexeu = true; } } }
      if (mexeu) { var full = System.IO.Path.GetFullPath(cam); System.IO.File.Copy(full, "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/antes2/" + System.IO.Path.GetFileName(cam), true);
        System.IO.File.WriteAllBytes(full, bytes); AssetDatabase.ImportAsset(cam, ImportAssetOptions.ForceUpdate); ai.enabled = false; ai.enabled = true; sb.AppendLine($"    {cam} gravado e recarregado"); }
    }
  }

  // distância até a 1ª face do objeto (por nome) no sentido d; NaN se não achar
  static float Raio(Vector3 o, Vector3 d, string nome) {
    foreach (var h in Physics.RaycastAll(o, d, 20f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (h.collider.name == nome) return h.distance;
    return float.NaN; }
}

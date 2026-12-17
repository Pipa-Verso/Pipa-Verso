// T04_muros v3 (21/10/2026) — gerador ÚNICO dos muros/muretas/platibandas da Vila que eram planos/finos SEM colisão.
// v3 (2ª tentativa, depois da reprovação):
//  - campinho volta a ser o retângulo FECHADO original (sem as passagens que a v2 inventou), uma peça só, cantos arredondados;
//  - cantos com pilar viraram UMA varredura contínua (P6 em L, P13 em U): a capa não é mais cortada/encostada = sem sulco;
//  - a placa de 4 cm do muro do canteiro foi INTEGRADA ao volume do muro (faixa em relevo de 5 cm no próprio perfil);
//  - platibandas oeste dos telhados G82 e G107 (planos de espessura zero na Guias_meio_fio) refeitas sólidas, mesmas medidas
//    das outras 3 platibandas de cada laje (corpo 0,15 de concreto + capa de pedra 0,27 × 0,08), com colisor;
//  - Guias_meio_fio (só sobrava lixo: 12 triângulos de platibanda) APAGADA; NavMeshObstacles tirados; NavMesh da Vila refeito.
// ARG: simular | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "aplicar_malha";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Muros_T04";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/";
  const float CH_CAPA = 0.015f, CH_CORPO = 0.012f;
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
      new Cadeia { nome = "Muro_Campinho", fechado = true, w = 0.20f, y0 = 3f, y1 = 4.3f, yCapa = 4.24f, aba = 0.025f, p = XZ(22.1f, -7.9f, 51.9f, -7.9f, 51.9f, 23.9f, 22.1f, 23.9f) },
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

    // ---------- Guias_meio_fio: todo triângulo que sobrou tem que ser das platibandas oeste (x 8,79..9,06 / 17,79..18,06) ou do topo de parede escondido sob a laje
    var guias = rua.Find("Guias_meio_fio"); int gt = 0, gfora = 0;
    if (guias) { var gm = guias.GetComponent<MeshFilter>().sharedMesh; var gv = gm.vertices; var tt = gm.triangles; var M = guias.localToWorldMatrix;
      for (int i = 0; i < tt.Length; i += 3) { gt++; var ce = M.MultiplyPoint3x4((gv[tt[i]] + gv[tt[i + 1]] + gv[tt[i + 2]]) / 3f);
        bool ok = ce.z > 26.8f && ce.z < 41.2f && ((ce.y > 8.55f && ce.y < 9.4f && ce.x > 8.7f && ce.x < 15.2f) || (ce.y > 11.35f && ce.y < 12.2f && ce.x > 17.7f && ce.x < 26.2f)); if (!ok) { gfora++; sb.AppendLine($"  Guias tri fora: {ce:F2}"); } }
      sb.AppendLine($"Guias_meio_fio: {gt} triângulos, {gfora} fora das platibandas/telhados -> {(gfora == 0 ? "APAGAR o objeto inteiro" : "NÃO apagar")}"); }
    else sb.AppendLine("Guias_meio_fio já não existe");

    // ---------- nada entra em nada (colisores de terceiros dentro das caixas novas, menos chão, a própria casa nas platibandas e a raiz antiga)
    var velhaRaiz = vila.transform.Find("Vila_Muros_T04");
    string[] chao = { "inst24_1", "grama_obj", "terra_obj", "calcada_obj", "asfalto_obj", "Chao_grama", "Objeto_1_Marcas" };
    foreach (var it in itens) foreach (var bx in it.cols) {
      var hit = Physics.OverlapBox(bx.center + Vector3.up * 0.03f, bx.extents - Vector3.one * 0.03f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
        .Where(k => !chao.Any(n => k.name.StartsWith(n)) && !(velhaRaiz != null && k.transform.IsChildOf(velhaRaiz))).Select(k => P(k.transform).Replace("ReeloCityBairros/Bairro_Vila/", "")).Distinct().ToArray();
      if (hit.Length > 0) sb.AppendLine($"  encosta/entra {it.c.nome} caixa {bx.min:F2}..{bx.max:F2}: {string.Join(", ", hit)}");
    }
    if (!aplicar) { System.IO.File.WriteAllText(SAIDA + "v3_simular.txt", sb.ToString()); return "SIMULADO\n" + sb; }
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
    sb.AppendLine($"APLICADO v3: {itens.Count} peças em Bairro_Vila/Vila_Muros_T04; malhas em {caminho}; Guias_meio_fio e a v2 apagadas");
    if (ARG == "aplicar_malha") { // só a malha mudou (cantos em arco verdadeiro); colisores idênticos -> o NavMesh já refeito continua valendo
      EditorSceneManager.MarkSceneDirty(vila.scene); bool okm = EditorSceneManager.SaveScene(vila.scene); sb.AppendLine("NavMesh mantido (colisores iguais); cena salva=" + okm);
      System.IO.File.WriteAllText(SAIDA + "v3_aplicar_malha.txt", sb.ToString()); return sb.ToString(); }
    // ---------- NavMesh da Vila refeito (mesma surface/parâmetros), como r3_navmesh.cs
    var nav = GameObject.Find("Navegacao"); var surf = nav.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var velho = surf.navMeshData; var cnav = velho ? AssetDatabase.GetAssetPath(velho) : "Assets/PipaVerse/Cenas/NavMesh_ReeloCity_Novo.asset";
    var mor = GameObject.Find("Moradores"); if (mor) mor.SetActive(false); Physics.SyncTransforms(); var t0 = System.Diagnostics.Stopwatch.StartNew();
    try { surf.BuildNavMesh(); } finally { if (mor) mor.SetActive(true); }
    if (AssetDatabase.LoadAssetAtPath<Object>(cnav)) AssetDatabase.DeleteAsset(cnav); AssetDatabase.CreateAsset(surf.navMeshData, cnav); EditorUtility.SetDirty(surf);
    sb.AppendLine($"NavMesh da Vila refeito em {t0.Elapsed.TotalSeconds:F0} s -> {cnav}");
    EditorSceneManager.MarkSceneDirty(vila.scene); bool ok2 = EditorSceneManager.SaveScene(vila.scene); sb.AppendLine("cena salva=" + ok2);
    System.IO.File.WriteAllText(SAIDA + "v3_aplicar.txt", sb.ToString());
    return sb.ToString();
  }
  // distância até a 1ª face do objeto (por nome) no sentido d; NaN se não achar
  static float Raio(Vector3 o, Vector3 d, string nome) {
    foreach (var h in Physics.RaycastAll(o, d, 20f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (h.collider.name == nome) return h.distance;
    return float.NaN; }
}

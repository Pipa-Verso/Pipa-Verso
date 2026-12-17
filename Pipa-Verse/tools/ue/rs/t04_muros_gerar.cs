// T04_muros (21/10/2026) — gerador único dos muros/muretas da Vila que eram planos/finos SEM colisão.
// Origem: a malha Guias_meio_fio (Vila_Rua) trazia os muros do protótipo como faces soltas (0,12 m, faces faltando/invertidas,
// sem colisor, NavMesh passando por dentro). Este script:
//   1) gera cada muro como sólido fechado (todas as faces), quinas chanfradas (bevel), capa de granito com pingadeira chanfrada;
//   2) BoxCollider + NavMeshObstacle (carve, parado) em cada muro — jogador e NPC não atravessam;
//   3) troca a malha Guias_meio_fio por uma cópia SEM os muros (os restos de platibanda dos telhados ficam como estavam);
//   4) apaga as tampas planas soltas que fechavam os muros antigos (Objeto_58..61 postes 0,12, 68/69 placas azuis, 72/73 placas pretas);
//   5) salva a cena na mesma chamada. ARG: simular | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Muros_T04";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/";
  struct Muro { public string nome; public float x0, x1, z0, z1, y0, y1; public string mat; public bool capa; public bool col;
    public Muro(string n, float a, float b, float c, float d, float e, float f, string m = "pedra", bool cp = true, bool cl = true) { nome = n; x0 = a; x1 = b; z0 = c; z1 = d; y0 = e; y1 = f; mat = m; capa = cp; col = cl; } }
  const float E = 0.20f;            // espessura de alvenaria do muro do campinho (antes 0,12)
  const float VAO = 1.6f, VAOZ = 7.9f; // passagem no meio de cada lateral do campinho (entrada do campo; sem ela NPCs/pelada ficariam presos)
  static Muro[] Specs() => new[] {
    // A — campinho (gramado x 22..52, z -8..24, chão 3,0); face externa no mesmo lugar, 0,20 m para dentro
    new Muro("Muro_Campinho_Sul",   22f, 52f, -8f, -8f + E, 3f, 4.3f),
    new Muro("Muro_Campinho_Norte", 22f, 52f, 24f - E, 24f, 3f, 4.3f),
    new Muro("Muro_Campinho_Oeste_a", 22f, 22f + E, -8f + E, VAOZ - VAO / 2, 3f, 4.3f),
    new Muro("Muro_Campinho_Oeste_b", 22f, 22f + E, VAOZ + VAO / 2, 24f - E, 3f, 4.3f),
    new Muro("Muro_Campinho_Leste_a", 52f - E, 52f, -8f + E, VAOZ - VAO / 2, 3f, 4.3f),
    new Muro("Muro_Campinho_Leste_b", 52f - E, 52f, VAOZ + VAO / 2, 24f - E, 3f, 4.3f),
    // B — muro do fundo do canteiro de terra (0,80 × 2,20 m) + reboco 4 cm na face do campo
    new Muro("Muro_Canteiro_Fundo", 19f, 55f, -12f, -11.2f, 3f, 5.2f),
    new Muro("Muro_Canteiro_Fundo_Reboco", 19.5f, 54.5f, -11.2f, -11.16f, 3.4f, 4.8f, "reboco", false, true),
    // C — muretas do patamar 6 (0,40 × 0,90 m)
    new Muro("Mureta_P6_Oeste", -46.4f, -46f, -40f, -12f, 6f, 6.9f),
    new Muro("Mureta_P6_Sul_a", -46.4f, -30f, -40.4f, -40f, 6f, 6.9f),
    new Muro("Mureta_P6_Sul_b", -22f, -6f, -40.4f, -40f, 6f, 6.9f),
    // D — mureta em U do patamar 13 (0,40 × 1,00 m)
    new Muro("Mureta_P13_Fundo", -14f, 14f, -96.4f, -96f, 13f, 14f),   // entre os pilares de concreto Objeto_99/100_Laje (0,40 × 0,40, já sólidos)
    new Muro("Mureta_P13_Leste", 14f, 14.4f, -96f, -80f, 13f, 14f),
    new Muro("Mureta_P13_Oeste", -14.4f, -14f, -96f, -80f, 13f, 14f),
  };
  // caixas (mundo) dos componentes da Guias_meio_fio que eram muros — tirados da malha
  static Bounds[] MurosVelhos() => new[] {
    B(22, 52, 3, 4.3f, -8, 24), B(19, 55, 3, 5.2f, -12, -11.2f), B(19.5f, 54.5f, 3.4f, 4.8f, -11.19f, -11.15f),
    B(-46.4f, -30, 6, 6.9f, -40.4f, -12), B(-22, -6, 6, 6.9f, -40.4f, -40), B(-14.4f, 14.4f, 13, 14, -96.4f, -80) };
  static Bounds B(float x0, float x1, float y0, float y1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0) - Vector3.one * 0.02f, new Vector3(x1, y1, z1) + Vector3.one * 0.02f); return b; }
  static readonly string[] APAGAR = { "Objeto_58_Liso", "Objeto_59_Liso", "Objeto_60_Liso", "Objeto_61_Liso", "Objeto_68_Liso", "Objeto_69_Liso", "Objeto_72_Paredes", "Objeto_73_Paredes" };

  // ---------- malha: caixa com TODAS as arestas chanfradas (6 faces + 12 chanfros + 8 cantos), UV em metros (projeção de caixa)
  static void Caixa(List<Vector3> V, List<Vector3> N, List<Vector2> U, List<int> T, Vector3 c, Vector3 e, float ch) {
    ch = Mathf.Min(ch, e.x * 0.45f, e.y * 0.45f, e.z * 0.45f);
    var f = e - Vector3.one * ch;
    System.Action<Vector3[]> poli = (p) => {
      var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized; var cen = Vector3.zero; foreach (var q in p) cen += q; cen /= p.Length;
      if (Vector3.Dot(n, cen) < 0) { System.Array.Reverse(p); n = -n; }
      int b0 = V.Count; var an = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
      foreach (var q in p) { var w = q + c; V.Add(w); N.Add(n); U.Add(an.y >= an.x && an.y >= an.z ? new Vector2(w.x, w.z) : an.x >= an.z ? new Vector2(w.z, w.y) : new Vector2(w.x, w.y)); }
      for (int i = 1; i + 1 < p.Length; i++) { T.Add(b0); T.Add(b0 + i); T.Add(b0 + i + 1); }
    };
    for (int a = 0; a < 3; a++) for (int s = -1; s <= 1; s += 2) { // faces
      int b = (a + 1) % 3, k = (a + 2) % 3; var p = new Vector3[4]; int i = 0;
      foreach (var (sb, sk) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { var q = Vector3.zero; q[a] = s * e[a]; q[b] = sb * f[b]; q[k] = sk * f[k]; p[i++] = q; }
      poli(p); }
    for (int a = 0; a < 3; a++) { int b = (a + 1) % 3, k = (a + 2) % 3; // chanfros das arestas (paralelas ao eixo k)
      for (int sa = -1; sa <= 1; sa += 2) for (int sb = -1; sb <= 1; sb += 2) {
        var p = new Vector3[4]; Vector3 q;
        q = Vector3.zero; q[a] = sa * e[a]; q[b] = sb * f[b]; q[k] = -f[k]; p[0] = q;
        q = Vector3.zero; q[a] = sa * e[a]; q[b] = sb * f[b]; q[k] = f[k]; p[1] = q;
        q = Vector3.zero; q[a] = sa * f[a]; q[b] = sb * e[b]; q[k] = f[k]; p[2] = q;
        q = Vector3.zero; q[a] = sa * f[a]; q[b] = sb * e[b]; q[k] = -f[k]; p[3] = q;
        poli(p); } }
    for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) for (int sz = -1; sz <= 1; sz += 2) // cantos
      poli(new[] { new Vector3(sx * e.x, sy * f.y, sz * f.z), new Vector3(sx * f.x, sy * e.y, sz * f.z), new Vector3(sx * f.x, sy * f.y, sz * e.z) });
  }

  public static string Run() {
    var sb = new System.Text.StringBuilder(); bool aplicar = ARG == "aplicar";
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    var vila = GameObject.Find("ReeloCityBairros/Bairro_Vila"); var rua = vila.transform.Find("Vila_Rua");
    var guias = rua.Find("Guias_meio_fio").gameObject; var gmf = guias.GetComponent<MeshFilter>(); var gm = gmf.sharedMesh;
    var matPedra = guias.GetComponent<Renderer>().sharedMaterial;
    var matReboco = rua.Find("Objeto_72_Paredes") ? rua.Find("Objeto_72_Paredes").GetComponent<Renderer>().sharedMaterial : AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/tri_reboco_fec350_0.95_0.8_n.mat");
    var matGranito = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/FrentesPedra/R3_Granito.mat");
    sb.AppendLine($"materiais: pedra={matPedra?.name} reboco={matReboco?.name} granito={matGranito?.name}");
    if (!matPedra || !matReboco || !matGranito) return "ABORTADO: material faltando\n" + sb;

    // 1) nova Guias sem os muros
    var gv = gm.vertices; var guv = gm.uv; var gn = gm.normals; var gt = gm.triangles; var velhos = MurosVelhos(); var M = guias.transform.localToWorldMatrix;
    var ficam = new List<int>(); int tirados = 0;
    for (int i = 0; i < gt.Length; i += 3) { var ce = M.MultiplyPoint3x4((gv[gt[i]] + gv[gt[i + 1]] + gv[gt[i + 2]]) / 3f); if (velhos.Any(b => b.Contains(ce))) { tirados++; continue; } ficam.Add(gt[i]); ficam.Add(gt[i + 1]); ficam.Add(gt[i + 2]); }
    sb.AppendLine($"Guias_meio_fio: {gt.Length / 3} tris -> tira {tirados} (muros), ficam {ficam.Count / 3} (restos de platibanda nos telhados, fora do tópico)");

    // 2) muros novos
    var specs = Specs(); var malhas = new List<(Muro, Mesh, Vector3, Vector3)>();
    foreach (var s in specs) {
      var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>();
      float capaH = s.capa ? 0.06f : 0f, aba = 0.025f;
      var corpoMin = new Vector3(s.x0, s.y0 - 0.02f, s.z0); var corpoMax = new Vector3(s.x1, s.y1 - capaH, s.z1);
      Caixa(V, N, U, T0, (corpoMin + corpoMax) / 2, (corpoMax - corpoMin) / 2, s.mat == "reboco" ? 0.008f : 0.012f);
      Vector3 tMin = corpoMin, tMax = new Vector3(s.x1, s.y1, s.z1);
      if (s.capa) {
        bool longoX = (s.x1 - s.x0) >= (s.z1 - s.z0);
        var cMin = new Vector3(s.x0, s.y1 - capaH, s.z0); var cMax = new Vector3(s.x1, s.y1, s.z1);
        // aba de 2,5 cm para os dois lados da espessura; nas pontas só onde a ponta é livre (não encosta noutro muro)
        if (longoX) { cMin.z -= aba; cMax.z += aba; if (PontaLivre(specs, s, new Vector3(s.x0, 0, (s.z0 + s.z1) / 2))) cMin.x -= aba; if (PontaLivre(specs, s, new Vector3(s.x1, 0, (s.z0 + s.z1) / 2))) cMax.x += aba; }
        else { cMin.x -= aba; cMax.x += aba; if (PontaLivre(specs, s, new Vector3((s.x0 + s.x1) / 2, 0, s.z0))) cMin.z -= aba; else cMin.z += aba; if (PontaLivre(specs, s, new Vector3((s.x0 + s.x1) / 2, 0, s.z1))) cMax.z += aba; else cMax.z -= aba; }
        var V1 = new List<Vector3>(); var N1 = new List<Vector3>(); var U1 = new List<Vector2>(); var Tc = new List<int>();
        Caixa(V1, N1, U1, Tc, (cMin + cMax) / 2, (cMax - cMin) / 2, 0.015f);
        int b0 = V.Count; V.AddRange(V1); N.AddRange(N1); U.AddRange(U1); T1.AddRange(Tc.Select(x => x + b0));
        tMin = Vector3.Min(tMin, cMin); tMax = Vector3.Max(tMax, cMax);
      }
      var centro = (tMin + tMax) / 2; centro.y = s.y0;
      var m = new Mesh { name = s.nome }; m.SetVertices(V.Select(p => p - centro).ToList()); m.SetNormals(N); m.SetUVs(0, U);
      m.subMeshCount = s.capa ? 2 : 1; m.SetTriangles(T0, 0); if (s.capa) m.SetTriangles(T1, 1); m.RecalculateBounds(); m.RecalculateTangents();
      malhas.Add((s, m, centro, tMax - tMin));
      float esp = Mathf.Min(s.x1 - s.x0, s.z1 - s.z0);
      sb.AppendLine($"{s.nome}: corpo {s.x0:F2}..{s.x1:F2} x {s.z0:F2}..{s.z1:F2} y {s.y0:F2}..{s.y1:F2} espessura={esp:F2} m altura={s.y1 - s.y0:F2} tris={(T0.Count + T1.Count) / 3}");
    }
    // 3) checagem: o que ocupa o lugar dos muros novos (nada pode entrar em nada)
    var apagarSet = new HashSet<string>(APAGAR); var chaoOk = new[] { "inst24_1", "grama_obj", "terra_obj", "calcada_obj", "asfalto_obj", "Guias_meio_fio", "Chao_grama", "Objeto_1_Marcas" };
    foreach (var (s, m, c, tam) in malhas) {
      var cols = Physics.OverlapBox(c + Vector3.up * (tam.y / 2 + 0.03f), tam / 2 - Vector3.one * 0.03f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
        .Where(k => !chaoOk.Any(n => k.name.StartsWith(n)) && !apagarSet.Contains(k.name) && !k.name.StartsWith("Muro_") && !k.name.StartsWith("Mureta_")).Select(k => k.name).Distinct().ToArray();
      if (cols.Length > 0) sb.AppendLine($"  ATENCAO {s.nome} encosta/entra em: {string.Join(", ", cols)}");
    }
    if (!aplicar) { System.IO.File.WriteAllText(SAIDA + "simular.txt", sb.ToString()); return "SIMULADO\n" + sb; }

    // ---------- APLICAR
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity", "Muros_T04");
    var caminho = PASTA + "/Muros_T04.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(caminho)) AssetDatabase.DeleteAsset(caminho);
    var novaG = new Mesh { name = "Guias_meio_fio_semMuros" }; novaG.SetVertices(gv.ToList()); if (gn != null && gn.Length == gv.Length) novaG.SetNormals(gn.ToList()); if (guv != null && guv.Length == gv.Length) novaG.SetUVs(0, guv.ToList());
    novaG.SetTriangles(ficam, 0); novaG.RecalculateBounds();
    AssetDatabase.CreateAsset(novaG, caminho);
    foreach (var (s, m, c, tam) in malhas) AssetDatabase.AddObjectToAsset(m, caminho);
    AssetDatabase.SaveAssets();
    var raiz = vila.transform.Find("Vila_Muros_T04"); if (raiz) Object.DestroyImmediate(raiz.gameObject);
    var rgo = new GameObject("Vila_Muros_T04"); rgo.transform.SetParent(vila.transform, false); rgo.layer = guias.layer;
    var flags = GameObjectUtility.GetStaticEditorFlags(guias);
    foreach (var (s, m, c, tam) in malhas) {
      var go = new GameObject(s.nome); go.layer = guias.layer; go.transform.SetParent(rgo.transform, false); go.transform.position = c;
      go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>();
      mr.sharedMaterials = s.capa ? new[] { matPedra, matGranito } : new[] { s.mat == "reboco" ? matReboco : matPedra };
      var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, tam.y / 2, 0); bc.size = tam;
      var ob = go.AddComponent<UnityEngine.AI.NavMeshObstacle>(); ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.center = bc.center; ob.size = tam; ob.carving = true; ob.carveOnlyStationary = true;
      GameObjectUtility.SetStaticEditorFlags(go, flags);
    }
    gmf.sharedMesh = novaG; var gmc = guias.GetComponent<MeshCollider>(); if (gmc) gmc.sharedMesh = novaG;
    int apagados = 0; foreach (var n in APAGAR) { var t = rua.Find(n); if (t) { Object.DestroyImmediate(t.gameObject); apagados++; } }
    sb.AppendLine($"APLICADO: {malhas.Count} muros em Bairro_Vila/Vila_Muros_T04, malhas em {caminho}, Guias trocada, {apagados} tampas planas apagadas");
    EditorSceneManager.MarkSceneDirty(vila.scene); bool ok = EditorSceneManager.SaveScene(vila.scene);
    sb.AppendLine("cena salva=" + ok);
    System.IO.File.WriteAllText(SAIDA + "aplicar.txt", sb.ToString());
    return sb.ToString();
  }
  static readonly string[] CHAO = { "inst24_1", "grama_obj", "terra_obj", "calcada_obj", "asfalto_obj", "Guias_meio_fio", "Chao_grama", "Objeto_1_Marcas" };
  static bool PontaLivre(Muro[] specs, Muro s, Vector3 p) {
    // encosta em algo sólido já existente (ex.: pilar de concreto)? então a capa não passa da ponta
    var meio = new Vector3((s.x0 + s.x1) / 2, (s.y0 + s.y1) / 2, (s.z0 + s.z1) / 2); var fora = new Vector3(p.x - meio.x, 0, p.z - meio.z).normalized;
    var q = new Vector3(p.x, (s.y0 + s.y1) / 2, p.z) + fora * 0.04f;
    if (Physics.OverlapBox(q, new Vector3(0.02f, 0.2f, 0.02f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Any(k => !CHAO.Any(n => k.name.StartsWith(n)) && !APAGAR.Contains(k.name))) return false;
    foreach (var o in specs) { if (o.nome == s.nome || !o.capa) continue; if (p.x >= o.x0 - 0.01f && p.x <= o.x1 + 0.01f && p.z >= o.z0 - 0.01f && p.z <= o.z1 + 0.01f && Mathf.Abs(o.y0 - s.y0) < 0.1f) return false; }
    return true;
  }
}

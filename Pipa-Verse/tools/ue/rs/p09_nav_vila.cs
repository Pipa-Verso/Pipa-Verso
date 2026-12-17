// 23/11/2026 (P09 animais flutuando): NavMesh da Vila e da Praça do Vento. FORA DO PLAY. @ARG@ =
//   "medir <Vila|PracaVento> <cena|recursos>"  SÓ LÊ. Carrega SÓ aquele NavMesh e mede, triângulo por triângulo, a altura do NavMesh
//        acima do CHÃO REAL (colisor do cenário logo abaixo do centro do triângulo, sem moradores/jogador/pipa/corpo físico).
//        "cena" = NavMeshSurface da cena (Navegacao / Navegacao_PracaVento, refeitos em 16/11 pelo o12l_nav2);
//        "recursos" = Resources/NavMeshBairros/<b>.asset (Vila 11/11, PracaVento 13/11) — o que o PovoarCidade carrega no Play.
//        Grava tools/pedidos_2026-11-23/p09_animais_flutuando/medidas/nav_<b>_<fonte>.txt. Devolve as superfícies da cena no fim.
//   "assar <Vila|PracaVento>"  REFAZ Resources/NavMeshBairros/<b>.asset com a cena de hoje, juntando as duas receitas que valem:
//        Editor/NavMeshBairros.Assar (áreas Rua/Faixa, cobertura fora, voxel Vila 0,15 / outros 0,2, tile 256) +
//        o12l_nav2 de 16/11 (prédios LP_ não andáveis + caixa maciça não andável no miolo de cada casa, 0,6 m para dentro).
//        Cópia de antes em tools/pedidos_2026-11-23/p09_animais_flutuando/antes/nav/. Precisa da tools/.trava_unity. Não grava a cena.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using Unity.AI.Navigation; using System.Linq; using System.Text; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@";
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/";
  static readonly int MASC = PipaVerse.Tri.MascaraCenario & ~(1 << 13);

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var a = ARG.Split(' ');
    if (a.Length < 2) return "uso: medir <bairro> <cena|recursos> | assar <Vila|PracaVento>";
    if (a[0] == "assar" && a[1] != "Vila" && a[1] != "PracaVento") return "assar só Vila|PracaVento";
    if (a[0] == "medir") return Medir(a[1], a.Length > 2 ? a[2] : "recursos");
    if (a[0] == "assar") return Assar(a[1], a.Length > 2 && a[2] == "leve");
    if (a[0] == "rodada") return Rodada(a[1], a.Skip(2).ToArray());
    return "arg?";
  }

  static NavMeshSurface Superficie(string b) => Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None)
      .FirstOrDefault(s => s.name == (b == "Vila" ? "Navegacao" : "Navegacao_PracaVento"));

  static string Medir(string b, string fonte) {
    NavMeshData d = fonte == "cena" ? Superficie(b)?.navMeshData : AssetDatabase.LoadAssetAtPath<NavMeshData>($"Assets/PipaVerse/Resources/NavMeshBairros/{b}.asset");
    if (d == null) return "ERRO: NavMeshData não achado " + b + " " + fonte;
    var sups = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None).ToList();
    NavMesh.RemoveAllNavMeshData(); var inst = NavMesh.AddNavMeshData(d);
    var sb = new StringBuilder(); var hits = new RaycastHit[16];
    int n = 0, semChao = 0, a5 = 0, a10 = 0, a30 = 0, ab10 = 0; double soma = 0; var piores = new List<(float g, Vector3 p, string c)>();
    // regiões dos bichos da mata (FaunaMataPontos): mata/fundo x −160..200 z −280..−140; margem x −200..30 z −280..−150
    int nM = 0, m10 = 0; float maxM = 0f;
    try {
      Physics.SyncTransforms();
      var tri = NavMesh.CalculateTriangulation(); var v = tri.vertices; var id = tri.indices;
      for (int i = 0; i + 2 < id.Length; i += 3) {
        var c = (v[id[i]] + v[id[i + 1]] + v[id[i + 2]]) / 3f;
        // a altura que o AGENTE usa é a da malha de detalhe (SamplePosition), não a do polígono grosso do CalculateTriangulation
        if (NavMesh.SamplePosition(c, out var hs, 1.5f, NavMesh.AllAreas)) c = hs.position; else continue;
        int k = Physics.RaycastNonAlloc(c + Vector3.up * 0.5f, Vector3.down, hits, 3f, MASC, QueryTriggerInteraction.Ignore);
        float y = float.NegativeInfinity; string nome = "";
        for (int j = 0; j < k; j++) if (hits[j].point.y > y) { y = hits[j].point.y; nome = hits[j].collider.name; }
        n++;
        if (nome == "") { semChao++; continue; }
        float g = c.y - y; soma += g;
        if (g > 0.05f) a5++; if (g > 0.10f) a10++; if (g > 0.30f) a30++; if (g < -0.10f) ab10++;
        bool mata = c.z > -285f && c.z < -135f && c.x > -205f && c.x < 205f;
        if (mata) { nM++; if (g > 0.10f) m10++; if (g > maxM) maxM = g; }
        if (g > 0.10f) { piores.Add((g, c, nome)); if (piores.Count > 400) { piores = piores.OrderByDescending(x => x.g).Take(200).ToList(); } }
      }
    } finally {
      NavMesh.RemoveNavMeshData(inst);
      foreach (var s in sups) if (s != null && s.navMeshData != null) { s.RemoveData(); s.AddData(); }
    }
    sb.AppendLine($"P09 NavMesh {b} ({fonte}: {AssetDatabase.GetAssetPath(d)}) — altura do NavMesh acima do chão real, por triângulo (centro, altura do agente = SamplePosition)");
    sb.AppendLine($"triângulos {n}; sem colisor embaixo (3,5 m) {semChao}; média {(n - semChao > 0 ? soma / (n - semChao) : 0):F3} m");
    sb.AppendLine($"acima do chão: >5 cm {a5}; >10 cm {a10}; >30 cm {a30}; abaixo >10 cm {ab10}");
    sb.AppendLine($"região dos bichos da mata/margem: {nM} triângulos; >10 cm {m10}; máx {maxM:F3} m");
    sb.AppendLine("PIORES (altura | x y z | colisor do chão):");
    foreach (var p in piores.OrderByDescending(x => x.g).Take(40)) sb.AppendLine($"  {p.g:F3} | {p.p.x:F1} {p.p.y:F2} {p.p.z:F1} | {p.c}");
    var txt = sb.ToString();
    System.IO.Directory.CreateDirectory(pasta + "medidas"); System.IO.File.WriteAllText(pasta + $"medidas/nav_{b}_{fonte}.txt", txt);
    return txt.Length > 1500 ? txt.Substring(0, 1500) : txt;
  }

  // 24/11 (pós-queda, lei "carregar por partes"): UMA chamada curta — abre a cena-fonte só no editor (fora do Play), assa SÓ o bairro
  // no modo leve (voxel 0,15, sem malha de altura: 5 s medidos às 10:24; a altura dos bichos vem do ApoioNoChao, não do NavMesh), mede
  // e volta para a Abertura (a cena grande sai da memória). Quem chama confere a memória antes e reinicia o editor se passar de 7 GB.
  static string Rodada(string b, string[] soMedir) {
    var c = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
    if (c.isDirty) return "ERRO: cena com mudança não gravada: " + c.path;
    var t0 = System.Diagnostics.Stopwatch.StartNew();
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
    string r1 = Assar(b, true); string r2 = Medir(b, "recursos");
    foreach (var m in soMedir) r2 += " || " + string.Join(" / ", Medir(m, "recursos").Split((char)10).Skip(1).Take(2));   // "antes" dos outros bairros pelo NavMesh deles (só lê)
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity");
    long mem = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
    return r1 + " | " + string.Join(" / ", r2.Split((char)10).Skip(1).Take(3)) + " ... (medidas/nav_" + b + "_recursos.txt) | volta à Abertura; " + t0.Elapsed.TotalSeconds.ToString("F0") + " s; memória reservada " + mem + " MB";
  }

  static string Assar(string b, bool leve) {
    if (!System.IO.Directory.Exists("D:/Pipa Verse/Pipa-Verse/tools/.trava_unity")) return "ERRO: sem tools/.trava_unity";
    var bt = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
    var dic = (Dictionary<string, (Vector3 centro, Vector2 meia)>)bt.GetField("Bairros").GetValue(null); var (c, m) = dic[b];
    const BindingFlags SF = BindingFlags.NonPublic | BindingFlags.Static;
    var ehRua = (System.Func<string, bool>)System.Delegate.CreateDelegate(typeof(System.Func<string, bool>), bt.GetMethod("EhRua", SF));
    var ehCob = (System.Func<string, bool>)System.Delegate.CreateDelegate(typeof(System.Func<string, bool>), bt.GetMethod("EhCobertura", SF));
    var travessias = (List<(Vector3 c, Vector3 dir)>)bt.GetMethod("CaixasTravessia", SF).Invoke(null, null);
    var pistas = (List<(Vector3 c, Quaternion r, Vector3 tam)>)bt.GetMethod("CaixasPista", SF).Invoke(null, null);
    int AREA_RUA = PipaVerse.NavegacaoNpc.AREA_RUA, AREA_FAIXA = PipaVerse.NavegacaoNpc.AREA_FAIXA;
    float FX_L = (float)bt.GetField("FAIXA_MEIA_LARG").GetValue(null), FX_C = (float)bt.GetField("FAIXA_COMPR").GetValue(null);
    var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = leve ? 0.15f : 0.12f; cfg.overrideTileSize = true; cfg.tileSize = 256;
    cfg.buildHeightMesh = !leve;   // leve: sem malha de altura (25 min → 5 s); o completo: voxel 0,12 + malha de altura, como a Navegacao_PracaVento da cena
    var lim = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
    var cam = $"Assets/PipaVerse/Resources/NavMeshBairros/{b}.asset";
    var antes = pasta + "antes/nav"; System.IO.Directory.CreateDirectory(antes);
    if (!System.IO.File.Exists(antes + $"/{b}.asset")) { System.IO.File.Copy(cam, antes + $"/{b}.asset"); System.IO.File.Copy(cam + ".meta", antes + $"/{b}.asset.meta"); }   // nunca sobrescreve a cópia de antes
    var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
    var t0 = System.Diagnostics.Stopwatch.StartNew(); int nRua = 0, nCob = 0, nLp = 0, caixas = 0, nPi = 0, nFx = 0, nPedra = 0; var fontes = new List<NavMeshBuildSource>();
    try {
      Physics.SyncTransforms();
      var marcas = new List<NavMeshBuildMarkup>();
      foreach (var col in Physics.OverlapBox(lim.center, lim.extents, Quaternion.identity, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
        var n = col.name.ToLowerInvariant();
        if (ehRua(n)) { marcas.Add(new NavMeshBuildMarkup { root = col.transform, overrideArea = true, area = AREA_RUA }); nRua++; }
        else if (ehCob(n)) { marcas.Add(new NavMeshBuildMarkup { root = col.transform, overrideArea = true, area = 1 }); nCob++; }
        // 24/11 (P09, Play: capivara passou 17,5 cm por dentro de uma pedra da margem): as pedras do lago NÃO são andáveis
        else if (n.Contains("pedras_lago") || n.StartsWith("pedra_lago")) { marcas.Add(new NavMeshBuildMarkup { root = col.transform, overrideArea = true, area = 1 }); nPedra++; }
      }
      foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (lg.name.StartsWith("LP_")) { marcas.Add(new NavMeshBuildMarkup { root = lg.transform, overrideArea = true, area = 1 }); nLp++; }
      NavMeshBuilder.CollectSources(lim, PipaVerse.Tri.MascaraCenario, NavMeshCollectGeometry.PhysicsColliders, 0, marcas, fontes);
      foreach (var (p, r, tam) in pistas) { if (!lim.Contains(p + Vector3.up)) continue; fontes.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, area = AREA_RUA, transform = Matrix4x4.TRS(p, r, Vector3.one), size = tam }); nPi++; }
      foreach (var (p, d) in travessias) { if (!lim.Contains(p + Vector3.up)) continue; fontes.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, area = AREA_FAIXA, transform = Matrix4x4.TRS(p, Quaternion.LookRotation(d), Vector3.one), size = new Vector3(FX_L * 2f, 4f, FX_C) }); nFx++; }
      // o12l_nav2 (16/11): miolo de cada casa = caixa maciça não andável (a faixa da porta, por fora, continua)
      var casas = new List<Transform>();
      foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
        if (t.name.StartsWith("CasaNova_") && (t.parent == null || !t.parent.name.StartsWith("CasaNova_"))) casas.Add(t);
        if (t.name == "Vila_Casas" && t.parent != null && t.parent.name == "Bairro_Vila") foreach (Transform k in t) casas.Add(k); }
      foreach (var h in casas) {
        var cols = h.GetComponentsInChildren<Collider>().Where(x => !x.isTrigger && x.enabled && x.bounds.size.y > 2f).ToList(); if (cols.Count == 0) continue;
        var bb = cols[0].bounds; foreach (var x in cols) bb.Encapsulate(x.bounds); if (!bb.Intersects(lim)) continue;
        var tam = new Vector3(bb.size.x - 1.2f, bb.size.y, bb.size.z - 1.2f); if (tam.x < 0.5f || tam.z < 0.5f) continue;
        fontes.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = Matrix4x4.TRS(bb.center, Quaternion.identity, Vector3.one), size = tam, area = 1 }); caixas++;
      }
      var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, lim, Vector3.zero, Quaternion.identity); dados.name = b;
      AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(dados, cam); AssetDatabase.SaveAssets();
    } finally { if (mor != null) mor.SetActive(estava); }
    return $"{b}: {fontes.Count} fontes ({nRua} pista, {nCob} cobertura, {nPedra} pedras do lago, {nLp} LP_, {nPi} caixas de pista, {nFx} travessias, {caixas} casas não andáveis), voxel {cfg.voxelSize}, {t0.Elapsed.TotalSeconds:F0}s -> {cam}";
  }
}

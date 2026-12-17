// t18 PROVA4 (rodada4 13/11 03:05): na prova3 as fotos antes/depois saíram iguais — às 10h30, de frente para a casa e com o sol nas costas
// não há reflexo; o defeito do print era contra o sol baixo (o sol aparece no quadro), olhar rasante. Agora: 17h10, câmera do lado oposto ao
// sol olhando PARA o sol através da casa (reflexo especular rasante), a 60 e 30 m. Saída prova4.txt / fotos/prova4_*.
// t18 PROVA3 (rodada3 13/11 02:00) — roda DENTRO de um Play já aberto com a cidade (não entra/sai do Play, não grava .cs, não troca save).
// Por que a prova2 não serviu: as fotos não mostravam a peça certa (vista fixa por coordenada: casas/grades fora do quadro, uma foto
// virada para outro lado) e o cartão "Clique para jogar" tapava o centro (a prova2 rodava no EditorApplication.update, que não consegue
// esconder o cartão antes do desenho). Agora, numa corrotina do Jogo:
//  1) CONFERE que os renderers da cidade usam os .mat corrigidos (instância do asset) e não cópias — e lê os valores que estão na tela;
//  2) acha as peças-alvo pelo MATERIAL (não por coordenada), escolhe um ponto com chão, cápsula livre e linha de visão até a peça, e
//     mira a câmera do jogo nela (Jogo.ConferirOlhar) — de perto e de longe (rasante, onde o espelho aparecia);
//  3) fotos ANTES (valores antigos só na memória) e DEPOIS (valores novos, gravados) no mesmo ponto, cartão escondido, diálogo fechado;
//  4) termina com o jogador em chão seco (372; 300). Saída: D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/prova3.txt (linha FIM) e D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/fotos/prova3_*.png
using UnityEngine; using UnityEditor; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO;
using System.Linq; using System.Reflection; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/";
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static StringBuilder log = new StringBuilder();
  static void L(string s) { log.AppendLine($"{System.DateTime.Now:HH:mm:ss} {s}"); File.WriteAllText(DIR + "prova4.txt", log.ToString()); }
  const int MASK = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
  // material: caminho -> (propMet, propRough, metAntigo, roughAntigo, texAntiga(guid ou "-"), metNovo, roughNovo, tiraTex)
  sealed class Mat { public Material m; public string pMet, pRou; public float met0, rou0, met1, rou1; public Texture tex0; public bool tira; }
  static List<Mat> mats = new List<Mat>();
  static void Valores(bool novo) { foreach (var x in mats) { x.m.SetFloat(x.pMet, novo ? x.met1 : x.met0); x.m.SetFloat(x.pRou, novo ? x.rou1 : x.rou0);
      if (x.m.HasProperty("metallicRoughnessTexture")) { if (novo && x.tira) x.m.SetTexture("metallicRoughnessTexture", null); else if (!novo && x.tex0) x.m.SetTexture("metallicRoughnessTexture", x.tex0); }
      if (novo) EditorUtility.SetDirty(x.m); }
    if (novo) AssetDatabase.SaveAssets(); }
  const string C = "Assets/PipaVerse/Cenario/CasasNovas/Comprimido/Praca_Casa1/", V = "Assets/PipaVerse/Cenario/CasasNovas/Materiais/";
  static readonly Dictionary<string, float[]> M = new Dictionary<string, float[]> {
    { C + "Wall_001_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Material_001_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { C + "Material_003_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Material_004_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { C + "material_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Concrete_compr.mat", new[] { 0f, 0.2f, 0f, 0.9f } },
    { C + "Root_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Tile_compr.mat", new[] { 0f, 0.2f, 0f, 0.5f } },
    { C + "Roof_compr.mat", new[] { 0f, 0.35f, 0f, 0.7f } }, { C + "Tanque_001_compr.mat", new[] { 0f, 0.29f, 0f, 0.5f } },
    { C + "Fer_forgé_compr.mat", new[] { 0.49f, 0.17f, 0f, 0.55f } },
    { V + "Praca_Casa1_v1.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { V + "Praca_Casa1_v2.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { V + "Praca_Casa1_v3.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { V + "Praca_Casa1_v4.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { V + "Praca_Casa1_v5.mat", new[] { 0f, 0.2f, 0f, 0.85f } } };
  static readonly (string, string)[] ALVOS = { ("parede_branca", "Wall_001"), ("parede_cor", "Praca_Casa1_v"), ("gradil", "Fer_forg") };
  static readonly float[] DISTS = { 60f, 30f };   // longe (rasante, onde virava espelho) e perto
  static void Carregar() { mats.Clear(); foreach (var kv in M) { var m = AssetDatabase.LoadAssetAtPath<Material>(kv.Key); if (!m) { L("FALTA " + kv.Key); continue; }
      bool g = m.HasProperty("metallicFactor"); mats.Add(new Mat { m = m, pMet = g ? "metallicFactor" : "_Metallic", pRou = g ? "roughnessFactor" : "_Smoothness",
        met0 = kv.Value[0], rou0 = g ? kv.Value[1] : 1f - kv.Value[1], met1 = kv.Value[2], rou1 = g ? kv.Value[3] : 1f - kv.Value[3] }); } }

  static bool FecharDialogos() { bool ab = false; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; } return ab; }
  static void SemCartao() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var st = typeof(PipaVerse.UI.HudUI).GetField("start", BF)?.GetValue(hud) as Component; if (st) st.gameObject.SetActive(false); }
  static Transform Raiz(Renderer r) { var t = r.transform; while (t.parent != null) { var rs = t.parent.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); if (b.size.magnitude > 45f) break; t = t.parent; } return t; }
  static Bounds Caixa(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); return b; }
  // ponto com chão, cápsula livre e vista para a peça a ~dist m; ang = ângulos tentados (graus) em volta da normal provável
  static bool Lugar(Transform raiz, Bounds alvo, float dist, out Vector3 pe) {
    var c = Caixa(raiz).center; var dirC = alvo.center - c; dirC.y = 0; if (dirC.sqrMagnitude < 0.01f) dirC = Vector3.forward; dirC.Normalize();
    var sol = RenderSettings.sun; if (!sol) foreach (var lz in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (lz.type == LightType.Directional && (!sol || lz.intensity > sol.intensity)) sol = lz;
    if (sol) { var f = sol.transform.forward; f.y = 0; if (f.sqrMagnitude > 0.001f) dirC = f.normalized; }   // câmera do lado de lá da luz: olha PARA o sol
    foreach (var ang in new[] { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 90f, -90f, 180f }) {
      var d = Quaternion.Euler(0, ang, 0) * dirC; var q = alvo.center + d * dist;
      if (!Physics.Raycast(new Vector3(q.x, alvo.center.y + 60f, q.z), Vector3.down, out var h, 140f, MASK, QueryTriggerInteraction.Ignore)) continue;
      q = h.point; if (q.y > alvo.min.y + 3f || q.y < alvo.min.y - 6f) continue;   // em cima de telhado/fora do nível da rua
      if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.6f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
      var olho = q + Vector3.up * 1.6f; var v = alvo.center - olho;
      if (Physics.Raycast(olho, v.normalized, out var hv, v.magnitude, MASK, QueryTriggerInteraction.Ignore) && !hv.collider.transform.IsChildOf(raiz) && hv.distance < v.magnitude - 2.5f) continue;
      pe = q + Vector3.up * 0.05f; return true; }
    pe = default; return false; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual; if (!jogo || !jog) return "ERRO: cidade não carregada";
    log.Clear(); Directory.CreateDirectory(DIR + "fotos");
    if (FecharDialogos()) { L("ABORTADO: diálogo continua aberto"); return "ABORTADO: diálogo aberto"; }
    Carregar(); L($"t18 prova4: {mats.Count} materiais carregados do disco");
    jogo.StartCoroutine(Tudo(jogo, jog));
    return "t18 prova4 rodando (~2 min); fim = linha FIM em " + DIR + "prova4.txt";
  }
  static IEnumerator Tudo(PipaVerse.Jogo jogo, PipaVerse.Jogador jog) {
    var olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BF); var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BF);
    float h0 = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(17.15f);
    // 1) quem usa o quê
    var todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None); var set = new HashSet<Material>(mats.Select(x => x.m));
    var nomes = new HashSet<string>(mats.Select(x => x.m.name)); int usaAsset = 0, copia = 0; var exemplos = new List<string>();
    foreach (var r in todos) foreach (var m in r.sharedMaterials) { if (!m) continue; if (set.Contains(m)) usaAsset++;
        else if (nomes.Contains(m.name.Replace(" (Instance)", ""))) { copia++; if (exemplos.Count < 5) exemplos.Add($"{r.name}:{m.name}#{m.GetInstanceID()}"); } }
    L($"renderers (slots) com o .mat do asset: {usaAsset}; com CÓPIA de mesmo nome (não recebem a correção): {copia} {string.Join(" ", exemplos)}");
    foreach (var x in mats.Take(4)) L($"  valor gravado no disco {x.m.name}: {x.pMet}={x.m.GetFloat(x.pMet):F2} {x.pRou}={x.m.GetFloat(x.pRou):F2}");
    // 2) alvos pelo material
    var alvos = new List<(string nome, Renderer r, Transform raiz)>();
    foreach (var (rot, chave) in ALVOS) {
      var cand = todos.Where(r => r.enabled && r.sharedMaterials.Any(m => m && set.Contains(m) && m.name.StartsWith(chave))).OrderBy(r => (r.bounds.center - jog.Posicao).sqrMagnitude).ToList();
      if (cand.Count == 0) { L($"alvo {rot}: nenhum renderer carregado com {chave}"); continue; }
      alvos.Add((rot, cand[0], Raiz(cand[0]))); L($"alvo {rot}: {cand[0].name} (raiz {Raiz(cand[0]).name}) em {cand[0].bounds.center:F1}, {cand.Count} renderers com {chave}"); }
    // 3) fotos antes/depois em cada ponto
    var pontos = new List<(string n, Vector3 pe, Vector3 mira)>();
    foreach (var (nome, r, raiz) in alvos) foreach (var dist in DISTS) {
      if (Lugar(raiz, r.bounds, dist, out var pe)) pontos.Add(($"{nome}_{dist:0}m", pe, r.bounds.center)); else L($"  {nome}: sem lugar livre a {dist} m"); }
    foreach (var fase in new[] { "antes", "depois" }) {
      Valores(fase == "depois"); L($"materiais {(fase == "depois" ? "NOVOS (gravados no .mat)" : "ANTIGOS (só na memória)")}");
      foreach (var (n, pe, mira) in pontos) {
        jog.Teleportar(pe); for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) { if (FecharDialogos()) { L("ABORTADO: diálogo reabriu"); yield break; } olhar.Invoke(jogo, new object[] { mira, false, 3.2f }); yield return null; }
        olhar.Invoke(jogo, new object[] { mira, false, 3.2f }); yield return null; SemCartao();   // depois do Update do HUD, antes do desenho
        yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); var arq = DIR + $"fotos/prova4_{fase}_{n}.png";
        File.WriteAllBytes(arq, tx.EncodeToPNG()); Object.Destroy(tx);
        L($"{fase} {n}: jogador {jog.Posicao:F1} mira {mira:F1} batches={UnityStats.batches} setpass={UnityStats.setPassCalls} tris={UnityStats.triangles} -> {arq}"); } }
    fim.Invoke(jogo, null); PipaVerse.CicloDiaNoite.DefinirHora(h0);
    var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f, MASK, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y + 0.05f;
    jog.Teleportar(seco); L($"FIM — jogador em chão seco {jog.Posicao:F1}");
  }
}

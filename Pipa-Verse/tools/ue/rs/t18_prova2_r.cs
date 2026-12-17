// t18 PROVA2 (rodada2 12/11 23:59): a prova 1 (22:1x) tirou as 8 fotos com o diálogo do Digo aberto (câmera presa no Digo = fotos inválidas).
// Agora fecha o diálogo a cada passo (ABORTA se não fechar), esconde o cartão 'Clique para jogar', termina em chão seco x=372 z=300. prova2.txt, fotos prova2_*.
// t18 (12/11/2026) — PROVA dentro de um Play JÁ aberto com a cidade carregada (não entra nem sai do Play, não grava .cs, não mexe no save).
// "As malhas das casas estão bugando conforme a distância": as casas Praca_Casa1 (Quadras_T07/Praça, x 588–640) tinham parede com
// roughness 0,2 (espelho) e gradil "Fer forgé" cromado (metálico 0,49 / rough 0,17) → de longe, em ângulo rasante, viravam metal espelhado.
// O que faz (sozinho, ~45 s, pelo EditorApplication.update):
//  1) hora 10:30; 2) materiais com os valores ANTIGOS (os do .glb) → 4 fotos (rua 15–160 m, meio da rua, rua longe, perto 14 m)
//  3) materiais com os valores NOVOS (t18cd_materiais.cs) + AssetDatabase.SaveAssets (a correção fica gravada no .mat) → as mesmas 4 fotos.
// Fotos: tools/agentes_12-11/t18_casas_distancia/fotos/prova_{antes|depois}_*.png; números (batches, setpass, tris, fps): prova.txt.
// Chamar de novo depois de ~50 s devolve o conteúdo de prova.txt.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/";
  const string C = "Assets/PipaVerse/Cenario/CasasNovas/Comprimido/Praca_Casa1/", V = "Assets/PipaVerse/Cenario/CasasNovas/Materiais/";
  // material: (met antigo, rough antigo, met novo, rough novo)
  static readonly Dictionary<string, float[]> M = new Dictionary<string, float[]> {
    { C + "Wall_001_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Material_001_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { C + "Material_003_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Material_004_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { C + "material_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Concrete_compr.mat", new[] { 0f, 0.2f, 0f, 0.9f } },
    { C + "Root_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Tile_compr.mat", new[] { 0f, 0.2f, 0f, 0.5f } },
    { C + "Roof_compr.mat", new[] { 0f, 0.35f, 0f, 0.7f } }, { C + "Tanque_001_compr.mat", new[] { 0f, 0.29f, 0f, 0.5f } },
    { C + "Fer_forgé_compr.mat", new[] { 0.49f, 0.17f, 0f, 0.55f } },
    { V + "Praca_Casa1_v1.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { V + "Praca_Casa1_v2.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { V + "Praca_Casa1_v3.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { V + "Praca_Casa1_v4.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { V + "Praca_Casa1_v5.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
  };
  // nome, x, z, direção (graus; 0 = −Z, 90 = +X), pitch (rad). Rua de asfalto em x = 620, casas Praca_Casa1 em x = 604 (frente +X).
  static readonly (string n, float x, float z, float dir, float pitch)[] P = {
    ("A_rua_15a160m", 620, -50, 195, 0.05f), ("B_rua_meio", 620, 0, 195, 0.05f), ("C_rua_longe", 620, -55, 180, 0.02f), ("D_perto_14m", 619, 12, 270, 0.12f) };
  static int passo; static double t; static StringBuilder log;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    if (File.Exists(DIR + "prova2.txt") && File.ReadAllText(DIR + "prova2.txt").Contains("FIM") && (System.DateTime.Now - File.GetLastWriteTime(DIR + "prova2.txt")).TotalMinutes < 5)
      return File.ReadAllText(DIR + "prova2.txt");
    if (!PipaVerse.Jogador.Atual) return "ERRO: sem jogador (cidade não carregada?)";
    if (FecharDialogos()) return "ABORTADO: diálogo continua aberto";
    Directory.CreateDirectory(DIR + "fotos");
    log = new StringBuilder($"t18 prova {System.DateTime.Now:HH:mm:ss}\n");
    PipaVerse.CicloDiaNoite.DefinirHora(10.5f);
    Materiais(false);
    passo = 0; t = EditorApplication.timeSinceStartup + 4;
    Ir(P[0]);
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "prova iniciada (~45 s); chame de novo para o resultado (prova2.txt)";
  }
  static void Materiais(bool novo) {
    int n = 0;
    foreach (var kv in M) { var m = AssetDatabase.LoadAssetAtPath<Material>(kv.Key); if (!m) { log.AppendLine("FALTA " + kv.Key); continue; }
      m.SetFloat("metallicFactor", novo ? kv.Value[2] : kv.Value[0]); m.SetFloat("roughnessFactor", novo ? kv.Value[3] : kv.Value[1]); EditorUtility.SetDirty(m); n++; }
    if (novo) AssetDatabase.SaveAssets();
    log.AppendLine((novo ? "materiais NOVOS (gravados)" : "materiais ANTIGOS (só para as fotos de antes)") + $": {n}");
  }
  static void Ir((string n, float x, float z, float dir, float pitch) p) {
    var jog = PipaVerse.Jogador.Atual; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    jog.GetComponent<PipaVerse.Mergulho>()?.Cancelar();
    var af = jog.GetComponent<PipaVerse.Afundar>(); if (af) { af.GetType().GetField("ativo", BF)?.SetValue(af, false); af.GetType().GetField("saindo", BF)?.SetValue(af, -1f); }
    typeof(PipaVerse.Jogador).GetMethod("SairDaAgua", BF)?.Invoke(jog, null);
    jog.FimPoseCena(); jog.PesoCena = 1f; jog.congelado = false;
    var alvo = new Vector3(p.x, 0, p.z);
    if (Physics.Raycast(alvo + Vector3.up * 6f, Vector3.down, out var h, 20f, ~0, QueryTriggerInteraction.Ignore)) alvo.y = h.point.y + 0.05f;
    jog.Teleportar(alvo); Virar(p);
  }
  static void Virar((string n, float x, float z, float dir, float pitch) p) { FecharDialogos(); SemCartao();
    var jog = PipaVerse.Jogador.Atual; float yaw = p.dir * Mathf.Deg2Rad;
    jog.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw)), Vector3.up);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!jogo) return;
    var f = typeof(PipaVerse.Jogo).GetField("rig", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    if (f?.GetValue(jogo) is PipaVerse.CameraRig rig) { rig.yaw = yaw; rig.pitch = p.pitch; }
  }
  static bool FecharDialogos() { bool ab = false; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; } return ab; }
  static void SemCartao() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var st = typeof(PipaVerse.UI.HudUI).GetField("start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(hud) as Component; if (st) st.gameObject.SetActive(false); }
  static void ChaoSeco() { var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f, ~0, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y + 0.05f;
    PipaVerse.Jogador.Atual.Teleportar(seco); log.AppendLine($"jogador em chão seco {PipaVerse.Jogador.Atual.transform.position}"); }
  static void Passo() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Passo; return; }
    int i = passo % P.Length; Virar(P[i]);
    if (EditorApplication.timeSinceStartup < t) return;
    string fase = passo < P.Length ? "antes" : "depois";
    var arq = DIR + "fotos/prova2_" + fase + "_" + P[i].n + ".png";
    ScreenCapture.CaptureScreenshot(arq);
    var j = PipaVerse.Jogador.Atual;
    log.AppendLine($"{fase} {P[i].n}: jogador={j.transform.position} batches={UnityStats.batches} setpass={UnityStats.setPassCalls} tris={UnityStats.triangles} frame={UnityStats.frameTime * 1000:0.0}ms -> {arq}");
    passo++;
    if (passo == P.Length) Materiais(true);
    if (passo >= 2 * P.Length) { EditorApplication.update -= Passo; ChaoSeco(); log.AppendLine("FIM " + System.DateTime.Now.ToString("HH:mm:ss")); File.WriteAllText(DIR + "prova2.txt", log.ToString()); return; }
    File.WriteAllText(DIR + "prova2.txt", log.ToString());
    Ir(P[passo % P.Length]); t = EditorApplication.timeSinceStartup + 4;
  }
}

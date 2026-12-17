// t23 PROVA2 (rodada2 12/11 23:59): a prova 1 (22:1x) tirou as 8 fotos com o diálogo do Digo aberto (câmera presa no Digo = fotos inválidas).
// Agora fecha o diálogo a cada passo (ABORTA se não fechar), esconde o cartão 'Clique para jogar', termina em chão seco x=372 z=300. prova2.txt, fotos prova2_*.
// t23 (12/11/2026) — PROVA dentro de um Play JÁ aberto com a cidade carregada (não entra nem sai do Play, não grava .cs, não mexe no save).
// Vídeo "Texturas bugadas" ("tá renderizando tipo como se fosse um chromium, tá com altos brilhos"): grade, porta de enrolar e esquadria
// dos prédios gerados do Centro (Predio_Q*/T31) e das casas de favela eram metal-espelho. Correção = t23_materiais.cs (lista.txt).
// O que faz (sozinho, ~80 s, pelo EditorApplication.update):
//  1) hora 10:30; 2) materiais com os valores ANTIGOS (materiais_antes.tsv) → fotos dos 4 lados do Predio_Q10_103 (Centro, mundo ~416;347)
//     a 9 m da fachada + 4 lados da 1ª casa de favela com CF_Ferro_grade carregada; 3) valores NOVOS (lista.txt) + SaveAssets → as mesmas fotos.
// Fotos: tools/agentes_12-11/t23_texturas/fotos/prova_{antes|depois}_*.png; números (batches, setpass, tris, ms): prova.txt.
// Chamar de novo depois de ~90 s devolve prova.txt.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Text; using System.Linq;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t23_texturas/";
  static readonly CultureInfo IC = CultureInfo.InvariantCulture;
  static readonly Vector3 PREDIO = new Vector3(415.94f, 0.15f, 347.47f); // Predio_Q10_103 = Bairro_Centro(371;371,5) + PrediosReais + (44,94;−24,03)
  static List<(string n, Vector3 pos, float yaw)> P; static int passo; static double t; static StringBuilder log; static int fase;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    if (File.Exists(DIR + "prova2.txt") && File.ReadAllText(DIR + "prova2.txt").Contains("FIM") && (System.DateTime.Now - File.GetLastWriteTime(DIR + "prova2.txt")).TotalMinutes < 5)
      return File.ReadAllText(DIR + "prova2.txt");
    if (!PipaVerse.Jogador.Atual) return "ERRO: sem jogador (cidade não carregada?)";
    if (FecharDialogos()) return "ABORTADO: diálogo continua aberto";
    if (!File.Exists(DIR + "materiais_antes.tsv")) return "ERRO: aplicar.sh ainda não rodou (sem materiais_antes.tsv)";
    Directory.CreateDirectory(DIR + "fotos");
    log = new StringBuilder($"t23 prova {System.DateTime.Now:HH:mm:ss}\n");
    PipaVerse.CicloDiaNoite.DefinirHora(10.5f);
    Materiais(false);
    Ir(PREDIO + new Vector3(0, 0, 25), 0); // chega perto para o setor carregar
    fase = 0; t = EditorApplication.timeSinceStartup + 6;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "prova iniciada (~90 s); chame de novo para o resultado (prova2.txt)";
  }
  static void Materiais(bool novo) {
    int n = 0;
    if (!novo) foreach (var l in File.ReadAllLines(DIR + "materiais_antes.tsv")) {
      var p = l.Split('\t'); if (p.Length < 5) continue; var m = AssetDatabase.LoadAssetAtPath<Material>(p[0]); if (!m) continue;
      if (p[1] == "gltf") { m.SetFloat("metallicFactor", float.Parse(p[2], IC)); m.SetFloat("roughnessFactor", float.Parse(p[3], IC));
        if (p[4] != "-") m.SetTexture("metallicRoughnessTexture", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(p[4]))); }
      else { m.SetFloat("_Metallic", float.Parse(p[2], IC)); m.SetFloat("_Smoothness", float.Parse(p[3], IC)); }
      n++; }
    else foreach (var l in File.ReadAllLines(DIR + "lista.txt")) {
      var p = l.Split('\t'); if (p.Length < 5) continue; var m = AssetDatabase.LoadAssetAtPath<Material>(p[0]); if (!m) continue;
      bool g = p[1] == "gltf";
      if (p[2] != "") m.SetFloat(g ? "metallicFactor" : "_Metallic", float.Parse(p[2], IC));
      if (p[3] != "") m.SetFloat(g ? "roughnessFactor" : "_Smoothness", g ? float.Parse(p[3], IC) : 1f - float.Parse(p[3], IC));
      if (g && p[4] == "1") m.SetTexture("metallicRoughnessTexture", null);
      EditorUtility.SetDirty(m); n++; }
    if (novo) AssetDatabase.SaveAssets();
    log.AppendLine((novo ? "materiais NOVOS (gravados)" : "materiais ANTIGOS (só para as fotos de antes)") + $": {n}");
  }
  static Bounds? Caixa(Renderer[] rs) { Bounds? b = null; foreach (var r in rs) { if (!r.enabled) continue; if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; } } return b; }
  static void Lados(string nome, Bounds b) {
    var dirs = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left }; string[] nn = { "N", "L", "S", "O" };
    for (int i = 0; i < 4; i++) {
      float meia = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dirs[i].x), 0, Mathf.Abs(dirs[i].z))));
      var pos = b.center + dirs[i] * (meia + 9f); pos.y = 0;
      var olhar = -dirs[i]; P.Add((nome + "_" + nn[i], pos, Mathf.Atan2(olhar.x, -olhar.z)));
    }
  }
  static void Montar() {
    P = new List<(string, Vector3, float)>();
    var raiz = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.name == "Predio_Q10_103");
    var b = raiz ? Caixa(raiz.GetComponentsInChildren<Renderer>()) : null;
    if (b != null) { Lados("PredioQ10", b.Value); log.AppendLine($"Predio_Q10_103 caixa {b.Value.center} {b.Value.size}"); }
    else { log.AppendLine("Predio_Q10_103 não achado: uso o ponto da cena"); Lados("PredioQ10", new Bounds(PREDIO + Vector3.up * 8, new Vector3(16, 16, 16))); }
    var fav = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.sharedMaterials.Any(m => m && m.name.StartsWith("CF_Ferro_grade")) && r.bounds.size.magnitude < 40);
    if (fav) { var bf = Caixa(fav.transform.root == fav.transform ? new[] { fav } : fav.transform.parent.GetComponentsInChildren<Renderer>()) ?? fav.bounds;
      if (bf.size.magnitude > 60) bf = fav.bounds; Lados("Favela", bf); log.AppendLine($"casa de favela {fav.name} caixa {bf.center} {bf.size}"); }
    else log.AppendLine("nenhuma casa de favela com CF_Ferro_grade carregada (só o prédio)");
  }
  static void Ir(Vector3 alvo, float yaw) {
    var jog = PipaVerse.Jogador.Atual; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    jog.GetComponent<PipaVerse.Mergulho>()?.Cancelar();
    var af = jog.GetComponent<PipaVerse.Afundar>(); if (af) { af.GetType().GetField("ativo", BF)?.SetValue(af, false); af.GetType().GetField("saindo", BF)?.SetValue(af, -1f); }
    typeof(PipaVerse.Jogador).GetMethod("SairDaAgua", BF)?.Invoke(jog, null);
    jog.FimPoseCena(); jog.PesoCena = 1f; jog.congelado = false;
    if (Physics.Raycast(new Vector3(alvo.x, 4f, alvo.z), Vector3.down, out var h, 12f, ~0, QueryTriggerInteraction.Ignore)) alvo.y = h.point.y + 0.05f;
    jog.Teleportar(alvo); Virar(yaw);
  }
  static void Virar(float yaw) { FecharDialogos(); SemCartao();
    var jog = PipaVerse.Jogador.Atual;
    jog.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw)), Vector3.up);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!jogo) return;
    var f = typeof(PipaVerse.Jogo).GetField("rig", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    if (f?.GetValue(jogo) is PipaVerse.CameraRig rig) { rig.yaw = yaw; rig.pitch = 0.15f; }
  }
  static bool FecharDialogos() { bool ab = false; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; } return ab; }
  static void SemCartao() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var st = typeof(PipaVerse.UI.HudUI).GetField("start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(hud) as Component; if (st) st.gameObject.SetActive(false); }
  static void ChaoSeco() { var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f, ~0, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y + 0.05f;
    PipaVerse.Jogador.Atual.Teleportar(seco); log.AppendLine($"jogador em chão seco {PipaVerse.Jogador.Atual.transform.position}"); }
  static void Passo() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Passo; return; }
    if (fase == 0) { if (EditorApplication.timeSinceStartup < t) return; Montar(); fase = 1; passo = 0; Ir(P[0].pos, P[0].yaw); t = EditorApplication.timeSinceStartup + 4; return; }
    int i = passo % P.Count; Virar(P[i].yaw);
    if (EditorApplication.timeSinceStartup < t) return;
    string qual = passo < P.Count ? "antes" : "depois";
    var arq = DIR + "fotos/prova2_" + qual + "_" + P[i].n + ".png";
    ScreenCapture.CaptureScreenshot(arq);
    log.AppendLine($"{qual} {P[i].n}: jogador={PipaVerse.Jogador.Atual.transform.position} batches={UnityStats.batches} setpass={UnityStats.setPassCalls} tris={UnityStats.triangles} frame={UnityStats.frameTime * 1000:0.0}ms -> {arq}");
    passo++;
    if (passo == P.Count) Materiais(true);
    if (passo >= 2 * P.Count) { EditorApplication.update -= Passo; ChaoSeco(); log.AppendLine("FIM " + System.DateTime.Now.ToString("HH:mm:ss")); File.WriteAllText(DIR + "prova2.txt", log.ToString()); return; }
    File.WriteAllText(DIR + "prova2.txt", log.ToString());
    Ir(P[passo % P.Count].pos, P[passo % P.Count].yaw); t = EditorApplication.timeSinceStartup + 4;
  }
}

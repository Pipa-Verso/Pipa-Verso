// t10 (12/11/2026) — PROVA do campão da Praça do Vento (grama natural + terra batida). Roda DENTRO de um Play já aberto com a cidade
// carregada (não entra/sai do Play, não grava .cs, não troca o save). Em cada vista tira a foto com os materiais de ANTES (Lit com as
// mesmas texturas/ajustes de antes, cópia só na memória) e com os NOVOS (ChaoNatural), na MESMA luz; mede o custo A/B (120 quadros x 4).
// Volta tudo como estava (materiais novos, hora, posição e vista do jogador). Termina em ~3 min; resultado em
// tools/agentes_12-11/t10_campo_grama/fotos/prova_log.txt (linha "FIM" no final). Chamar de novo só depois do FIM.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq; using System.Reflection;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/fotos/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static PipaVerse.Jogo J; static PipaVerse.Jogador Jog; static object Rig;
  static Renderer campo, piso; static Material[] novoC, novoP, velhoC, velhoP;
  static List<System.Action> passos = new List<System.Action>(); static List<float> esperas = new List<float>(); static int i; static double prox;
  static List<float> am = new List<float>(); static int ultQ; static bool medindo; static string rotMed;
  static Vector3 pos0; static float yaw0, pitch0, dist0, hora0;
  static void Log(string s) { System.IO.File.AppendAllText(D + "prova_log.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n"); }
  static void P(float espera, System.Action a) { passos.Add(a); esperas.Add(espera); }
  static void Mats(bool novo) { campo.sharedMaterials = novo ? novoC : velhoC; piso.sharedMaterials = novo ? novoP : velhoP; }
  static void Tp(float x, float y, float z, float dx, float dz) { Jog.Teleportar(new Vector3(x, y, z)); var d = new Vector3(dx, 0, dz).normalized; Jog.Virar(PipaVerse.Tri.YawDe(d)); S(Rig, "yaw", Mathf.Atan2(d.x, -d.z)); }
  static void Vista(float yaw, float pitch, float dist) { S(Rig, "yaw", yaw * Mathf.Deg2Rad); S(Rig, "pitch", pitch); S(Rig, "distancia", dist); }
  static void Par(string nome) {
    P(2f, () => Mats(false)); P(1.5f, () => ScreenCapture.CaptureScreenshot(D + "antes_" + nome + ".png"));
    P(0.5f, () => Mats(true)); P(1.5f, () => ScreenCapture.CaptureScreenshot(D + "depois_" + nome + ".png")); P(0.5f, () => Log("foto " + nome));
  }
  static void Medir(string rot, bool novo) { P(3f, () => { Mats(novo); }); P(0.1f, () => { am.Clear(); rotMed = rot + (novo ? " NOVO" : " ANTIGO"); medindo = true; }); P(0f, null); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!J) return "sem Jogo (cidade não carregada)";
    Jog = (PipaVerse.Jogador)G(J, "jogador"); Rig = G(J, "rig");
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (r.name == "Campao_grama_terra") campo = r; if (r.name == "Praca_piso") piso = r; }
    if (!campo || !piso) return "campão/piso da Praça do Vento não carregados";
    if (campo.sharedMaterial.shader.name != "PipaVerse/ChaoNatural") return "material novo não aplicado (shader " + campo.sharedMaterial.shader.name + ")";
    novoC = campo.sharedMaterials; novoP = piso.sharedMaterials;
    var lit = Shader.Find("Universal Render Pipeline/Lit"); const string GC = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/";
    var vc = new Material(lit) { name = "Campao_antigo_prova" };
    vc.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(GC + "Grass005_Cor.jpg")); vc.SetTextureScale("_BaseMap", new Vector2(81.68f, 45.16f));
    vc.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(GC + "Grass005_Normal.jpg")); vc.EnableKeyword("_NORMALMAP");
    vc.SetTexture("_DetailAlbedoMap", AssetDatabase.LoadAssetAtPath<Texture2D>(GC + "Campao_Macro.png")); vc.SetTextureScale("_DetailAlbedoMap", Vector2.one * 0.041666668f); vc.EnableKeyword("_DETAIL_MULX2");
    vc.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(GC + "Campao_Brilho.png")); vc.EnableKeyword("_METALLICSPECGLOSSMAP"); vc.SetFloat("_Smoothness", 1f);
    var vp = new Material(lit) { name = "Piso_antigo_prova" }; vp.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PipaVerse/Cenario/ReeloCity/Texturas/u_piso_intertravado.png")); vp.SetFloat("_Smoothness", 0.12f);
    velhoC = new[] { vc }; velhoP = novoP.Select(m => m && m.name.StartsWith("Piso_intertravado") ? vp : m).ToArray();
    pos0 = Jog.Posicao; yaw0 = (float)G(Rig, "yaw"); pitch0 = (float)G(Rig, "pitch"); dist0 = (float)G(Rig, "distancia"); hora0 = PipaVerse.CicloDiaNoite.Hora;
    passos.Clear(); esperas.Clear(); i = 0; medindo = false;
    P(0f, () => { foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) d.Cancelar(); foreach (var hu in Object.FindObjectsByType<PipaVerse.UI.HudUI>(FindObjectsSortMode.None)) hu.EsconderInicio = true; });
    P(10f, () => { PipaVerse.CicloDiaNoite.DefinirHora(13f); Tp(725f, 0.6f, 35f, 0f, 1f); });
    P(3f, () => Vista(180f, -0.25f, 3f)); Par("1_perto_13h");
    P(3f, () => Vista(180f, -0.35f, 7f)); Par("2_media_13h");
    Medir("media_13h", true); Medir("media_13h", false); Medir("media_13h", true); Medir("media_13h", false);
    P(3f, () => { Mats(true); Vista(180f, -1.2f, 16f); }); Par("3_alto_13h");
    P(4f, () => Vista(180f, -0.9f, 40f)); Par("4_alto_longe_13h");
    P(3f, () => { PipaVerse.CicloDiaNoite.DefinirHora(16.5f); Vista(180f, -0.35f, 7f); }); Par("5_media_16h");
    P(8f, () => { PipaVerse.CicloDiaNoite.DefinirHora(13f); Tp(712f, 0.5f, -30f, 0f, -1f); });
    P(3f, () => Vista(0f, -0.3f, 4f)); Par("6_terra_perto_13h");
    P(3f, () => Vista(0f, -0.6f, 14f)); Par("7_terra_media_13h");
    P(1f, () => { Mats(true); PipaVerse.CicloDiaNoite.DefinirHora(hora0); Jog.Teleportar(pos0); Vista(yaw0 * Mathf.Rad2Deg, pitch0, dist0); Log("FIM (materiais novos de volta, hora " + hora0.ToString("F2") + ", jogador de volta)"); });
    Log("INÍCIO prova t10 — " + passos.Count + " passos");
    prox = EditorApplication.timeSinceStartup; EditorApplication.update -= U; EditorApplication.update += U;
    return "prova t10 começou (~3 min); ver " + D + "prova_log.txt";
  }
  static void U() {
    if (!Application.isPlaying) { EditorApplication.update -= U; return; }
    if (medindo) { if (Time.frameCount == ultQ) return; ultQ = Time.frameCount; am.Add(Time.unscaledDeltaTime * 1000f);
      if (am.Count < 120) return; var c = am.OrderBy(x => x).ToList();
      Log($"custo {rotMed}: mediana {c[c.Count / 2]:F2} ms, média {c.Average():F2} ms, p90 {c[(int)(c.Count * 0.9f)]:F2} ms (120 quadros)"); medindo = false; prox = EditorApplication.timeSinceStartup; }
    if (EditorApplication.timeSinceStartup < prox) return;
    if (i >= passos.Count) { EditorApplication.update -= U; return; }
    try { passos[i]?.Invoke(); } catch (System.Exception e) { Log("erro no passo " + i + ": " + e.Message); }
    prox = EditorApplication.timeSinceStartup + esperas[i]; i++;
  }
}

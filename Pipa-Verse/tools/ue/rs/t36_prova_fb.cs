// t36_prova.cs = t36_vigia.cs para o Play único do coordenador (sem ARG: "200 depois forcar,explicito"; "ler depois" lê o log).
// No fim devolve a qualidade da sessão como estava (nível e Automático padrão). Não entra/sai do Play, não grava nada.
// 12/11/2026 (t36, "do nada tá baixando a resolução do jogo"): em Play, leva o jogador ao Centro (pesado) e anda/corre por ele
// ler depois s (muda de rumo a cada 20 s, volta se sair do bairro); a cada 1 s grava escala do render, tela, antisserrilhado, nível do
// Automático e fps em tools/agentes_12-11/t36_resolucao/vigia_<rotulo>.txt; foto no começo, a cada troca de escala (até 3) e no fim.
// ARG = "segundos rotulo" (ex.: "240 antes"); "ler rotulo" devolve o arquivo.
using UnityEngine; using UnityEditor; using System.Reflection; using UnityEngine.Rendering.Universal;
public static class Script {
  const string ARG_IN = "ler depois"; static string ARG => ARG_IN.StartsWith("@") ? "200 depois forcar,explicito" : ARG_IN; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t36_resolucao/";
  static readonly Vector3 CENTRO = new Vector3(371f, 0f, 371.5f);
  static double t0, fim, prox, proxRumo; static string rot; static float ultEsc = -1f; static int fotos, quadros, rumo; static float somaDt, minEsc = 9f, maxEsc = -1f;
  static bool forcar, explicito; static int fase, nivel0;
  static object Menu() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return j == null ? null : typeof(PipaVerse.Jogo).GetField("menu", F).GetValue(j); }
  static int NivelAgora() { var m = Menu(); return m == null ? -1 : (int)m.GetType().GetProperty("Qualidade", F).GetValue(m); }
  static void Devolver() {
    var m = Menu(); if (m == null) return;
    var qa = System.Type.GetType("PipaVerse.Demo.QualidadeAuto, Assembly-CSharp"); qa?.GetMethod("MarcarAutoExplicito", F)?.Invoke(null, new object[] { false });
    for (int i = 0; i < 3 && NivelAgora() < nivel0; i++) m.GetType().GetMethod("SubirQualidade", F).Invoke(m, null);
    for (int i = 0; i < 3 && NivelAgora() > nivel0; i++) m.GetType().GetMethod("BaixarQualidade", F).Invoke(m, null);
    m.GetType().GetMethod("AplicarSalvas", F).Invoke(m, null);
    log.AppendLine($"  >>> devolvido: Automático padrão, nível {NivelAgora()} -> {Estado(out _)}");
  }
  static string telas = ""; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static string Arq => PASTA + "vigia_" + rot + ".txt";
  public static string Run() {
    var a = ARG.Split(' '); rot = a.Length > 1 ? a[1] : "x";
    if (a[0] == "ler") return System.IO.File.Exists(Arq) ? System.IO.File.ReadAllText(Arq) : "sem log";
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var p = CENTRO; bool achou = false;   // procura chão de rua (sem telhado em cima) perto do meio do Centro
    for (int r = 0; r <= 80 && !achou; r += 4) for (int k = 0; k < 16 && !achou; k++) {
      var c = CENTRO + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * r;
      if (Physics.Raycast(new Vector3(c.x, 300f, c.z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore) && h.point.y < 1.5f) { p = h.point + Vector3.up * 0.1f; achou = true; }
      if (r == 0) break; }
    jog.Teleportar(p);
    nivel0 = NivelAgora();
    forcar = a.Length > 2 && a[2].Contains("forcar"); explicito = a.Length > 2 && a[2].Contains("explicito"); fase = 0;
    log.Clear(); fotos = 0; quadros = 0; somaDt = 0f; ultEsc = -1f; minEsc = 9f; maxEsc = -1f; rumo = 0; telas = "";
    t0 = EditorApplication.timeSinceStartup; fim = t0 + double.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture); prox = t0 + 1; proxRumo = t0 + 3;
    log.AppendLine($"# t36 vigia '{rot}' {System.DateTime.Now:HH:mm:ss}, Centro {p}");
    Foto("inicio");
    EditorApplication.update -= Q; EditorApplication.update += Q; return "vigiando " + a[0] + " s em " + p;
  }
  static void Foto(string n) { var f = $"t36_{rot}_{n}"; ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/" + f + ".png"); log.AppendLine("  [foto " + f + "]"); }
  static string Estado(out float esc) {
    var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; esc = urp != null ? urp.renderScale : -1f;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); object menu = j != null ? typeof(PipaVerse.Jogo).GetField("menu", F)?.GetValue(j) : null;
    string q = "?", man = "?";
    if (menu != null) { q = menu.GetType().GetProperty("Qualidade", F)?.GetValue(menu)?.ToString(); man = menu.GetType().GetField("escolhaManual", F)?.GetValue(menu)?.ToString(); }
    var pg = System.Type.GetType("PipaVerse.Mundo.PerfilGrafico, Assembly-CSharp"); var nit = pg?.GetProperty("NivelNitidez", F)?.GetValue(null);
    var cam = Camera.main; string aa = cam != null ? cam.GetUniversalAdditionalCameraData().antialiasing.ToString() : "-";
    return $"render {esc:F2} ({Mathf.RoundToInt(Screen.height * esc)}p) tela {Screen.width}x{Screen.height} AA {aa} nivel {q} manual {man} nitidez {(nit ?? "n/a")} sombra {(urp != null ? urp.mainLightShadowmapResolution : -1)}/{(urp != null ? urp.shadowDistance : -1):F0}m";
  }
  // mesmas chamadas que o Automático faz (JogoDemo.AjusteAutomatico): menu.SubirQualidade / menu.BaixarQualidade (+ aviso, se existir)
  static void Auto(int d) {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var menu = typeof(PipaVerse.Jogo).GetField("menu", F).GetValue(j);
    Estado(out float antes);
    menu.GetType().GetMethod(d > 0 ? "SubirQualidade" : "BaixarQualidade", F).Invoke(menu, null);
    var av = typeof(PipaVerse.Jogo).GetMethod("AvisarResolucao", F); if (av != null) av.Invoke(j, new object[] { antes });
    log.AppendLine($"  >>> simulado: Automático {(d > 0 ? "SOBE" : "DESCE")} (render antes {antes:F2}) -> {Estado(out _)}");
  }
  static void Escolher(int passo) {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var menu = typeof(PipaVerse.Jogo).GetField("menu", F).GetValue(j);
    menu.GetType().GetMethod("EscolherQualidade", F).Invoke(menu, new object[] { passo });
    log.AppendLine($"  >>> menu Configurações: qualidade {(passo < 0 ? "-" : "+")} -> {Estado(out _)}");
  }
  static void Fases(double t) {
    if (fase == 0 && t > 40) { fase = 1; Auto(+1); }
    else if (fase == 1 && t > 70) { fase = 2; Auto(-1); }
    else if (fase == 2 && t > 73) { fase = 3; Foto("depois_descida"); }
    else if (explicito && fase == 3 && t > 110) { fase = 4; Escolher(-1); }   // Auto -> Auto escolhido por ele (explícito)
    else if (explicito && fase == 4 && t > 120) { fase = 5; Auto(+1); }
    else if (explicito && fase == 5 && t > 140) { fase = 6; Auto(-1); }
    else if (explicito && fase == 6 && t > 141) { fase = 7; Foto("explicito_aviso"); }
  }
  static void Q() {
    if (!Application.isPlaying || EditorApplication.timeSinceStartup >= fim) {
      EditorApplication.update -= Q;
      if (Application.isPlaying) { Foto("fim"); if (forcar) Devolver(); PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; }
      log.AppendLine($"# RESUMO: render mín {minEsc:F2} máx {maxEsc:F2} | telas vistas: {telas} | fps médio {(somaDt > 0 ? quadros / somaDt : 0):F0}");
      System.IO.File.WriteAllText(Arq, log.ToString()); return;
    }
    quadros++; somaDt += Time.unscaledDeltaTime;
    var now = EditorApplication.timeSinceStartup;
    var jog = PipaVerse.Jogador.Atual;
    if (jog != null && now >= proxRumo) {
      proxRumo = now + 20; var dc = CENTRO - jog.Posicao; dc.y = 0;
      Vector3 d = dc.magnitude > 110f ? dc.normalized : Quaternion.Euler(0, 90 * rumo++, 0) * Vector3.forward;
      PipaVerse.Jogo.DirTeste = d; PipaVerse.Jogo.CorrerTeste = rumo % 2 == 0;
    }
    if (forcar) Fases(now - t0);
    if (now < prox) return; prox = now + 1;
    string s = Estado(out float esc);
    string tl = Screen.width + "x" + Screen.height; if (!telas.Contains(tl)) telas += tl + " ";
    minEsc = Mathf.Min(minEsc, esc); maxEsc = Mathf.Max(maxEsc, esc);
    log.AppendLine($"{now - t0,6:F0}s {s} fps {(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)):F0} pos {(jog != null ? jog.Posicao.ToString("F0") : "-")}");
    if (ultEsc >= 0f && Mathf.Abs(esc - ultEsc) > 0.001f && fotos < 3) { fotos++; log.AppendLine($"  !!! ESCALA TROCOU {ultEsc:F2} -> {esc:F2}"); Foto("troca" + fotos); }
    ultEsc = esc;
    System.IO.File.WriteAllText(Arq, log.ToString());
  }
}

// 09/12/2026: sonda do pulo duplo no Play — 4 casos, altura máxima, planador abre/não abre, fotos. Grava em sonda_pulo.txt.
using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/pulo_duplo/play/sonda_pulo.txt";
  const string EV = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pulo_duplo_2026-12-09/";
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} {s}\n"); }
  static Jogador jog; static Planador pl; static float t0, tc, y0, yMax, tPlan, tDuplo; static int caso, fase; static bool fotoD, fotoP, fotoS; static float yDuplo; static EditorApplication.CallbackFunction cb;
  // caso: 0 pulo simples, 1 toque-toque, 2 toque + segura 1 s, 3 toque + segura 0,15 s
  static readonly string[] NOME = { "1 pulo só", "toque-toque (2º toque solto)", "toque + 2º toque segurado 1 s", "toque + 2º toque segurado só 0,15 s" };
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true; System.IO.Directory.CreateDirectory(EV);
    jog = Object.FindFirstObjectByType<Jogador>(); pl = jog.GetComponent<Planador>();
    System.IO.File.WriteAllText(ARQ, $"podePlanar={pl.podePlanar} espera={pl.puloDuplo.esperaPlanador} impulso={pl.ImpulsoPuloDuplo}\n");
    // a fala do Digo aberta na tela barra o Espaço no ar (proteção de 28/11, certa): avança as falas até fechar
    var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    int nf = 0; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) {
      var fm = typeof(PipaVerse.Demo.Dialogo).GetField("mostrando", BF); var pr = typeof(PipaVerse.Demo.Dialogo).GetMethod("Proxima", BF);
      for (int i = 0; i < 20 && (bool)fm.GetValue(d); i++) { pr.Invoke(d, new object[] { true }); nf++; } }
    System.IO.File.AppendAllText(ARQ, $"falas avançadas={nf}\n");
    t0 = Time.time; caso = 0; fase = 0; Jogo.DirTeste = Vector3.zero; Jogo.PularSegurandoTeste = false;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb; return "sonda instalada";
  }
  static void Passo() {
    if (!Application.isPlaying || jog == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0, y = jog.transform.position.y; Jogo.DirTeste = Vector3.zero;
    switch (fase) {
      case 0: if (jog.grounded && !pl.Ativo && Time.time - PipaVerse.Demo.Dialogo.UltimaFala > 0.7f) { tc = t; y0 = y; yMax = y; tPlan = -1; tDuplo = -1; yDuplo = 0; Jogo.PularSegurandoTeste = true; Jogo.PularTeste = true; fase = 1; } break;   // 1º pulo (Espaço desce e é segurado 0,1 s)
      case 1: { float dt = t - tc; yMax = Mathf.Max(yMax, y);
        if (dt > 0.1f && tDuplo < 0) Jogo.PularSegurandoTeste = false;
        if (caso > 0 && tDuplo < 0 && dt >= 0.3f) { Jogo.PularTeste = true; Jogo.PularSegurandoTeste = true; tDuplo = dt; yDuplo = y - y0; }
        if (tDuplo > 0) { float seg = caso == 2 ? 1f : caso == 3 ? 0.15f : 0.1f; if (dt - tDuplo >= seg) Jogo.PularSegurandoTeste = false; }
        if (caso >= 1 && !fotoD && tDuplo > 0 && dt - tDuplo > 0.2f && !pl.Ativo) { fotoD = true; ScreenCapture.CaptureScreenshot(EV + "pulo_duplo_no_ar.png"); Log("  foto do pulo duplo"); }
        if (pl.Ativo && tPlan < 0) { tPlan = dt; Log($"  planador ABRIU em {dt:0.00} s do 1º pulo ({(tDuplo > 0 ? dt - tDuplo : -1):0.00} s depois do 2º toque)"); }
        if (pl.Ativo && !fotoP && tPlan > 0 && dt - tPlan > 0.2f) { fotoP = true; ScreenCapture.CaptureScreenshot(EV + "planador_segurando.png"); Log("  foto do planador"); }
        if (caso == 0 && !fotoS && dt > 0.25f) { fotoS = true; ScreenCapture.CaptureScreenshot(EV + "pulo_simples.png"); }
        if (dt > 0.2f && jog.grounded && !pl.Ativo) { Log($"CASO {caso} [fala há {Time.time - PipaVerse.Demo.Dialogo.UltimaFala:0.0} s] ({NOME[caso]}): subiu {yMax - y0:0.00} m (2º toque a {yDuplo:0.00} m); planador {(tPlan > 0 ? "abriu" : "NÃO abriu")}; no ar {dt:0.00} s"); caso++; fase = caso > 3 ? 9 : 2; tc = t; }
        if (dt > 15f) { Log("tempo esgotado"); fase = 9; } break; }
      case 2: Jogo.PularSegurandoTeste = false; if (t - tc > 1.5f) fase = 0; break;
      case 9: Jogo.DirTeste = null; Jogo.PularSegurandoTeste = null; Log("FIM"); EditorApplication.update -= cb; cb = null; break;
    }
  }
}

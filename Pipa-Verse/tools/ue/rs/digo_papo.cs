// 1) foto do balão do Digo (diálogo aberto se houver); 2) fecha o diálogo; 3) mostra se "falar com o Digo" está ativo e aciona; 4) foto.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static int etapa; static string info = ""; static PipaVerse.Demo.Dialogo dlg;
  public static string Run() { if (!Application.isPlaying) return "fora"; dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    etapa = 0; info = "diálogo inicial " + dlg.Ativo; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0; var dir = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/";
    if (etapa == 0 && t > 1.5) { ScreenCapture.CaptureScreenshot(dir + "digo_balao1.png", 1); etapa = 1; }
    else if (etapa == 1 && t > 2.0) { var m = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", BindingFlags.NonPublic | BindingFlags.Instance); for (int k = 0; k < 40 && dlg.Ativo; k++) m.Invoke(dlg, null); etapa = 2; }
    else if (etapa == 2 && t > 3.0) { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position; var p = PipaVerse.Demo.Interativos.MaisProximo(j);
      var papo = Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None).FirstOrDefault(i => i.name == "interativo_papo_digo");
      info += $" | mais próximo: {(p ? p.name + " '" + p.rotulo + "'" : "nenhum")} | papo existe {papo != null} ativo {(papo ? papo.ativo : false)} dist {(papo ? Vector3.Distance(papo.transform.position, j) : -1):F1}";
      if (papo != null && papo.ativo) papo.aoInteragir?.Invoke(); etapa = 3; }
    else if (etapa == 3 && t > 5.0) { info += " | diálogo depois " + dlg.Ativo; ScreenCapture.CaptureScreenshot(dir + "digo_balao2.png", 1); etapa = 4; EditorApplication.update -= T;
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", info); } } }

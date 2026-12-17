// Fotos em várias horas (cabelo_modo.txt: lista de horas separadas por espaço)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { static double t0; static List<float> hs; static int i; static int etapa; static string info = "";
  public static string Run() { if (!Application.isPlaying) return "fora"; if (PipaVerse.CicloDiaNoite.Instancia == null) return "sem ciclo";
    hs = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim().Split(' ').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToList();
    i = 0; etapa = 0; info = ""; Time.timeScale = 1f; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok " + hs.Count; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    if (etapa == 0) { PipaVerse.CicloDiaNoite.DefinirHora(hs[i]); t0 = EditorApplication.timeSinceStartup; etapa = 1; }
    else if (etapa == 1 && t > 1.2) { var h = hs[i]; ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/hora_{h:00.00}.png".Replace(",", "."), 1);
      info += $"{h}: sol {RenderSettings.sun.intensity:F2} noite {PipaVerse.CicloDiaNoite.Noite:F2} luzes {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.name == "luz_poste" && l.enabled)}; "; etapa = 2; t0 = EditorApplication.timeSinceStartup; }
    else if (etapa == 2 && t > 0.5) { i++; if (i >= hs.Count) { EditorApplication.update -= T; PipaVerse.CicloDiaNoite.DefinirHora(8f); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", info); return; } etapa = 0; } } }

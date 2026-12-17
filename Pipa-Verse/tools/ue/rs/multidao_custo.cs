// #7: tempo de quadro médio com a multidão ligada x desligada (4 s cada, alternando 2 vezes). Resultado em tools/ue/multidao_custo.txt
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script { static double t0; static int fase; static List<float>[] amostras; static System.Diagnostics.Stopwatch sw;
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; Application.runInBackground = true;
    amostras = new[] { new List<float>(), new List<float>() }; t0 = EditorApplication.timeSinceStartup; fase = 0;
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "medindo 16 s"; }
  static void Tick() { if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup - t0; int f = (int)(t / 4.0); var m = PipaVerse.MultidaoCidade.Instancia;
    if (f >= 4) { m.enabled = true; EditorApplication.update -= Tick;
      float A(List<float> l) { l.Sort(); return l.Count > 0 ? l[l.Count / 2] * 1000 : -1; }
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/multidao_custo.txt", $"ligada mediana {A(amostras[0]):F1} ms ({amostras[0].Count} q) | desligada mediana {A(amostras[1]):F1} ms ({amostras[1].Count} q)"); return; }
    bool lig = f % 2 == 0; m.enabled = lig;
    if (t - f * 4.0 > 1.0) amostras[lig ? 0 : 1].Add(Time.unscaledDeltaTime); } }

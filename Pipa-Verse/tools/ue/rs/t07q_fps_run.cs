// 29/10 T07 — Play: mede o quadro por 4 s (média, pior 1%) onde o jogador está; grava t07/fps_c1_print40.txt
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script { static List<float> q; static double fim; static string nome;
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; nome = "c1_print40"; q = new List<float>(); fim = EditorApplication.timeSinceStartup + 8; EditorApplication.update -= P; EditorApplication.update += P; return "medindo " + nome; }
  static int ultimo = -1;
  static void P() { if (!Application.isPlaying) { EditorApplication.update -= P; return; } if (Time.frameCount != ultimo) { ultimo = Time.frameCount; q.Add(Time.unscaledDeltaTime * 1000f); }
    if (EditorApplication.timeSinceStartup < fim) return; EditorApplication.update -= P; var s = q.Skip(5).OrderBy(x => x).ToList(); if (s.Count == 0) return;
    float med = s.Average(), p99 = s[(int)(s.Count * 0.99f) - 1];
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/fps_" + nome + ".txt", $"{nome}: quadros={s.Count} media={med:F1} ms ({1000f / med:F0} fps) pior1%={p99:F1} ms (editor, Play)"); } }

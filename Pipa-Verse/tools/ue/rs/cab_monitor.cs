// Monitor (sem alterar nada): torção de cada osso de mecha do JOGADOR em volta do eixo X, dobrada para 0..90 (0 = 0° ou 180°, 90 = mecha de lado).
// Quando alguma passa de 35°, salva foto (no máx. 1 a cada 1,5 s, até 15) e registra em monitor.txt. Para parar: arquivo ue/monitor_parar.txt.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections; using System.Collections.Generic;
public static class Script { static List<(Transform t, Quaternion h, bool anc)> ps; static double ult, ini; static int fotos; static float maxTotal; static string dir = "D:/Pipa Verse/Pipa-Verse/tools/ue/";
  public static string Run() { if (!Application.isPlaying) return "fora";
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
    var F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance; ps = new List<(Transform, Quaternion, bool)>();
    foreach (Component e in av.Raiz.GetComponentsInChildren(tipo, true))
      foreach (var p in (IList)tipo.GetField("Particles", F).GetValue(e)) ps.Add((((Component)p).transform, (Quaternion)p.GetType().GetField("LocalHomeRotation", F).GetValue(p), (float)p.GetType().GetField("RotationAnchor", F).GetValue(p) >= 1f));
    System.IO.File.Delete(dir + "monitor_parar.txt"); System.IO.File.WriteAllText(dir + "monitor.txt", "início " + System.DateTime.Now.ToString("HH:mm:ss") + "\n");
    fotos = 0; ult = -9; maxTotal = 0; ini = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"monitor ligado: {ps.Count} ossos de mecha do jogador"; }
  static float Torcao(Quaternion d) { float m = Mathf.Sqrt(d.x * d.x + d.w * d.w); if (m < 1e-4f) return 90f; float a = 2f * Mathf.Acos(Mathf.Clamp(Mathf.Abs(d.w) / m, 0, 1)) * Mathf.Rad2Deg; return a > 90f ? 180f - a : a; }
  static void T() { if (!Application.isPlaying || System.IO.File.Exists(dir + "monitor_parar.txt") || EditorApplication.timeSinceStartup - ini > 1800) { EditorApplication.update -= T; System.IO.File.AppendAllText(dir + "monitor.txt", "fim\n"); return; }
    float pior = 0; string qual = "";
    foreach (var (t, h, anc) in ps) { if (t == null || anc) continue; float a = Torcao(Quaternion.Inverse(h) * t.localRotation); if (a > pior) { pior = a; qual = t.name; } }
    if (pior > maxTotal) maxTotal = pior;
    if (pior > 35f && fotos < 15 && EditorApplication.timeSinceStartup - ult > 1.5) { ult = EditorApplication.timeSinceStartup; fotos++;
      ScreenCapture.CaptureScreenshot(dir + $"fotos_luta/monitor/m{fotos:00}_{(int)pior}graus.png", 1);
      System.IO.File.AppendAllText(dir + "monitor.txt", $"{System.DateTime.Now:HH:mm:ss} foto {fotos}: {qual} torção {pior:F0}°\n"); } } }

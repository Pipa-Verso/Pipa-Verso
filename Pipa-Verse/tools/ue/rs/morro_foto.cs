using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script { static double t0; static float h0, yaw0, pit0; static int k; static PipaVerse.CameraRig rig;
  public static string Run() { if (!Application.isPlaying) return "fora"; h0 = PipaVerse.CicloDiaNoite.Hora; Time.timeScale = 1f;
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig; yaw0 = rig.yaw; pit0 = rig.pitch;
    k = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static readonly float[] horas = { 12f, 18.2f, 21f };
  static void T() { double t = EditorApplication.timeSinceStartup - t0; rig.yaw = yaw0 + Mathf.PI; rig.pitch = -0.05f; PipaVerse.CicloDiaNoite.DefinirHora(horas[k]);
    if (t < 0.6) return; ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/morro_{k}.png", 1); k++; t0 = EditorApplication.timeSinceStartup;
    if (k >= horas.Length) { EditorApplication.update -= T; EditorApplication.delayCall += () => { rig.yaw = yaw0; rig.pitch = pit0; PipaVerse.CicloDiaNoite.DefinirHora(h0); }; } } }

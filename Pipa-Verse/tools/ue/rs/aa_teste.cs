// Teste do rastro no cabelo: AA da câmera (tools/ue/cabelo_modo.txt: TAA | SMAA), gira o jogador 200°/s e fotografa no meio do giro.
using UnityEngine; using UnityEditor; using UnityEngine.Rendering.Universal; using System.Reflection;
public static class Script { static double t0; static string modo; static PipaVerse.Jogador j; static PipaVerse.CameraRig rig; static float yaw0, f0;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var cam = Camera.main; var d = cam.GetComponent<UniversalAdditionalCameraData>(); string antes = d.antialiasing.ToString();
    d.antialiasing = modo == "SMAA" ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.TemporalAntiAliasing;
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"AA antes {antes} → {d.antialiasing}"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    rig.yaw = yaw0; rig.distancia = 1.0f; rig.pitch = 0.1f; j.facing = f0 + Mathf.PI * 0.6f + (float)t * 3.5f;
    if (t < 1.2) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/aa_{modo}.png", 2); } }

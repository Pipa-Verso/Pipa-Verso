// Teste: sombra projetada pelos materiais de CABELO ligada/desligada (modo: com | sem), foto do jogador de costas.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static string modo; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw0, f0;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim(); int n = 0;
    foreach (var m in Resources.FindObjectsOfTypeAll<Material>().Where(x => x.shader != null && x.shader.name.Contains("MegaHair"))) { m.SetShaderPassEnabled("ShadowCaster", modo != "sem"); n++; }
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"modo {modo}: {n} materiais de cabelo"; }
  static void T() { rig.yaw = yaw0; rig.distancia = 1.0f; rig.pitch = 0.1f; j.facing = f0 + Mathf.PI * 0.6f;
    if (EditorApplication.timeSinceStartup - t0 < 2.0) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/cab_sombra_{modo}.png", 2); } }

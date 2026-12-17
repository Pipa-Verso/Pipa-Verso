// Foto do rosto/cabelo do jogador com a câmera do JOGO (sem câmera nova): reaplica o ângulo a cada quadro por 2,5 s.
// modo em tools/ue/cabelo_modo.txt: "frente" | "lado" | "tras"  [+ " sem_fosco" restaura os materiais originais do Genies (TingirRoupas) só para a foto]
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static string modo; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw, facing0, giro;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var dlg = jogo.GetType().GetField("dialogo", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)?.GetValue(jogo);
    if (dlg != null) { var av = dlg.GetType().GetMethod("Avancar", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public); var at = dlg.GetType().GetProperty("Ativo"); for (int k = 0; k < 12 && (bool)at.GetValue(dlg); k++) av.Invoke(dlg, null); }
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); facing0 = j.facing;
    yaw = Mathf.Atan2(f.x, -f.z);                 // câmera atrás do jogador, olhando para onde ele olhava
    giro = modo.StartsWith("frente") ? Mathf.PI : modo.StartsWith("lado") ? Mathf.PI * 0.5f : Mathf.PI * 0.75f;   // o jogador vira para a câmera t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"modo {modo}, rig {rig.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Length} campos"; }
  static void T() {
    rig.yaw = yaw; rig.distancia = 1.0f; rig.pitch = 0.1f; j.facing = facing0 + giro;
    if (EditorApplication.timeSinceStartup - t0 < 2.5) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/rosto_{modo.Replace(' ', '_')}.png", 2); } }

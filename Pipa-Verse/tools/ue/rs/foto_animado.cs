// Foto do avatar ANIMADO (jogador, ou o morador mais próximo com modo "npc" em tools/ue/foto_animado_modo.txt), de frente e de perto,
// com a câmera do jogo. Saída: tools/ue/foto_animado_<modo>.png
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static Transform alvo; static string arq; static float yaw;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var modo = System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/ue/foto_animado_modo.txt") ? System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/foto_animado_modo.txt").Trim() : "jogador";
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    alvo = j.transform; string quem = "jogador"; modoNpc = modo == "npc";
    if (modo == "npc") {
      var m = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(x => x.GetComponentInChildren<PipaVerse.AvatarProprio.AvatarMontado>() != null)
        .OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (m == null) return "nenhum morador montado";
      var p = m.transform.position + m.transform.forward * 2.0f; j.Teleportar(p); alvo = m.transform; quem = m.name;
    }
    // sol atrás da câmera; o jogador vira de frente para ela
    var sol = RenderSettings.sun ? RenderSettings.sun.transform.forward : Vector3.forward; sol.y = 0; sol.Normalize();
    var facing0 = Mathf.Atan2(-sol.x, sol.z); var ff = PipaVerse.Tri.Frente(facing0); yaw = Mathf.Atan2(ff.x, -ff.z);
    if (modo != "npc") j.facing = facing0 + Mathf.PI; else { var d = alvo.position - j.transform.position; d.y = 0; yaw = Mathf.Atan2(d.x, -d.z); }
    arq = "foto_animado_" + modo;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return "alvo " + quem;
  }
  static void T() {
    rig.yaw = yaw; rig.distancia = modoNpc ? 1.2f : 1.5f; rig.pitch = 0.12f;
    if (EditorApplication.timeSinceStartup - t0 < 2.2) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/{arq}.png", 1);
  }
  static bool modoNpc;
}

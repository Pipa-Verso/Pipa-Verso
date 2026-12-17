// #6 prova: põe o jogador 3,5 m ao lado de um morador andando, câmera do jogo de lado para ele, e fotografa 3 vezes (ScreenCapture).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static PipaVerse.Morador m; static int n;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    m = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(x => x.model != null && x.model.Animacao != null && x.model.Animacao.StartsWith("andar") && x.GetComponent<PipaVerse.Avatares.AvatarJogador>() is var a && a != null && a.Pronto)
      .OrderBy(x => (x.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
    if (m == null) return "ninguém andando";
    t0 = EditorApplication.timeSinceStartup; n = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick; return "fotografando " + m.name; }
  static void Tick() { if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var f = m.transform.forward; f.y = 0; f.Normalize(); var lado = new Vector3(f.z, 0, -f.x);
    j.Teleportar(m.transform.position + lado * 2.2f - f * 0.5f);
    var olhar = -lado; rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.distancia = 2.2f; rig.pitch = -0.12f;
    double t = EditorApplication.timeSinceStartup - t0;
    if (t > 1.5 + n * 0.6 && n < 3) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/npc_andando_{n}.png", 2); n++; }
    if (n >= 3 && t > 4) EditorApplication.update -= Tick; } }

using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static int n;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var g = Object.FindObjectsByType<PipaVerse.GestosNpc>(FindObjectsSortMode.None).Where(x => x.Atual == PipaVerse.GestosNpc.Gesto.Celular || x.Atual == PipaVerse.GestosNpc.Gesto.Beber).OrderBy(x => x.name).ToArray();
    if (g.Length == 0) return "ninguém com gesto agora";
    var alvo = g[(int)(EditorApplication.timeSinceStartup) % g.Length];
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var f = alvo.transform.forward; var r = alvo.transform.right;
    var p = alvo.transform.position + f * 2.3f + r * 0.6f; j.Teleportar(p); j.facing = PipaVerse.Tri.YawDe(alvo.transform.position - p);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo.transform.position - p; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.distancia = 1.4f; rig.pitch = -0.08f;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"{alvo.name}: {alvo.Atual} ({alvo.GetComponent<PipaVerse.AgendaNpc>()?.Descricao})"; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 1.5) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/natural.png", 2); } }

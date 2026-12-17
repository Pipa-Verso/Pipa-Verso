using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq;
public static class Script { static double t0; public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
  var alvo = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Where(a => a.name.StartsWith("PedestreGenies") && a.Raiz && a.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled)).OrderBy(a => (a.Raiz.position - j.transform.position).sqrMagnitude).First();
  var d = alvo.Raiz.position - j.transform.position; d.y = 0; var lado = new Vector3(d.z, 0, -d.x).normalized;
  rig.yaw = Mathf.Atan2(d.x, -d.z); rig.distancia = 2.5f; rig.pitch = -0.2f;
  t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "foto de " + alvo.name; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 1.5) return; EditorApplication.update -= T; ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/pes_pedestre.png", 2); } }

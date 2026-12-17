// Par de fotos no MESMO lugar: profundidade do cabelo ligada e, 0,4 s depois, desligada (e volta a ligar). Ângulo N em cabelo_modo.txt.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static int ang, etapa; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw0, f0, pit;
  static void Ligar(bool v) { var mgr = Object.FindFirstObjectByType<PipaVerse.Avatares.CabeloComProfundidade>(); if (mgr != null) mgr.enabled = v;
    foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name == "CabeloProfundidade")) r.gameObject.SetActive(v); }
  public static string Run() { if (!Application.isPlaying) return "fora";
    var pp = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim().Split(' '); ang = int.Parse(pp[0]); pit = float.Parse(pp[1], System.Globalization.CultureInfo.InvariantCulture);
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); Time.timeScale = 1f;
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig;
    if (ang == 0) { var cc = j.GetComponent<CharacterController>(); if (cc) cc.enabled = false; j.transform.position += new Vector3(0, 0, -14f); if (cc) cc.enabled = true; } var f = PipaVerse.Tri.Frente(j.facing); yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing; Ligar(true); etapa = 0;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "par " + ang; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    rig.yaw = yaw0; rig.distancia = 0.75f; rig.pitch = pit; j.facing = f0 + 0.35f * (ang - 1);
    if (etapa == 0 && t > 1.2) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/novo_on_{ang}.png", 2); etapa = 1; }
    else if (etapa == 1 && t > 1.5) { Ligar(false); etapa = 2; }
    else if (etapa == 2 && t > 1.9) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/novo_off_{ang}.png", 2); etapa = 3; }
    else if (etapa == 3 && t > 2.2) { Ligar(true); EditorApplication.update -= T; } } }

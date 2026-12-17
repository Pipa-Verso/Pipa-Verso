using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static string modo;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var t = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).First(x => x.Name == "DynamicsStructure");
    int n = 0;
    foreach (var d in Object.FindObjectsByType(t, FindObjectsSortMode.None)) { var c = (Behaviour)d; if (c.transform.root.name != "Jogador") continue; c.enabled = modo != "sem_dyn"; n++; }
    var jogo0 = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var dlg = jogo0.GetType().GetField("dialogo", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)?.GetValue(jogo0);
    if (dlg != null) { var av = dlg.GetType().GetMethod("Avancar", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public); var at = dlg.GetType().GetProperty("Ativo");
      for (int k = 0; k < 12 && (bool)at.GetValue(dlg); k++) av.Invoke(dlg, null); }
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var fr = PipaVerse.Tri.Frente(j.facing); rig.yaw = Mathf.Atan2(fr.x, -fr.z); rig.distancia = 1.1f; rig.pitch = 0.05f;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"modo {modo}: {n} estruturas do jogador"; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 2.0) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/cabelo_{modo}.png", 2); } }

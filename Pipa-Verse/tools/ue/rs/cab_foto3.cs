// Fotos do cabelo do jogador por trás/de cima, sem interface (canvases desligados só na foto). cabelo_modo.txt: "ang pitch prefixo [volta]"
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script { static double t0; static int ang, etapa; static float pit, yaw0, f0; static string pre; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static List<Canvas> cs = new List<Canvas>(); static List<UnityEngine.UIElements.UIDocument> ds = new List<UnityEngine.UIElements.UIDocument>();
  public static string Run() { if (!Application.isPlaying) return "fora";
    var pp = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim().Split(' ');
    ang = int.Parse(pp[0]); pit = float.Parse(pp[1], System.Globalization.CultureInfo.InvariantCulture); pre = pp[2];
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (pp.Length > 3) { var cc = j.GetComponent<CharacterController>(); if (cc) cc.enabled = false; j.transform.position += new Vector3(0, 0, float.Parse(pp[3], System.Globalization.CultureInfo.InvariantCulture)); if (cc) cc.enabled = true; }
    rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); if (ang == 0) { yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing; }
    Time.timeScale = 1f; etapa = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "foto " + pre + ang; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    rig.yaw = yaw0; rig.distancia = 0.9f; rig.pitch = pit; j.facing = f0 + 0.35f * (ang - 1);
    if (etapa == 0 && t > 1.2) { cs = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled && c.isRootCanvas).ToList(); foreach (var c in cs) c.enabled = false; ds = Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None).Where(d => d.rootVisualElement != null && d.rootVisualElement.style.display != UnityEngine.UIElements.DisplayStyle.None).ToList(); foreach (var d in ds) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None; etapa = 1; }
    else if (etapa == 1 && t > 1.4) { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/{pre}_{ang}.png", 2); etapa = 2; }
    else if (etapa == 2 && t > 1.8) { foreach (var c in cs) if (c) c.enabled = true; foreach (var d in ds) if (d && d.rootVisualElement != null) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.Flex; EditorApplication.update -= T; } } }

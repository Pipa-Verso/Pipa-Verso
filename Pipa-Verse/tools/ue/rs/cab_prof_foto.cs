// Foto do cabelo do jogador com a profundidade do cabelo ligada/desligada (modo "on N" | "off N", N = ângulo 0..2)
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static string modo; static int ang; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw0, f0;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var a = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim().Split(' '); modo = a[0]; ang = int.Parse(a[1]);
    var mgr = Object.FindFirstObjectByType<PipaVerse.Avatares.CabeloComProfundidade>(); if (mgr != null) mgr.enabled = modo == "on";
    int n = 0; foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name == "CabeloProfundidade")) { r.gameObject.SetActive(modo == "on"); n++; }
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    if (ang == 0 || yaw0 == 0) { var f = PipaVerse.Tri.Frente(j.facing); yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing; }
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"modo {modo} ângulo {ang}: {n} cópias de profundidade, ativas {PipaVerse.Avatares.CabeloComProfundidade.Ativos}"; }
  static void T() { rig.yaw = yaw0; rig.distancia = 1.0f; rig.pitch = 0.1f; j.facing = f0 + Mathf.PI * (0.35f + 0.3f * ang);
    if (EditorApplication.timeSinceStartup - t0 < 1.6) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/prof_{modo}_{ang}.png", 2); } }

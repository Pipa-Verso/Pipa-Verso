// Leva o jogador perto de um bicho da mata (espécie em bicho_ver.txt) e segura a câmera nele por 12 s, para foto da tela.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static PipaVerse.BichoMata b; static PipaVerse.Jogador j; static PipaVerse.CameraRig rig;
  public static string Run() { if (!Application.isPlaying) return "fora"; var esp = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/bicho_ver.txt").Trim();
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig;
    b = Object.FindObjectsByType<PipaVerse.BichoMata>(FindObjectsSortMode.None).Where(x => x.name.StartsWith(esp)).OrderBy(x => x.GetInstanceID()).FirstOrDefault(); if (b == null) return "nenhum " + esp;
    var d = Quaternion.Euler(0, 70f, 0) * b.transform.forward; j.Teleportar(b.transform.position + d * 4.5f);
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok " + b.transform.position.ToString("F0"); }
  static void T() { if (EditorApplication.timeSinceStartup - t0 > 12 || b == null || !Application.isPlaying) { EditorApplication.update -= T; return; } if (Time.timeScale == 0f) Time.timeScale = 1f;
    var a = b.transform.position - j.transform.position; rig.yaw = Mathf.Atan2(a.x, -a.z); rig.pitch = -0.15f; rig.distancia = 1.2f; } }

// Foto do balão: modo "dialogo" (tela como está) | "morador" (o morador mais perto do jogador fala)
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { static double t0; static string modo;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim(); string info = "";
    if (modo == "morador") { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position;
      var v = Object.FindObjectsByType<PipaVerse.VidaNpc>(FindObjectsSortMode.None).Where(x => { var sp = Camera.main.WorldToViewportPoint(x.transform.position + Vector3.up); return sp.z > 2 && sp.z < 25 && sp.x > 0.1f && sp.x < 0.9f && sp.y > 0.1f && sp.y < 0.9f && !Physics.Linecast(Camera.main.transform.position, x.transform.position + Vector3.up * 1.6f); }).OrderBy(x => (x.transform.position - j).sqrMagnitude).Take(2).ToList();
      if (v.Count > 0) { v[0].Falar("E aí, firmeza? Hoje o vento tá bom pra soltar pipa, hein!", true, 6f); info += v[0].name; }
      if (v.Count > 1) { v[1].Falar("Opa!", true, 6f); info += ", " + v[1].name; } }
    Time.timeScale = 1f; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "foto " + modo + " " + info; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 1.5) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/balao_{modo}.png", 1); } }

// agente EE 05/11: NVBoids com passo por distância — guarda a posição de cada pássaro, espera 1,5 s (EditorApplication.update) e
// conta quantos andaram e quanto (perto < 150 m / 150–300 m / > 300 m da câmera). Grava aves.txt na evidência. Só lê.
using System.Collections.Generic; using System.Reflection; using UnityEditor; using UnityEngine;
public static class Script {
  static Dictionary<Transform, Vector3> antes = new Dictionary<Transform, Vector3>(); static double t0; static Vector3 cam;
  public static string Run() {
    var fb = typeof(NVBoids).GetField("birdsTransform", BindingFlags.NonPublic | BindingFlags.Instance);
    antes.Clear(); cam = Camera.main.transform.position;
    foreach (var b in Object.FindObjectsByType<NVBoids>(FindObjectsSortMode.None)) { var ts = (Transform[])fb.GetValue(b); if (ts != null) foreach (var t in ts) if (t) antes[t] = t.position; }
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update += Tick; return "medindo " + antes.Count + " pássaros";
  }
  static void Tick() {
    if (EditorApplication.timeSinceStartup - t0 < 1.5) return; EditorApplication.update -= Tick;
    int[] n = new int[3], an = new int[3]; float[] dist = new float[3];
    foreach (var kv in antes) { if (!kv.Key) continue; float d = (kv.Value - cam).magnitude; int f = d < 150 ? 0 : d < 300 ? 1 : 2; n[f]++; float m = (kv.Key.position - kv.Value).magnitude; dist[f] += m; if (m > 0.1f) an[f]++; }
    string s = $"{System.DateTime.Now:HH:mm:ss} aves em 1,5 s: perto(<150 m) {an[0]}/{n[0]} andaram, média {(n[0] > 0 ? dist[0] / n[0] : 0):F1} m | 150–300 m {an[1]}/{n[1]}, média {(n[1] > 0 ? dist[1] / n[1] : 0):F1} m | >300 m {an[2]}/{n[2]}, média {(n[2] > 0 ? dist[2] / n[2] : 0):F1} m";
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/cpu-2026-11-05/aves.txt", s + "\n");
  }
}

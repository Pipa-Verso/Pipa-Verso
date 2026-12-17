using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Reflection; using System.Collections.Generic;
public static class Script { static double t0; static float h0, yaw0, pit0; static int k, e; static PipaVerse.CameraRig rig; static StringBuilder sb; static Renderer[] all;
  public static string Run() { if (!Application.isPlaying) return "fora"; h0 = PipaVerse.CicloDiaNoite.Hora; PipaVerse.CicloDiaNoite.DefinirHora(21f); Time.timeScale = 1f;
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig; yaw0 = rig.yaw; pit0 = rig.pitch;
    all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
    sb = new StringBuilder(); k = 0; e = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0; rig.yaw = yaw0 + k * Mathf.PI / 2f; rig.pitch = -0.05f;
    if (t < 0.5) return;
    var tex = ScreenCapture.CaptureScreenshotAsTexture(); var px = tex.GetPixels32(); int w = tex.width, h = tex.height; var cont = new Dictionary<string, int>(); int verdes = 0;
    for (int y = h / 3; y < h; y += 6) for (int x = 0; x < w; x += 6) { var c = px[y * w + x]; if (c.g > 70 && c.g > c.b + 15 && c.g >= c.r) { verdes++;
      var ray = Camera.main.ViewportPointToRay(new Vector3((float)x / w, (float)y / h)); Renderer best = null; float bd = 1e9f;
      foreach (var r in all) { if (r == null) continue; if (r.bounds.IntersectRay(ray, out float d) && d > 30f && d < bd) { bd = d; best = r; } }
      var key = best ? $"{best.name}[{best.sharedMaterial?.shader.name}:{best.sharedMaterial?.name} {bd:F0}m]" : "nada(céu?)"; cont[key] = cont.TryGetValue(key, out var v) ? v + 1 : 1; } }
    Object.Destroy(tex);
    sb.Append($"giro {k}: verdes {verdes} → " + string.Join(", ", cont.OrderByDescending(p => p.Value).Take(4).Select(p => p.Key + " x" + p.Value)) + " || ");
    k++; t0 = EditorApplication.timeSinceStartup;
    if (k >= 4) { EditorApplication.update -= T; rig.yaw = yaw0; rig.pitch = pit0; PipaVerse.CicloDiaNoite.DefinirHora(h0);
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", sb.ToString()); } } }

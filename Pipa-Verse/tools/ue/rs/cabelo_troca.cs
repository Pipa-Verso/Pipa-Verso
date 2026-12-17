// Teste: cabelo de TODOS os avatares com o material original do Genies (modo "original") ou com a nossa cópia fosca ("fosco"),
// e foto do jogador de costas (mesmo enquadramento sempre).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { static double t0; static string modo; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw0, f0;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim(); int n = 0;
    foreach (var tr in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(b => b.GetType().Name == "TingirRoupas")) {
      var foscos = tr.GetType().GetField("foscos", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tr) as IDictionary; if (foscos == null) continue;
      foreach (var r in tr.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var ms = r.sharedMaterials; bool mudou = false;
        for (int i = 0; i < ms.Length; i++) { if (ms[i] == null || !ms[i].shader.name.Contains("Hair")) continue;
          foreach (DictionaryEntry e in foscos) { var nossa = e.Key as Material; var orig = e.Value as Material;
            if (modo == "original" && ms[i] == nossa) { ms[i] = orig; mudou = true; n++; }
            else if (modo == "fosco" && ms[i] == orig) { ms[i] = nossa; mudou = true; n++; } } }
        if (mudou) r.sharedMaterials = ms; }
      tr.enabled = modo != "original";      // senão ele refaz a troca em 1 s
    }
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"modo {modo}: {n} materiais de cabelo trocados"; }
  static void T() { rig.yaw = yaw0; rig.distancia = 1.0f; rig.pitch = 0.1f; j.facing = f0 + Mathf.PI * 0.6f;
    if (EditorApplication.timeSinceStartup - t0 < 2.0) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/cab_{modo}.png", 2); } }

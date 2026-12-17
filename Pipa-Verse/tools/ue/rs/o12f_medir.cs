// o12f (12/11/2026): memória do editor e do conteúdo no Play (antes x depois do streaming no editor). Só lê.
using System.Linq; using UnityEngine; using UnityEngine.SceneManagement; using UnityEngine.Profiling;
public static class Script { public static string Run() {
  var pr = System.Diagnostics.Process.GetCurrentProcess(); pr.Refresh();
  long MB(long b) => b / 1048576;
  var sb = new System.Text.StringBuilder();
  sb.Append($"play={Application.isPlaying} t={Time.realtimeSinceStartup:F0}s | processo: ws {MB(pr.WorkingSet64)} MB, privado {MB(pr.PrivateMemorySize64)} MB");
  sb.Append($" | Profiler: alocado {MB(Profiler.GetTotalAllocatedMemoryLong())} MB, reservado {MB(Profiler.GetTotalReservedMemoryLong())} MB, mono {MB(Profiler.GetMonoUsedSizeLong())}/{MB(Profiler.GetMonoHeapSizeLong())} MB, gráfico {MB(Profiler.GetAllocatedMemoryForGraphicsDriver())} MB");
  int rend = 0, rendAtivos = 0, gos = 0, cols = 0; int cenas = SceneManager.sceneCount; int perto = 0, medio = 0, longe = 0;
  for (int i = 0; i < cenas; i++) {
    var s = SceneManager.GetSceneAt(i); if (!s.isLoaded) continue;
    if (s.name.StartsWith("Perto_")) perto++; else if (s.name.StartsWith("Medio_")) medio++; else if (s.name.StartsWith("Longe_")) longe++;
    foreach (var r in s.GetRootGameObjects()) {
      gos += r.GetComponentsInChildren<Transform>(true).Length;
      foreach (var x in r.GetComponentsInChildren<Renderer>(true)) { rend++; if (x.enabled && x.gameObject.activeInHierarchy && !x.forceRenderingOff) rendAtivos++; }
      cols += r.GetComponentsInChildren<Collider>(true).Length;
    }
  }
  var ativa = SceneManager.GetActiveScene();
  sb.Append($" | cenas {cenas} (perto {perto}, médio {medio}, longe {longe}); ativa {ativa.name} [{ativa.path}]; objetos nas cenas {gos}, renderizadores {rend} ({rendAtivos} desenháveis), colisores {cols}");
  sb.Append($" | assets na memória: malhas {Resources.FindObjectsOfTypeAll<Mesh>().Length}, texturas {Resources.FindObjectsOfTypeAll<Texture2D>().Length}, materiais {Resources.FindObjectsOfTypeAll<Material>().Length}");
  var j = PipaVerse.Jogador.Atual;
  if (j != null) sb.Append($" | jogador {j.transform.position}");
  sb.Append(" | setores: " + PipaVerse.Mundo.StreamingSetores.Estado);
  return sb.ToString();
} }

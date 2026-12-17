// 26/11/2026: SÓ LEITURA, em Play — peso do jogo (não do editor) pelo Profiler: alocado/reservado, texturas, malhas, vídeo,
// e o que há carregado (cenas, setores ativos). Não altera nada.
using UnityEngine; using UnityEngine.Profiling; using Unity.Profiling; using UnityEngine.SceneManagement; using System.Text;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  float MB(long b) => b / 1048576f;
  long Rec(string nome) { using (var r = ProfilerRecorder.StartNew(ProfilerCategory.Memory, nome)) { return r.Valid ? r.CurrentValue : -1; } }
  var s = new StringBuilder();
  s.Append($"alocado {MB(Profiler.GetTotalAllocatedMemoryLong()):F0} MB | reservado {MB(Profiler.GetTotalReservedMemoryLong()):F0} MB | mono {MB(Profiler.GetMonoUsedSizeLong()):F0} MB | vídeo (driver) {MB(Profiler.GetAllocatedMemoryForGraphicsDriver()):F0} MB");
  foreach (var n in new[] { "Texture Memory", "Mesh Memory", "Gfx Used Memory", "System Used Memory", "Total Used Memory" }) { long v = Rec(n); s.Append($" | {n} {(v < 0 ? "n/d" : MB(v).ToString("F0") + " MB")}"); }
  s.Append($" | texturas carregadas {Resources.FindObjectsOfTypeAll<Texture>().Length} | malhas {Resources.FindObjectsOfTypeAll<Mesh>().Length}");
  s.Append(" | cenas:"); for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s.Append($" {c.name}({(c.isLoaded ? c.rootCount : 0)})"); }
  var j = Camera.main; if (j != null) s.Append($" | câmera em {j.transform.position}");
  return s.ToString(); } }

// 12/11/2026 (o12a): mede no Play os colisores da cidade: quantos MeshColliders/BoxColliders, tri e memória das malhas de
// colisão (Profiler.GetRuntimeMemorySizeLong), memória total alocada e a memória da física (contador do Profiler).
using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.Profiling; using Unity.Profiling;
public static class Script { public static string Run() {
  var mcs = Resources.FindObjectsOfTypeAll<MeshCollider>().Where(c => c != null && c.gameObject.scene.IsValid()).ToList();
  var ativos = mcs.Where(c => c.enabled && c.gameObject.activeInHierarchy).ToList();
  int box = Resources.FindObjectsOfTypeAll<BoxCollider>().Count(c => c != null && c.gameObject.scene.IsValid());
  var malhas = new HashSet<Mesh>(mcs.Where(c => c.sharedMesh != null).Select(c => c.sharedMesh));
  long tri = 0, mem = 0; foreach (var m in malhas) { for (int s = 0; s < m.subMeshCount; s++) tri += m.GetIndexCount(s) / 3; mem += Profiler.GetRuntimeMemorySizeLong(m); }
  string fis = "";
  foreach (var nome in new[] { "Physics Used Memory", "Total Used Memory", "Total Reserved Memory", "System Used Memory" }) {
    using (var r = ProfilerRecorder.StartNew(ProfilerCategory.Memory, nome)) fis += $" {nome}={(r.Valid ? (r.CurrentValue / 1048576.0).ToString("F0") + " MB" : "n/d")};"; }
  return $"MeshCollider={mcs.Count} (ativos {ativos.Count}) BoxCollider={box} malhasColisao={malhas.Count} tri={tri:N0} memMalhasColisao={mem / 1048576.0:F0} MB " +
         $"alocado={Profiler.GetTotalAllocatedMemoryLong() / 1048576.0:F0} MB reservado={Profiler.GetTotalReservedMemoryLong() / 1048576.0:F0} MB;{fis}";
} }

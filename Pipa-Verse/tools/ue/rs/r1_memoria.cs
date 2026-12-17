// R1: SÓ LEITURA — memória das malhas novas da Laje Nova (por LOD e colisor) e memória de vídeo do editor
using UnityEngine; using UnityEditor; using UnityEngine.Profiling; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var pai = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas"); if (!pai) return "sem LN_R1_Ruas";
  long[] mem = new long[3]; long[] vt = new long[3]; long col = 0; var vistos = new HashSet<Mesh>();
  foreach (var mf in pai.GetComponentsInChildren<MeshFilter>(true)) { var m = mf.sharedMesh; if (!m || !vistos.Add(m)) continue; int k = mf.name.EndsWith("LOD0") ? 0 : mf.name.EndsWith("LOD1") ? 1 : 2; mem[k] += Profiler.GetRuntimeMemorySizeLong(m); vt[k] += m.vertexCount; }
  foreach (var mc in pai.GetComponentsInChildren<MeshCollider>(true)) if (mc.sharedMesh && vistos.Add(mc.sharedMesh)) col += Profiler.GetRuntimeMemorySizeLong(mc.sharedMesh);
  long gfx = Profiler.GetAllocatedMemoryForGraphicsDriver();
  return $"LOD0 {vt[0]} vért {mem[0] / 1048576f:F1} MB | LOD1 {vt[1]} vért {mem[1] / 1048576f:F1} MB | LOD2 {vt[2]} vért {mem[2] / 1048576f:F1} MB | colisores {col / 1048576f:F1} MB | driver gráfico alocado {gfx / 1048576f:F0} MB | placa {SystemInfo.graphicsMemorySize} MB";
} }

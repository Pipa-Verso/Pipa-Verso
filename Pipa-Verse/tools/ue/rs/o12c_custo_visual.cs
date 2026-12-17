// o12c: quanto pesam as malhas/texturas do modelo posto no estacionado (só o que já está carregado)
using System.Collections.Generic; using UnityEngine; using UnityEngine.Profiling;
public static class Script { public static string Run() {
  var c = GameObject.Find("PovoamentoCidade/carro_Centro_1"); if (c == null) return "sem carro";
  var ce = c.GetComponent<PipaVerse.CarroEstacionado>(); if (ce == null || ce.visual == null) return "sem modelo posto";
  var ms = new HashSet<Mesh>(); var ts = new HashSet<Texture>();
  foreach (var mf in ce.visual.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) ms.Add(mf.sharedMesh);
  foreach (var r in ce.visual.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) { if (!m) continue; foreach (var id in m.GetTexturePropertyNameIDs()) { var t = m.GetTexture(id); if (t) ts.Add(t); } }
  long a = 0, b = 0; foreach (var m in ms) a += Profiler.GetRuntimeMemorySizeLong(m); foreach (var t in ts) b += Profiler.GetRuntimeMemorySizeLong(t);
  int col = ce.visual.GetComponentsInChildren<Collider>(true).Length;
  return $"{ce.modelo}: {ms.Count} malhas {a/1048576.0:F1} MB, {ts.Count} texturas {b/1048576.0:F1} MB, {col} colisores"; } }

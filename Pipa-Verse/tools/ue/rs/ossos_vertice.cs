using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var smr = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).First(r => r.sharedMaterials.Any(m => m != null && m.shader != null && m.shader.name.Contains("Hair")) && r.sharedMesh != null && r.sharedMesh.isReadable); var mesh = smr.sharedMesh;
  int sub = System.Array.FindIndex(smr.sharedMaterials, m => m != null && m.shader.name.Contains("Hair"));
  var bpv = mesh.GetBonesPerVertex(); var hair = new System.Collections.Generic.HashSet<int>(mesh.GetTriangles(sub));
  int maxAll = 0, maxHair = 0, hairMais4 = 0, todosMais4 = 0; for (int i = 0; i < bpv.Length; i++) { int b = bpv[i]; if (b > maxAll) maxAll = b; if (b > 4) todosMais4++; if (hair.Contains(i)) { if (b > maxHair) maxHair = b; if (b > 4) hairMais4++; } }
  return $"{smr.transform.root.name}/{smr.name} | skinWeights atual {QualitySettings.skinWeights} | malha: máx {maxAll} ossos/vértice ({todosMais4} vértices com >4) | cabelo: máx {maxHair} ({hairMais4} de {hair.Count} vértices com >4) | smr.quality {smr.quality}"; } }

using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var g0 = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_LOD0"); var W = g0.transform.localToWorldMatrix;
  var m = g0.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var mats = g0.GetComponent<Renderer>().sharedMaterials; var sb = new StringBuilder("mesh " + m.name + " v=" + v.Length + " | ");
  var cols = g0.GetComponentsInChildren<MeshCollider>(true).Select(c => c.name + ":" + (c.sharedMesh ? c.sharedMesh.name : "null")); sb.Append("cols " + string.Join(",", cols) + " | ");
  for (int s = 0; s < m.subMeshCount; s++) { var idx = m.GetIndices(s).Distinct().Where(i => v[i].x > 138).ToList(); if (idx.Count == 0) continue;
    sb.Append($"sub{s} {mats[s]?.name} n={idx.Count} y[{idx.Min(i => v[i].y):F3},{idx.Max(i => v[i].y):F3}] x[{idx.Min(i=>v[i].x):F1},{idx.Max(i=>v[i].x):F1}] z[{idx.Min(i=>v[i].z):F1},{idx.Max(i=>v[i].z):F1}]; ");
    // vértices abaixo do chão vizinho 0,25
    var baixo = idx.Where(i => v[i].y < 0.24f).ToList(); if (baixo.Count > 0) sb.Append($" abaixo0.24={baixo.Count} ex {v[baixo[0]]:F2}; "); }
  return sb.ToString(); } }

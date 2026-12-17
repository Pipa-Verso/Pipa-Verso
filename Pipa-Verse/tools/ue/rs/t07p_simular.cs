// 29/10 T07 desempenho: SÓ LEITURA — quanto cada malha pesada das casas cai com o UnityMeshSimplifier: sem perda (lossless) e 50 % com silhueta/bordas/costuras de UV preservadas.
using UnityEngine; using UnityMeshSimplifier; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var sb = new StringBuilder(); var feitos = new HashSet<Mesh>();
  foreach (var p in new[] { "ReeloCityBairros/CasasNovas/Praca", "ReeloCityBairros/CasasNovas/LajeNova_Favela" }) { var g = GameObject.Find(p); var vistos = new HashSet<string>();
    foreach (Transform u in g.transform) { var lg = u.GetComponentInChildren<LODGroup>(); if (!lg) continue; foreach (var r in lg.GetLODs()[0].renderers) { if (!r) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || mf.sharedMesh.triangles.Length / 3 < 3000 || !feitos.Add(mf.sharedMesh)) continue;
      var m = mf.sharedMesh; int t0 = m.triangles.Length / 3; var op = SimplificationOptions.Default; op.PreserveBorderEdges = true; op.PreserveUVSeamEdges = true; op.PreserveSurfaceCurvature = true; op.EnableSmartLink = true;
      var s1 = new MeshSimplifier(); s1.SimplificationOptions = op; s1.Initialize(m); s1.SimplifyMeshLossless(); var a = s1.ToMesh(); int tl = a.triangles.Length / 3; Object.DestroyImmediate(a);
      var s2 = new MeshSimplifier(); s2.SimplificationOptions = op; s2.Initialize(m); s2.SimplifyMesh(0.5f); var b = s2.ToMesh(); int t5 = b.triangles.Length / 3; Object.DestroyImmediate(b);
      sb.AppendLine($"{m.name}\ttris={t0}\tsem_perda={tl}\t50%={t5}\tsub={m.subMeshCount}"); } } }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/simplificar_simular.txt", sb.ToString()); return sb.ToString().Replace("\n", " | ").Replace("\t", " "); } }

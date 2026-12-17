// o12a: grava posições/índices de algumas malhas (por nome) em .bin para analisar o simplificador fora do Unity
using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static class Script { public static string Run() { var s = "";
  foreach (var nome in new[] { "LN_R1_Q-1_5_COL", "R1_MalhaViaria_Calcadas" }) {
    Mesh m = null;
    foreach (var g in AssetDatabase.FindAssets(nome)) { var p = AssetDatabase.GUIDToAssetPath(g); m = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().FirstOrDefault(x => x.name.StartsWith(nome)); if (m != null) { s += p + " "; break; } }
    if (m == null) { s += nome + "=? "; continue; }
    using (var arr = Mesh.AcquireReadOnlyMeshData(m)) { var d = arr[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
      using (var w = new BinaryWriter(File.Create("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/" + nome + ".bin"))) {
        w.Write(v.Length); foreach (var p in v) { w.Write(p.x); w.Write(p.y); w.Write(p.z); }
        int tot = 0; for (int i = 0; i < d.subMeshCount; i++) tot += d.GetSubMesh(i).indexCount; w.Write(tot);
        for (int i = 0; i < d.subMeshCount; i++) { var idx = new Unity.Collections.NativeArray<int>(d.GetSubMesh(i).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(idx, i); foreach (var x in idx) w.Write(x); idx.Dispose(); } }
      s += $"{m.name} v={v.Length} sub={d.subMeshCount}; "; v.Dispose(); } }
  return s; } }

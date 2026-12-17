// 21/10/2026 T26: só leitura — despeja triângulos de topo das calçadas (x,z,y por vértice + id do objeto)
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO;
public static class Script {
  public static string Run() {
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T26_calcadas_malfeitas/";
    var bw = new BinaryWriter(File.Create(dir + "calc_tris.bin")); var nomes = new StringBuilder(); int id = 0; long nt = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var mats = r.sharedMaterials;
      if (!mats.Any(m => m && (m.name.ToLower().Contains("calc") || m.name.ToLower().Contains("passeio")))) continue;
      if (r.GetComponentInParent<LODGroup>() is LODGroup lg) { var lods = lg.GetLODs(); if (lods.Length > 0 && !lods[0].renderers.Contains(r)) continue; }
      var m = mf.sharedMesh; var V = m.vertices; var M = r.transform.localToWorldMatrix;
      string path = r.name; var tp = r.transform.parent; while (tp) { path = tp.name + "/" + path; tp = tp.parent; }
      for (int s = 0; s < m.subMeshCount && s < mats.Length; s++) {
        if (!mats[s] || !(mats[s].name.ToLower().Contains("calc") || mats[s].name.ToLower().Contains("passeio"))) continue;
        nomes.AppendLine($"{id}\t{path}\t{s}\t{mats[s].name}"); var tr = m.GetTriangles(s);
        for (int i = 0; i < tr.Length; i += 3) { var a = M.MultiplyPoint3x4(V[tr[i]]); var b = M.MultiplyPoint3x4(V[tr[i+1]]); var c = M.MultiplyPoint3x4(V[tr[i+2]]); var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f || Mathf.Abs(n.normalized.y) < 0.85f) continue;
          bw.Write(id); foreach (var p in new[] { a, b, c }) { bw.Write(p.x); bw.Write(p.y); bw.Write(p.z); } nt++; }
        id++; } }
    bw.Close(); File.WriteAllText(dir + "calc_nomes.tsv", nomes.ToString()); return $"ids={id} tris={nt}";
  } }

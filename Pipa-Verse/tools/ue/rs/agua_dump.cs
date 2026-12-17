// [07/10/2026] Item 2 (bordas do lago): triângulos (XZ) das águas (Lago_agua, Riacho_agua) para o campo de distância (lago_campo.py).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("ReeloCityBairros").transform; var s = "";
  using (var bw = new System.IO.BinaryWriter(System.IO.File.Create("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/agua_tris.bin"))) {
    var mfs = raiz.GetComponentsInChildren<MeshFilter>(false).Where(m => m.name == "Lago_agua" || m.name == "Riacho_agua").ToList(); bw.Write(mfs.Count);
    foreach (var mf in mfs) { var V = mf.sharedMesh.vertices; var T = mf.sharedMesh.triangles; var M = mf.transform.localToWorldMatrix; bw.Write(T.Length / 3);
      for (int k = 0; k < T.Length; k++) { var w = M.MultiplyPoint3x4(V[T[k]]); bw.Write(w.x); bw.Write(w.y); bw.Write(w.z); }
      s += $"{mf.name} {T.Length / 3} tri b {mf.GetComponent<Renderer>().bounds.min:F0}-{mf.GetComponent<Renderer>().bounds.max:F0}; "; } }
  foreach (var n in new[] { "Chao_lago", "Chao_lago_margem", "Chao_grama_cidade", "Leito_riacho" }) { var t = raiz.Find(n); if (t) s += $"{n} mat {t.GetComponent<Renderer>().sharedMaterial.name} b {t.GetComponent<Renderer>().bounds.min:F0}-{t.GetComponent<Renderer>().bounds.max:F0}; "; }
  return s; } }

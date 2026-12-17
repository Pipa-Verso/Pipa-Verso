// [07/10/2026] Corte da Rampa Direita no Patamar_Medio (Laje Nova) — passo 1: malha do Patamar_Medio em coordenadas de mundo
// (vértices, uv, triângulos por submalha) e os materiais, para o Python recortar (tools/malha/corte_rampa.py).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var t = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_LajeNova"); var pm = t.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Patamar_Medio");
  var m = pm.sharedMesh; var V = m.vertices; var UV = m.uv; var M = pm.transform.localToWorldMatrix;
  using (var bw = new System.IO.BinaryWriter(System.IO.File.Create("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/patamar.bin"))) {
    bw.Write(V.Length); bw.Write(m.subMeshCount);
    for (int i = 0; i < V.Length; i++) { var w = M.MultiplyPoint3x4(V[i]); bw.Write(w.x); bw.Write(w.y); bw.Write(w.z); var u = UV != null && UV.Length == V.Length ? UV[i] : Vector2.zero; bw.Write(u.x); bw.Write(u.y); }
    for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); bw.Write(T.Length); foreach (var k in T) bw.Write(k); }
  }
  // a rampa (asfalto + calçada) em mundo: o corredor do corte e a cota da pista
  using (var bw = new System.IO.BinaryWriter(System.IO.File.Create("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/rampa_corredor.bin"))) {
    var mv = GameObject.Find("ReeloCityBairros/MalhaViaria").transform;
    var ps = new[] { "Asfalto_Rampa_Direita", "Calcada_Rampa_Direita" }.Select(n => mv.Find(n).GetComponent<MeshFilter>()).ToArray();
    bw.Write(ps.Length);
    foreach (var f in ps) { var mm = f.sharedMesh; var VV = mm.vertices; var TT = mm.triangles; var MM = f.transform.localToWorldMatrix; bw.Write(TT.Length / 3);
      for (int k = 0; k < TT.Length; k++) { var w = MM.MultiplyPoint3x4(VV[TT[k]]); bw.Write(w.x); bw.Write(w.y); bw.Write(w.z); } }
  }
  var r = pm.GetComponent<MeshRenderer>();
  return $"{AssetDatabase.GetAssetPath(m)} | {m.name} v{V.Length} sub{m.subMeshCount} tris {m.triangles.Length / 3} | mats {string.Join(",", r.sharedMaterials.Select(x => x.name))} | escala {pm.transform.lossyScale} pai {pm.transform.parent.name}";
} }

// 19/10/2026 (painel fosco) — SÓ LEITURA: em PF_Shop_ReeloPipas, para cada renderer/material, quantos triângulos ficam no
// painel da parede de pipas (x 29,4..29,85, y 0,9..2,9, z 52,2..54,6) e quantos no resto — diz se o material é só do painel.
using UnityEngine; using System.Text; using Unity.Collections;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("PF_Shop_ReeloPipas"); if (raiz == null) return "sem PF_Shop_ReeloPipas";
  var sb = new StringBuilder(); var cx = new Bounds(new Vector3(29.62f, 1.9f, 53.4f), new Vector3(0.5f, 2.0f, 2.4f));
  foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true)) {
    var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
    var M = mf.transform.localToWorldMatrix; var mats = mr.sharedMaterials;
    using (var dd = Mesh.AcquireReadOnlyMeshData(mf.sharedMesh)) { var d = dd[0];
      var v = new NativeArray<Vector3>(d.vertexCount, Allocator.Temp); d.GetVertices(v);
      for (int s = 0; s < d.subMeshCount; s++) {
        var ia = new NativeArray<int>(d.GetSubMesh(s).indexCount, Allocator.Temp); d.GetIndices(ia, s);
        int dentro = 0, fora = 0;
        for (int i = 0; i < ia.Length; i += 3) { var c = (M.MultiplyPoint3x4(v[ia[i]]) + M.MultiplyPoint3x4(v[ia[i + 1]]) + M.MultiplyPoint3x4(v[ia[i + 2]])) / 3f; if (cx.Contains(c)) dentro++; else fora++; }
        ia.Dispose();
        if (dentro > 0) { var m = s < mats.Length ? mats[s] : null;
          sb.Append($"[{mr.name} sub{s} {(m ? m.name : "null")} shader={(m ? m.shader.name : "")} liso={(m && m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : -1):0.00} metal={(m && m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1):0.00} gloss={(m && m.HasProperty("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap").name : "-")} painel={dentro} resto={fora}] "); } }
      v.Dispose(); } }
  // quem mais usa os mesmos materiais na cena
  return sb.ToString(); } }

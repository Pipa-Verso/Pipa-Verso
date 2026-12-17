// T13 v2: mede, na cena, a área da foto de cada quadro (submalha com Foto_i_compr): tamanho no mundo e faixa de UV. Só leitura.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var mats = r.sharedMaterials; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
    for (int s = 0; s < mats.Length; s++) {
      if (!mats[s] || !mats[s].name.StartsWith("Foto_")) continue;
      var m = mf.sharedMesh; if (!m.isReadable) { sb.Append(r.name + " ilegível\n"); continue; }
      int sub = Mathf.Min(s, m.subMeshCount - 1); var idx = m.GetIndices(sub).Distinct().ToArray();
      var vs = m.vertices; var uv = m.uv; var M = r.transform.localToWorldMatrix;
      var w = idx.Select(i => M.MultiplyPoint3x4(vs[i])).ToArray();
      var u = idx.Select(i => uv[i]).ToArray();
      // eixos do retângulo: maior variação horizontal e vertical
      var mn = w.Aggregate(Vector3.positiveInfinity, Vector3.Min); var mx = w.Aggregate(Vector3.negativeInfinity, Vector3.Max);
      float largura = new Vector2(mx.x - mn.x, mx.z - mn.z).magnitude, altura = mx.y - mn.y;
      var umn = u.Aggregate(new Vector2(9, 9), Vector2.Min); var umx = u.Aggregate(new Vector2(-9, -9), Vector2.Max);
      // tamanho de 1 U e 1 V em metros: pelo vértice de U máx e U mín
      sb.Append($"{r.name} mat={mats[s].name} sub={sub} verts={idx.Length} mundo L={largura:F4} A={altura:F4} L/A={largura / altura:F4} uv=({umn.x:F3},{umn.y:F3})-({umx.x:F3},{umx.y:F3}) du/dv={(umx.x - umn.x) / (umx.y - umn.y):F4} pos={r.bounds.center.ToString("F2")}\n");
    }
  }
  return sb.ToString();
}}

using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  Physics.SyncTransforms();
  var pedra = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n");
  // bounding da parte obj5 da pedra
  var pm = pedra.GetComponent<MeshFilter>().sharedMesh; var pv = pm.vertices; float mnx=999,mxx=-999,mnz=999,mxz=-999; for (int i = 4804; i < pv.Length; i++) { mnx=Mathf.Min(mnx,pv[i].x); mxx=Mathf.Max(mxx,pv[i].x); mnz=Mathf.Min(mnz,pv[i].z); mxz=Mathf.Max(mxz,pv[i].z); }
  o.AppendLine("pedra v=" + pv.Length + " parte obj5 (idx>=4804) x " + mnx + ".." + mxx + " z " + mnz + ".." + mxz + " ; idx 4803=" + pv[4803] + " 4804=" + pv[4804]);
  var vizinhos = new Dictionary<Collider, int>(); var bordas = new List<string>();
  // furos: pontos que batem na pedra; vizinhos: pontos a <=6 cm de um furo que batem em outro
  var furo = new HashSet<(int,int)>(); var quem = new Dictionary<(int,int), RaycastHit>();
  for (int i = 0; i < 650; i++) for (int j = 0; j < 70; j++) { float x = 57.5f + i * 0.02f, z = 72.9f + j * 0.02f;
    if (Physics.Raycast(new Vector3(x, 3, z), Vector3.down, out var h, 5, ~0, QueryTriggerInteraction.Ignore)) { quem[(i,j)] = h; if (h.collider.gameObject == pedra) furo.Add((i,j)); } }
  o.AppendLine("pontos de furo (pedra) = " + furo.Count);
  var amostras = new Dictionary<string, List<RaycastHit>>();
  foreach (var (i,j) in furo) for (int di = -3; di <= 3; di++) for (int dj = -3; dj <= 3; dj++) { var k = (i+di, j+dj); if (!quem.TryGetValue(k, out var h) || h.collider.gameObject == pedra) continue; var n = P(h.collider.transform); if (!amostras.ContainsKey(n)) amostras[n] = new List<RaycastHit>(); amostras[n].Add(h); }
  foreach (var kv in amostras) { var h0 = kv.Value[0]; var mc = h0.collider as MeshCollider; var mf = h0.collider.GetComponent<MeshFilter>(); var mr = h0.collider.GetComponent<MeshRenderer>();
    o.AppendLine("VIZINHO " + kv.Key + " n=" + kv.Value.Count + " y " + kv.Value.Min(h => h.point.y).ToString("F4") + ".." + kv.Value.Max(h => h.point.y).ToString("F4") + " colMesh=" + (mc ? AssetDatabase.GetAssetPath(mc.sharedMesh) + ":" + mc.sharedMesh.name + " v=" + mc.sharedMesh.vertexCount : "-") + " mf=" + (mf ? AssetDatabase.GetAssetPath(mf.sharedMesh) + ":" + mf.sharedMesh.name + " v=" + mf.sharedMesh.vertexCount + " sub=" + mf.sharedMesh.subMeshCount + " readable=" + mf.sharedMesh.isReadable + " idx=" + mf.sharedMesh.indexFormat : "-") + " mats=" + (mr ? string.Join(",", mr.sharedMaterials.Select(m => m ? m.name : "null")) : "-") + " pos=" + h0.collider.transform.position + " rot=" + h0.collider.transform.eulerAngles + " esc=" + h0.collider.transform.lossyScale + " mesmaMalha=" + (mc && mf && mc.sharedMesh == mf.sharedMesh));
    // submesh e UV
    if (mc && mf && mc.sharedMesh == mf.sharedMesh) { var m = mf.sharedMesh; var uv = m.uv; var tris = m.triangles; var subOf = new int[tris.Length / 3]; for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); for (int t = d.indexStart / 3; t < (d.indexStart + d.indexCount) / 3; t++) subOf[t] = s; }
      var subs = kv.Value.GroupBy(h => subOf[h.triangleIndex]).Select(g => "sub" + g.Key + "(" + mr.sharedMaterials[g.Key].name + ")x" + g.Count()); o.AppendLine("   submalhas: " + string.Join(" ", subs));
      foreach (var h in kv.Value.Where((h, ix) => ix % Mathf.Max(1, kv.Value.Count / 6) == 0).Take(8)) o.AppendLine("   p=" + h.point.ToString("F3") + " uv=" + h.textureCoord.ToString("F4") + " n=" + h.normal.ToString("F3") + " tri=" + h.triangleIndex); }
  }
  return o.ToString(); }}

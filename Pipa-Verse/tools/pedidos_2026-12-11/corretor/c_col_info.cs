using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var l = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => c.name.StartsWith("LN_R1_Q2_4")).ToList();
  string s = string.Join(" | ", l.Select(c => { var t = c.transform; string p = t.name; var q = t.parent; for (int i = 0; i < 3 && q; i++) { p = q.name + "/" + p; q = q.parent; } return p + " mesh=" + (c.sharedMesh ? c.sharedMesh.name + " @" + AssetDatabase.GetAssetPath(c.sharedMesh) + " v=" + c.sharedMesh.vertexCount + " sub=" + c.sharedMesh.subMeshCount : "null"); }));
  var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name == "LN_R1_Q2_4_LOD0"); var m = go.GetComponent<MeshFilter>().sharedMesh; var W = go.transform.localToWorldMatrix; var v = m.vertices; var uv = m.uv;
  for (int k = 0; k < 4; k++) { var ix = m.GetIndices(k).Distinct().Take(3).ToList(); s += $" || s{k}: " + string.Join(" ", ix.Select(i => $"{W.MultiplyPoint3x4(v[i]):F2}->{uv[i]:F3}")); }
  return s + " | escala " + go.transform.lossyScale + " rot " + go.transform.rotation.eulerAngles; } }

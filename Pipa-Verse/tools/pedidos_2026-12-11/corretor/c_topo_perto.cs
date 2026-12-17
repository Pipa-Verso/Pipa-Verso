// Pedido 11/12 item 9 (investigação): faces de cada submalha (velha e quadras) a < 1,5 m de (277,51;471,36): material, n.y, y.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var P0 = new Vector2(277.51f, 471.36f); string r = "";
  foreach (var mr in new[]{ GameObject.Find("MalhaViaria/Calcadas").GetComponent<MeshRenderer>() }.Concat(GameObject.Find("ReeloCityBairros/Bairro_Centro").GetComponentsInChildren<MeshRenderer>().Where(x => x.name.StartsWith("Calcada_quadra_")))) {
    var m = mr.GetComponent<MeshFilter>().sharedMesh; var W = mr.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); int n = 0; float ny0 = 9, ny1 = -9, y0 = 9, y1 = -9;
      for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var C = v[t[i+2]]; if (new[]{ A, B, C }.Min(p => (new Vector2(p.x, p.z) - P0).magnitude) > 1.5f) continue; var nn = Vector3.Cross(B - A, C - A).normalized; n++; ny0 = Mathf.Min(ny0, nn.y); ny1 = Mathf.Max(ny1, nn.y); y0 = Mathf.Min(y0, A.y, B.y, C.y); y1 = Mathf.Max(y1, A.y, B.y, C.y); }
      if (n > 0) r += $"[{mr.name} sub{s} {(s < mr.sharedMaterials.Length && mr.sharedMaterials[s] ? mr.sharedMaterials[s].name : "?")} {n} faces n.y {ny0:F2}…{ny1:F2} y {y0:F3}…{y1:F3}] "; } }
  return r; } }

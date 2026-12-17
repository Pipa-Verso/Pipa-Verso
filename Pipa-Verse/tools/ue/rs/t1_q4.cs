using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas"); var m = g.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var M = g.transform.localToWorldMatrix; var s = m.name + "\n"; var mr = g.GetComponent<MeshRenderer>();
  for (int q = 0; q < m.subMeshCount; q++) { var t = m.GetTriangles(q); for (int i = 0; i < t.Length; i += 3) { var w = new[] { M.MultiplyPoint3x4(V[t[i]]), M.MultiplyPoint3x4(V[t[i + 1]]), M.MultiplyPoint3x4(V[t[i + 2]]) }; var c = (w[0] + w[1] + w[2]) / 3;
    if (Mathf.Abs(c.x - 404.4f) < 0.8f && Mathf.Abs(c.z - 479.6f) < 0.8f && w.Max(p => p.y) > 0.25f) s += mr.sharedMaterials[q].name + " " + string.Join(" ", w.Select(p => $"({p.x:F2},{p.y:F2},{p.z:F2})")) + "\n"; } }
  return s; } }

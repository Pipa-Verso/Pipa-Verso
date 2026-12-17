using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g = GameObject.Find("ReeloCityBairros/Bairro_Praca/Asfalto_ruas"); var m = g.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var t = m.triangles; var M = g.transform.localToWorldMatrix; var s = "";
  for (int i = 0; i < t.Length; i += 3) { var w = new[] { M.MultiplyPoint3x4(V[t[i]]), M.MultiplyPoint3x4(V[t[i + 1]]), M.MultiplyPoint3x4(V[t[i + 2]]) }; if (i / 3 == 127 || i / 3 == 126 || i / 3 == 128) s += i / 3 + ": " + string.Join(" ", w.Select(p => $"({p.x:F2},{p.y:F2},{p.z:F2})")) + "\n"; }
  return s; } }

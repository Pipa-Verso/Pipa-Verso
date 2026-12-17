// Pedido 11/12 item 9 (conferência): normal das paredes da guia velha na curva sul (x 278–280, z 471–472) e onde ficou a faixa de topo nova
// (faces de topo da Calcada_quadra_21 com y 0,152 perto de (277,9; 471,4)): a rua é para +z ali (centro do cruzamento ~ (276; 479)).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { string r = "";
  var mv = GameObject.Find("MalhaViaria/Calcadas"); var m = mv.GetComponent<MeshFilter>().sharedMesh; var W = mv.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var t = m.GetTriangles(4);
  for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var C = v[t[i+2]]; var c = (A + B + C) / 3f; if (c.x < 278.6f || c.x > 279.4f || c.z < 471 || c.z > 472) continue; var n = Vector3.Cross(B - A, C - A).normalized; r += $"velha parede ({c.x:F2};{c.z:F2}) n.z {n.z:F2}; "; }
  var q = GameObject.Find("ReeloCityBairros/Bairro_Centro/Calcada_quadra_21"); var mq = q.GetComponent<MeshFilter>().sharedMesh; var Wq = q.transform.localToWorldMatrix; var vq = mq.vertices.Select(p => Wq.MultiplyPoint3x4(p)).ToArray();
  float zmin = 999, zmax = -999; int n2 = 0; for (int s = 0; s < mq.subMeshCount; s++) { var tq = mq.GetTriangles(s); for (int i = 0; i < tq.Length; i += 3) foreach (var j in new[]{ tq[i], tq[i+1], tq[i+2] }) { var p = vq[j]; if (Mathf.Abs(p.y - 0.152f) < 1e-4f && p.x > 277.7f && p.x < 278.1f) { zmin = Mathf.Min(zmin, p.z); zmax = Mathf.Max(zmax, p.z); n2++; } } }
  return r + $"| faixa nova (y 0,152) em x 277,7–278,1: z {zmin:F2}…{zmax:F2} ({n2} vértices); guia velha ali em z ≈ 471,38"; } }

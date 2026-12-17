using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var g0 = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_LOD0"); var W = g0.transform.localToWorldMatrix;
  var m = g0.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var sb = new StringBuilder();
  var cal = m.GetIndices(2).Distinct().Where(i => v[i].x > 120).Select(i => v[i]).ToList(); var con = m.GetIndices(3).Distinct().Where(i => v[i].x > 120).Select(i => v[i]).ToList();
  var all = m.vertices.Length; var bb = m.bounds; sb.Append($"bounds world {W.MultiplyPoint3x4(bb.min):F1}->{W.MultiplyPoint3x4(bb.max):F1} | ");
  var hist = new int[8]; float maxd = 0; Vector3 ex = Vector3.zero;
  foreach (var p in con) { float d = cal.Min(q => (new Vector2(p.x - q.x, p.z - q.z)).magnitude); int k = Mathf.Min(7, (int)(d / 0.25f)); hist[k]++; if (d > maxd) { maxd = d; ex = p; } }
  sb.Append("dist concreto->calcada (0,25 m): " + string.Join(",", hist) + $" max {maxd:F2} em {ex:F2} | ");
  // concreto por faixa de y
  sb.Append("conc y<0.26: " + con.Count(p => p.y < 0.26f) + " ; y>0.5: " + con.Count(p => p.y > 0.5f));
  // perfil: pontos de concreto em z=264 +-0.3, x>150
  sb.Append(" | perfil z~264: " + string.Join(" ", con.Where(p => Mathf.Abs(p.z - 264.5f) < 0.4f && p.x > 152).OrderBy(p => p.x).Select(p => $"({p.x:F2},{p.y:F2})")));
  sb.Append(" | cal z~264: " + string.Join(" ", cal.Where(p => Mathf.Abs(p.z - 264.5f) < 0.4f && p.x > 152).OrderBy(p => p.x).Select(p => $"({p.x:F2},{p.y:F2})")));
  return sb.ToString(); } }

// Pedido 11/12 item 9: triângulos de MalhaViaria/Calcadas e da Calcada_quadra_21 a menos de r do ponto ARG "x;z;r" (centro, y, normal, submalha)
using UnityEngine; using System.Linq; using System.Text; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';').Select(s => float.Parse(s, ci)).ToArray(); var sb = new StringBuilder();
  foreach (var nome in new[]{ "MalhaViaria/Calcadas", "ReeloCityBairros/Bairro_Centro/Calcada_quadra_21" }) { var g = GameObject.Find(nome); if (!g) { sb.Append(nome + " ?\n"); continue; } var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var mats = g.GetComponent<Renderer>().sharedMaterials;
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var c = (v[t[i]] + v[t[i+1]] + v[t[i+2]]) / 3f; if (new Vector2(c.x - a[0], c.z - a[1]).magnitude > a[2]) continue; var n = Vector3.Cross(v[t[i+1]] - v[t[i]], v[t[i+2]] - v[t[i]]).normalized;
      sb.Append($"{g.name}[{s}:{mats[s].name}] c=({c.x:F2};{c.y:F3};{c.z:F2}) n=({n.x:F2};{n.y:F2};{n.z:F2}) y {new[]{v[t[i]].y,v[t[i+1]].y,v[t[i+2]].y}.Min():F3}..{new[]{v[t[i]].y,v[t[i+1]].y,v[t[i+2]].y}.Max():F3}\n"); } } }
  return sb.ToString(); } }

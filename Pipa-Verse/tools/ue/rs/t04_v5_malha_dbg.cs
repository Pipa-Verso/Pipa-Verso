using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  var go = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04/Muro_Campinho_Norte"); var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var M = mf.transform.localToWorldMatrix;
  var v = m.vertices.Select(q => M.MultiplyPoint3x4(q)).ToArray(); var nr = m.normals;
  var c0 = new Vector3(22.045f, 0, 23.955f);
  for (int s = 0; s < 2; s++) { var t = m.GetTriangles(s); int ruins = 0, n = 0;
    for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; var g = (a+b+c)/3; if (new Vector2(g.x - c0.x, g.z - c0.z).magnitude > 0.6f) continue; n++;
      var gn = Vector3.Cross(b - a, c - a); float area = gn.magnitude / 2; gn.Normalize(); var sn = nr[t[i]];
      bool ruim = Vector3.Dot(gn, sn) < 0.5f; if (ruim) ruins++;
      if (ruim || (s == 0 && g.y > 4.245f) || (s==1 && Mathf.Abs(gn.y) > 0.7f && gn.y < 0))
        sb.AppendLine($"  sub{s} tri g={g:F3} área={area*1e4:F1}cm² normal_geo={gn:F2} normal_guardada={sn:F2} {(ruim ? "INVERTIDO" : "")}"); }
    sb.AppendLine($"sub{s}: {n} triângulos perto do canto NO, {ruins} com winding contra a normal"); }
  return sb.ToString(); } }

var sb = new System.Text.StringBuilder();
foreach (var n in new[]{"obj2_85fddd","obj3_ce25f7","obj4_572480","obj17_a4736d","obj19_7e2b47"}) {
  var g = UnityEngine.GameObject.Find("ReeloCity/"+n); var mf = g.GetComponent<UnityEngine.MeshFilter>(); var r = g.GetComponent<UnityEngine.MeshRenderer>();
  var m = r.sharedMaterial; sb.Append(n + " shader=" + m.shader.name + " mat=" + m.name);
  var uv = mf.sharedMesh.uv; sb.Append(" uv="); foreach (var u in uv) sb.Append(u.ToString("F2"));
  sb.Append(" verts="); foreach (var v in mf.sharedMesh.vertices) sb.Append(g.transform.TransformPoint(v).ToString("F1"));
  foreach (var p in new[]{"_BaseMap","_MainTex","_Escala","_Scale","_Tiling","_Smoothness","_Glossiness"}) if (m.HasProperty(p)) sb.Append(" " + p + "=" + (p.Contains("Map")||p.Contains("Tex") ? m.GetTextureScale(p).ToString() : m.GetFloat(p).ToString()));
  sb.AppendLine();
}
return sb.ToString();

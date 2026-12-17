using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var s = new StringBuilder(); var raiz = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/Barbearia_Interior_T22");
  foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Object_3_Suave") && !m.name.Contains("_LOD")).Take(1)) {
    var me = mf.sharedMesh; var v = me.vertices; var t = me.triangles; var nn = me.normals; int up = 0, dn = 0, nup = 0, ndn = 0; var tr = mf.transform;
    for (int i = 0; i < t.Length; i += 3) { var a = tr.TransformPoint(v[t[i]]); var b = tr.TransformPoint(v[t[i+1]]); var c = tr.TransformPoint(v[t[i+2]]); var n = Vector3.Cross(b - a, c - a).normalized;
      if (Mathf.Abs(n.y) < 0.9f) continue; if ((a.y + b.y + c.y) / 3 > 0.06f) continue; if (n.y > 0) up++; else dn++;
      var vn = tr.TransformDirection(nn[t[i]]); if (vn.y > 0) nup++; else ndn++; }
    var r = mf.GetComponent<MeshRenderer>(); s.Append(mf.name + " base: faces p/ cima(enrolamento)=" + up + " p/ baixo=" + dn + " normal p/cima=" + nup + " p/baixo=" + ndn + " lossy=" + tr.lossyScale + " mats=" + string.Join(",", r.sharedMaterials.Select(m => m.name + ":" + m.shader.name + " cull=" + (m.HasProperty("_CullMode") ? m.GetFloat("_CullMode").ToString() : "?") + " q=" + m.renderQueue)) + "\n"); }
  foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m && (m.name.StartsWith("Simplygon") || !m.shader.isSupported || m.shader.name.Contains("Error"))) { s.Append(r.name + " " + m.name + " shader=" + m.shader.name + " sup=" + m.shader.isSupported + " kw=" + string.Join(",", m.shaderKeywords) + "\n"); }
  return s.ToString(); } }

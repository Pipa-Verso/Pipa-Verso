using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var m = vas.GetComponentInChildren<MeshFilter>().sharedMesh; var v = m.vertices; var n = m.normals; var t = m.triangles;
  int fora = 0, dentro = 0, nf = 0, nd = 0;
  for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; var cen = (a+b+c)/3f; if (cen.y < 0.3f || cen.y > 1.4f) continue;
    var radial = new Vector3(cen.x, 0, cen.z); var fn = Vector3.Cross(b - a, c - a); if (Vector3.Dot(fn, radial) > 0) fora++; else dentro++; }
  for (int i = 0; i < v.Length; i++) { if (v[i].y < 0.3f || v[i].y > 1.4f) continue; if (Vector3.Dot(n[i], new Vector3(v[i].x,0,v[i].z)) > 0) nf++; else nd++; }
  return $"faces (Cross(b-a,c-a)) para fora={fora} para dentro={dentro} | normais para fora={nf} dentro={nd}"; } }

using UnityEngine; using System.Linq; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var sb = new StringBuilder($"vas {vas.name} esc {vas.lossyScale} ");
  var pts = vas.GetComponentsInChildren<MeshFilter>().SelectMany(mf => mf.sharedMesh.vertices.Select(v => vas.InverseTransformPoint(mf.transform.TransformPoint(v)))).ToList();
  float y0 = pts.Min(p => p.y), y1 = pts.Max(p => p.y); sb.Append($"n={pts.Count} y {y0:F3}..{y1:F3} ");
  for (int k = 0; k < 20; k++) { float a = y0 + (y1 - y0) * k / 20f, b = y0 + (y1 - y0) * (k + 1) / 20f; var s = pts.Where(p => p.y >= a && p.y < b).ToList();
    if (s.Count == 0) { sb.Append($"[{k}:0] "); continue; }
    float cx = s.Average(p => p.x), cz = s.Average(p => p.z); sb.Append($"[{k}:{s.Count} c({cx:F3},{cz:F3}) r{s.Max(p => new Vector2(p.x - cx, p.z - cz).magnitude):F4} x{s.Min(p=>p.x):F3}..{s.Max(p=>p.x):F3}] "); }
  return sb.ToString(); } }

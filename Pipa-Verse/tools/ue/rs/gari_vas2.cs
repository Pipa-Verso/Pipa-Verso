using UnityEngine; using System.Linq; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var sb = new StringBuilder();
  foreach (var mf in vas.GetComponentsInChildren<MeshFilter>()) {
    sb.Append($"mf {mf.name} rotLocal {mf.transform.localRotation.eulerAngles} pos {mf.transform.localPosition} esc {mf.transform.localScale} | ");
    var vs = mf.sharedMesh.vertices; var grupos = vs.GroupBy(v => Mathf.Round(v.z * 100f) / 100f).OrderBy(k => k.Key);
    foreach (var gr in grupos) { var l = gr.ToList(); sb.Append($"z{gr.Key:F2}:{l.Count} c({l.Average(v=>v.x):F4},{l.Average(v=>v.y):F4}) r{l.Max(v => new Vector2(v.x - l.Average(w=>w.x), v.y - l.Average(w=>w.y)).magnitude):F4}; "); }
  }
  return sb.ToString(); } }

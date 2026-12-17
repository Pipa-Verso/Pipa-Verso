using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var mf = vas.GetComponentInChildren<MeshFilter>(); var m = mf.sharedMesh; var t = m.triangles;
  for (int i = 0; i < t.Length; i += 3) { var x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
  m.triangles = t; m.RecalculateBounds(); return "faces invertidas (teste no Play) " + t.Length / 3; } }

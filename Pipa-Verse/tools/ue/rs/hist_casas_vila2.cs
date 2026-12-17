using System.Linq; using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var b = GameObject.Find("ReeloCityBairros").transform; var s = "bairros: ";
  foreach (Transform c in b) if (c.name.ToLower().Contains("vila")) { s += c.name + "(" + c.childCount + ") "; }
  var vila = b.Find("Bairro_Vila"); s += " | filhos: " + string.Join(",", vila.Cast<Transform>().Select(c=>c.name+"("+c.childCount+")"));
  if (vila == null) return s + " | sem vila: " + string.Join(",", b.Cast<Transform>().Take(40).Select(c=>c.name));
  var sp = new Vector3(4f, 0f, 56.5f);
  var casas = vila.GetComponentsInChildren<Transform>(true).Where(t => t.parent != null && t.parent.parent == vila)
     .Select(t => { var r = t.GetComponentsInChildren<Renderer>(); if (r.Length == 0) return (t, new Bounds(), 9999f);
        var bb = r[0].bounds; foreach (var x in r) bb.Encapsulate(x.bounds); return (t, bb, Vector2.Distance(new Vector2(bb.center.x, bb.center.z), new Vector2(sp.x, sp.z))); })
     .Where(x => x.Item3 < 80f).OrderBy(x => x.Item3).Take(40);
  foreach (var (t, bb, d) in casas) s += $"\n{t.parent.name}/{t.name} c=({bb.center.x:F0},{bb.center.z:F0}) tam=({bb.size.x:F0}x{bb.size.y:F0}x{bb.size.z:F0}) d={d:F0}";
  return s.Replace("\"","'"); } }

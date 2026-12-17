using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var nomes = new[] { "PF_Shop_ReeloPipas", "PF_Shop_ReeloWear", "PF_Shop_BarbeariaDaQuebrada" }; var s = "";
  foreach (var n in nomes) { var g = GameObject.Find(n); if (g == null) { var all = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.name.StartsWith(n) && t.gameObject.scene.IsValid()).ToList(); s += $"{n}: {all.Count} achados {(all.Count>0?all[0].position.ToString():"")} | "; continue; }
    s += $"{n} {g.transform.position} fwd {g.transform.forward} | "; }
  return s; } }

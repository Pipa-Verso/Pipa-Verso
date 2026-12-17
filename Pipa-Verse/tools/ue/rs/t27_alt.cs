using UnityEngine; using System.Collections.Generic; using System.Linq;
public static class Script { public static string Run() {
  var hs = new List<(float hb, float hr, string n, Vector3 p)>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var n = t.name; if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
    if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
    Bounds b=default; bool tb=false; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if(!tb){b=r.bounds;tb=true;} else b.Encapsulate(r.bounds);} 
    var ps = new List<Vector3>(); foreach (Transform f in t) if (f.name=="LuzLED") ps.Add(f.position);
    if (ps.Count==0) { if (!tb||b.size.y<2.5f||b.size.y>16f) continue; ps.Add(new Vector3(b.center.x,b.max.y-0.35f,b.center.z)); }
    foreach (var p in ps) { float h=8f, m=float.MaxValue; foreach (var hit in Physics.RaycastAll(p+Vector3.down*0.3f, Vector3.down, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (hit.distance<m && !hit.collider.transform.IsChildOf(t)) { m=hit.distance; h=hit.distance+0.3f; }
      hs.Add((tb? p.y-b.min.y : -1, h, n + "/" + (t.parent? t.parent.name:""), p)); }
  }
  var s = "";
  var hb = hs.Select(x=>x.hb).OrderBy(x=>x).ToList(); s += "pela base: p5=" + hb[hb.Count/20] + " p50=" + hb[hb.Count/2] + " p95=" + hb[hb.Count*19/20] + " max=" + hb.Last() + "\n";
  foreach (var x in hs.Where(x => Mathf.Abs(x.hb - x.hr) > 1.5f).Take(25)) s += "  dif " + x.n + " base=" + x.hb.ToString("0.0") + " raio=" + x.hr.ToString("0.0") + " " + x.p + "\n";
  s += "n dif>1,5m=" + hs.Count(x => Mathf.Abs(x.hb - x.hr) > 1.5f) + " de " + hs.Count + "\n";
  foreach (var g in hs.Where(x=>x.hb<6).GroupBy(x=>x.n.Split('/')[1])) s += "  baixos(<6m) pai " + g.Key + ": " + g.Count() + "\n";
  return s;
}}

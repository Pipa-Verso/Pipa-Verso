using UnityEngine; using System.Collections.Generic;
public static class Script { public static string Run() {
  var led = new List<Vector3>(); var out_ = new List<Vector3>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var n = t.name; if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
    if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
    bool tem=false; foreach (Transform f in t) if (f.name=="LuzLED") { led.Add(f.position); tem=true; } if (tem) continue;
    Bounds b=default; bool tb=false; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if(!tb){b=r.bounds;tb=true;} else b.Encapsulate(r.bounds);} 
    if (!tb||b.size.y<2.5f||b.size.y>16f) continue; out_.Add(new Vector3(b.center.x,b.max.y-0.35f,b.center.z)); }
  int d3=0,d6=0,ll=0; foreach (var p in out_) { float m=1e9f; foreach (var q in led){var d=q-p; d.y=0; m=Mathf.Min(m,d.magnitude);} if(m<3.5f)d3++; if(m<6f)d6++; }
  foreach (var p in led) foreach (var q in led) if (p!=q && (p-q).sqrMagnitude<1.5f*1.5f) ll++;
  return "outros perto de LED <3,5m=" + d3 + " <6m=" + d6 + " de " + out_.Count + " ; pares LED<1,5m=" + ll/2;
}}

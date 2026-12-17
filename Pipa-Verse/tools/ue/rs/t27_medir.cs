using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script { public static string Run() {
  var led = new List<Transform>(); var outros = new List<Vector3>(); var nomesOutros = new Dictionary<string,int>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var n = t.name; if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
    if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;
    bool tem=false; foreach (Transform f in t) if (f.name == "LuzLED") { led.Add(f); tem=true; }
    if (tem) continue;
    Bounds b = default; bool tb=false; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if(!tb){b=r.bounds;tb=true;} else b.Encapsulate(r.bounds);} 
    if (!tb || b.size.y<2.5f || b.size.y>16f) continue;
    outros.Add(new Vector3(b.center.x,b.max.y-0.35f,b.center.z));
    var k = (t.parent? t.parent.name:"-"); nomesOutros[k] = nomesOutros.TryGetValue(k,out var c)? c+1:1;
  }
  string s = "LED=" + led.Count + " outros=" + outros.Count + "\n";
  foreach (var kv in nomesOutros.OrderByDescending(x=>x.Value).Take(10)) s += "  outros pai " + kv.Key + ": " + kv.Value + "\n";
  var todos = led.Select(x=>x.position).Concat(outros).ToList();
  var alt = new List<float>(); var viz = new List<float>();
  foreach (var p in todos) {
    if (Physics.Raycast(p + Vector3.down*0.5f, Vector3.down, out var h, 30f)) alt.Add(p.y - h.point.y);
    float m = 1e9f; foreach (var q in todos) { var d=(q-p); d.y=0; float dd=d.magnitude; if (dd>0.8f && dd<m) m=dd; } viz.Add(m);
  }
  alt.Sort(); viz.Sort();
  s += "altura lampada-chao mediana=" + alt[alt.Count/2] + " p10=" + alt[alt.Count/10] + " p90=" + alt[alt.Count*9/10] + " n=" + alt.Count + "\n";
  s += "distancia ao vizinho mediana=" + viz[viz.Count/2] + " p10=" + viz[viz.Count/10] + " p90=" + viz[viz.Count*9/10] + "\n";
  for (int i=0;i<led.Count;i+=150) s += "  led " + led[i].parent.name + " " + led[i].position + " rot=" + led[i].eulerAngles + "\n";
  for (int i=0;i<outros.Count;i+=40) s += "  outro " + outros[i] + "\n";
  // densidade: luzes num raio de 90 m em torno de pontos
  int max=0; foreach (var p in todos) { int c=0; foreach (var q in todos) if ((q-p).sqrMagnitude<90*90) c++; if(c>max) max=c; }
  s += "max lampadas num raio de 90 m=" + max + "\n";
  return s;
}}

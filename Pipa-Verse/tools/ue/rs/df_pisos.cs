using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  // lista materiais de malhas planas horizontais (pisos) com área total, perto do chão
  var area = new Dictionary<string,float>(); var ex = new Dictionary<string,string>();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var b = r.bounds; if (b.size.y > 0.6f) continue; float a = b.size.x * b.size.z; if (a < 20f) continue;
    foreach (var m in r.sharedMaterials) { if (!m) continue; var tex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : (m.mainTexture ? m.mainTexture.name : "-");
      var k = m.name + " | " + tex; area[k] = (area.TryGetValue(k, out var v) ? v : 0) + a; if (!ex.ContainsKey(k)) { var t = r.transform; var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } ex[k] = s + " @" + b.center.ToString("F0"); } }
  }
  return string.Join("\n", area.OrderByDescending(x => x.Value).Take(70).Select(x => ((int)x.Value) + " m2  " + x.Key + "   ex: " + ex[x.Key]));
}}

using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    var ms = r.sharedMaterials; if (!ms.Any(m => m && m.name.ToLower().Contains("escuro") && m.name.StartsWith("LN"))) continue;
    o.AppendLine(P(r.transform) + " @" + r.bounds.center.ToString("F1") + " size" + r.bounds.size.ToString("F1") + " mats=" + string.Join(",", ms.Select(m => m ? m.name : "null")));
  }
  foreach (var n in new[]{"LN_piso","LN_piso_escuro","Rua_Calcada_LajeNova","LN_degrau"}) {
    var g = AssetDatabase.FindAssets(n + " t:Material").Select(AssetDatabase.GUIDToAssetPath).Where(p => System.IO.Path.GetFileNameWithoutExtension(p) == n);
    foreach (var p in g) { var m = AssetDatabase.LoadAssetAtPath<Material>(p);
      o.AppendLine(p + " shader=" + m.shader.name + " cor=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "") + " tex=" + (m.GetTexture("_BaseMap") ? AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap")) : "-") + " scale=" + m.GetTextureScale("_BaseMap") + " nrm=" + (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") ? m.GetTexture("_BumpMap").name : "-")); }
  }
  // o que há em volta da praça (raio para baixo em grade)
  var cont = new Dictionary<string,int>();
  for (float x = -30; x <= 40; x += 2) for (float z = 250; z <= 320; z += 2) {
    if (Physics.Raycast(new Vector3(x, 40, z), Vector3.down, out var h, 60)) { var rr = h.collider.GetComponent<Renderer>(); var k = h.collider.name + "[" + (rr ? string.Join(",", rr.sharedMaterials.Where(m=>m).Select(m => m.name)) : "") + "]"; cont[k] = cont.TryGetValue(k, out var v) ? v + 1 : 1; } }
  o.AppendLine("CHÃO EM VOLTA:"); foreach (var kv in cont.OrderByDescending(x => x.Value).Take(25)) o.AppendLine(kv.Value + " " + kv.Key);
  return o.ToString();
}}

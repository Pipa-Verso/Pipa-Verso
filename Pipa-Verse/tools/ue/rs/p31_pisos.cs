using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10/2026: pisos planos grandes da cena com a luminância média da textura de cada material
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder(); var lum = new Dictionary<Material,float>();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  float L(Material m) { if (lum.TryGetValue(m, out var v)) return v; float r = -1;
    var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; var tx = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") as Texture2D : null;
    if (tx) { var rt = RenderTexture.GetTemporary(8, 8); Graphics.Blit(tx, rt); var a = RenderTexture.active; RenderTexture.active = rt; var t2 = new Texture2D(8, 8); t2.ReadPixels(new Rect(0,0,8,8),0,0); RenderTexture.active = a; RenderTexture.ReleaseTemporary(rt);
      var px = t2.GetPixels(); var mc = new Color(px.Average(p => p.r), px.Average(p => p.g), px.Average(p => p.b)); Object.DestroyImmediate(t2); c *= mc; }
    r = 0.2126f*c.r + 0.7152f*c.g + 0.0722f*c.b; lum[m] = r; return r; }
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var b = r.bounds; if (b.size.x * b.size.z < 60 || b.size.y > 3) continue;
    foreach (var m in r.sharedMaterials.Where(m => m)) { var l = L(m); if (l > 0.33f) continue;
      var tx = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-";
      o.AppendLine(l.ToString("F2") + " | " + P(r.transform) + " @" + b.center.ToString("F0") + " " + b.size.x.ToString("F0") + "x" + b.size.z.ToString("F0") + " | " + m.name + " tex=" + tx); }
  }
  return o.ToString();
}}

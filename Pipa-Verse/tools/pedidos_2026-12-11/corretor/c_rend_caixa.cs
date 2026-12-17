// ARG "x0;x1;z0;z1;ymax": renderers (ativos) cuja caixa cruza a área e começa abaixo de ymax
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { var a = "@ARG@".Split(';').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
  var b = new Bounds(); b.SetMinMax(new Vector3(a[0], -5, a[2]), new Vector3(a[1], a[4], a[3]));
  var l = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.bounds.Intersects(b) && r.bounds.min.y < a[4]);
  return string.Join(" | ", l.Select(r => { var t = r.transform; string p = t.name; var q = t.parent; for (int i = 0; i < 2 && q; i++) { p = q.name + "/" + p; q = q.parent; } return $"{p} {r.bounds.min:F1}-{r.bounds.max:F1}"; })); } }

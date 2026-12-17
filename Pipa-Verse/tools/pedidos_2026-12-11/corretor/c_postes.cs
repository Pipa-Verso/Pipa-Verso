// Pedido 11/12 item 7 (investigação): renderizadores altos e finos (altura > 1,8 m, planta < 0,9 m) na caixa ARG "x0,x1,z0,z1": caminho, posição, altura, material.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var ci = System.Globalization.CultureInfo.InvariantCulture; var a = "@ARG@".Split(',').Select(s => float.Parse(s, ci)).ToArray(); string r = ""; int n = 0;
  foreach (var mr in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = mr.bounds; if (b.center.x < a[0] || b.center.x > a[1] || b.center.z < a[2] || b.center.z > a[3]) continue;
    if (b.size.y < 1.8f || Mathf.Max(b.size.x, b.size.z) > 0.9f) continue; string cam = mr.name; var p = mr.transform.parent; int k = 0; while (p != null && k++ < 4) { cam = p.name + "/" + cam; p = p.parent; }
    r += $"{cam} ({b.center.x:F2};{b.center.z:F2}) y{b.min.y:F2}-{b.max.y:F2} mat {(mr.sharedMaterial ? mr.sharedMaterial.name : "?")} cena {mr.gameObject.scene.name}; "; if (++n > 60) break; }
  return n + ": " + r; } }

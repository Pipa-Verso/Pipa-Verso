// T11 SÓ LEITURA: o que o raio de cima acerta no centro de algumas casas (todas as superfícies)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var p in new[] { new Vector2(47.84f, 335.23f), new Vector2(1.71f, 328.98f), new Vector2(70.31f, 374.49f) }) {
    sb.Append($"({p.x},{p.y}): ");
    foreach (var h in Physics.RaycastAll(new Vector3(p.x, 60, p.y), Vector3.down, 120).OrderBy(h => h.distance)) sb.Append($"{h.collider.name}@{h.point.y:F2} ");
    var go = GameObject.Find("ReeloCityBairros/CasasNovas/LajeNova/CasaNova_LajeNova_0625_Vila_Casa1_c5");
    sb.Append(" | ");
  }
  var t = GameObject.Find("ReeloCityBairros/CasasNovas/LajeNova").transform.Cast<Transform>().First(x => x.name.Contains("0625"));
  foreach (var r in t.GetComponentsInChildren<Renderer>().Take(4)) sb.Append($"{r.name} b{r.bounds.min.y:F2}..{r.bounds.max.y:F2} lp{r.transform.localPosition} ");
  return sb.ToString(); } }

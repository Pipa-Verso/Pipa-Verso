// 18/10/2026: portas das casas da rua do jogador (fachadas em z ≈ 54,6), para escolher a casa da Dona Cida.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var s = new StringBuilder();
  var portas = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
    .Where(t => t.name.StartsWith("Casa_G") && t.name.Contains("_Porta") && t.GetComponent<Renderer>() != null)
    .Select(t => (t.name, b: t.GetComponent<Renderer>().bounds)).Where(p => p.b.center.z > 40f && p.b.center.z < 70f && p.b.center.x > -80f && p.b.center.x < 60f)
    .OrderBy(p => p.b.center.x);
  foreach (var p in portas) s.Append($"{p.name} ({p.b.center.x:F1},{p.b.min.y:F2},{p.b.center.z:F2}) larg {p.b.size.x:F1}/{p.b.size.z:F1}; ");
  return s.ToString(); } }

using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var cam = Camera.main.transform.position;
  var ps = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("PipaNpc") || t.name.StartsWith("Pipa_NPC") || t.name.Contains("PipaVoando")).ToArray();
  var d = ps.Select(t => Vector3.Distance(t.position, cam)).OrderBy(x => x).ToArray();
  var nomes = string.Join(",", ps.Take(3).Select(t => t.name));
  return "n=" + ps.Length + " nomes " + nomes + " dist " + string.Join(" ", d.Take(10).Select(x => x.ToString("0"))) + " alturas " + string.Join(" ", ps.OrderBy(t=>Vector3.Distance(t.position,cam)).Take(10).Select(t => t.position.y.ToString("0")));
} }

using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = j.transform.position;
  return string.Join("\n", Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && (r.bounds.center - p).magnitude < 3f)
    .Select(r => $"{r.name} root={r.transform.root.name} rootpos={r.transform.root.position} c={r.bounds.center} vis={r.isVisible}").Take(15)) + $"\njogador {p}"; } }

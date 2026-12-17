using System.Linq; using UnityEngine;
public static class Script { public static string Run() {
  var c = new Vector3(-45.8f, 0.16f, 56f);
  return string.Join(" | ", Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Select(a => a.transform.root).Distinct()
    .Where(t => (t.position - c).magnitude < 3f).Select(t => $"{t.name} {t.position:F1} a {(t.position - c).magnitude:F1} m")); } }

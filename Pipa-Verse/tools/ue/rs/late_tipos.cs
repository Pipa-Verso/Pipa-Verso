using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
  var g = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m && m.enabled && m.GetType().GetMethod("LateUpdate", f) != null).GroupBy(m => m.GetType().Name).OrderByDescending(x => x.Count());
  return string.Join(", ", g.Select(x => x.Key + "=" + x.Count()));
} }

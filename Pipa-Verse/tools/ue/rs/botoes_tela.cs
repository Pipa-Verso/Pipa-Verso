using UnityEngine; using UnityEngine.UI; using System.Linq;
public static class Script { public static string Run() {
  var bs = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.isActiveAndEnabled);
  return string.Join(" | ", bs.Select(b => b.name + ":" + string.Join("/", b.GetComponentsInChildren<Component>(true).Select(c => c.GetType().GetProperty("text")?.GetValue(c) as string).Where(s => !string.IsNullOrEmpty(s)))));
} }

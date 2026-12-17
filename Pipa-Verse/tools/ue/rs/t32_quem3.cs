using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  return string.Join(" | ", Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Select(c => $"{c.name} tag={c.tag} en={c.enabled} depth={c.depth} pos={c.transform.position:F1}")) + " | main=" + (Camera.main ? Camera.main.name : "-");
} }

// o12b: quais Canvas/câmeras estão ligados (só lê)
using UnityEngine;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.isRootCanvas && c.enabled && c.gameObject.activeInHierarchy) sb.Append($"canvas {c.name} ordem={c.sortingOrder} modo={c.renderMode}\n");
  foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) sb.Append($"cam {c.name} on={c.enabled} depth={c.depth} tex={(c.targetTexture!=null)}\n");
  foreach (var d in Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None)) if (d.enabled && d.gameObject.activeInHierarchy) sb.Append($"uidoc {d.name}\n");
  return sb.ToString(); } }

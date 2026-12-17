using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = string.Join(" | ", Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isActiveAndEnabled && c.isRootCanvas).Select(c => $"{c.name} ord={c.sortingOrder} filhos={string.Join(",", c.transform.Cast<Transform>().Where(t=>t.gameObject.activeSelf).Select(t=>t.name).Take(8))}"));
  return s + " | menuAberto=" + PipaVerse.Demo.TelaAbertura.MenuAberto; } }

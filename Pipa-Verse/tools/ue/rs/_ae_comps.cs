using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var s = "";
  foreach (var m in j.GetComponents<MonoBehaviour>()) { var p = m.GetType().GetProperty("Ativo"); if (p != null && p.PropertyType == typeof(bool) && (bool)p.GetValue(m)) s += m.GetType().Name + " ativo; "; }
  return s + " CorpoAtivo? " + j.GetComponent<PipaVerse.GTA4.CorpoAtivo>()?.ToString();
} }

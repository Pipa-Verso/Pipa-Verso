using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { var tc = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetType().Name == "TelaCarregando");
  if (tc == null) return "sem tela"; var sb = new System.Text.StringBuilder(); foreach (var f in tc.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)) { var v = f.GetValue(tc); if (v is float || v is bool || v is int || v is string) sb.Append($"{f.Name}={v} "); }
  return sb + $" | prontos Genies {PipaVerse.Avatares.NpcsGenies.Prontos}/{PipaVerse.Avatares.NpcsGenies.Total}"; } }

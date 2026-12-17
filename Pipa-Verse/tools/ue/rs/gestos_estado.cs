using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var g = Object.FindObjectsByType<PipaVerse.GestosNpc>(FindObjectsSortMode.None);
  var cont = g.GroupBy(x => x.Atual.ToString()).Select(k => k.Key + " " + k.Count());
  int antigosVisiveis = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).SelectMany(m => m.props).Count(p => p != null && p.naMao && (p.prop == "celular" || p.prop == "lata") && p.pivot != null && p.pivot.gameObject.activeInHierarchy);
  return $"GestosNpc {g.Length}: " + string.Join(", ", cont) + $" | objetos antigos visíveis: {antigosVisiveis}"; } }

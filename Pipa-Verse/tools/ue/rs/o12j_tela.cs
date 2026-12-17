// o12j: só lê — telas/canvas ativos por cima do jogo
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isActiveAndEnabled && c.isRootCanvas)) s += $"{c.name}(ordem {c.sortingOrder}, {c.renderMode}) ";
  var t = typeof(PipaVerse.Demo.TelaAbertura); var atual = t.GetField("atual", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null) as Component;
  s += " | TelaAbertura.atual=" + (atual ? atual.name + " ativo=" + atual.gameObject.activeInHierarchy : "null");
  foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (mb.GetType().Name.Contains("Abertura") || mb.GetType().Name.Contains("Menu")) s += $" | {mb.GetType().Name} em {mb.name} ativo={mb.isActiveAndEnabled}";
  return s; } }

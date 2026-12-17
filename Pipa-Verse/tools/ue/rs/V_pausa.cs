// agente V (05/11/2026): abre a pausa como o Esc (tela=Pausa, timeScale 0, menu de pausa) e lista os botões visíveis
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>();
  if (j == null || m == null) return "sem jogo/menu";
  typeof(PipaVerse.Jogo).GetField("tela", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(j, PipaVerse.TelaDemo.Pausa);
  Time.timeScale = 0f; m.Mostrar(true, true);
  var sb = new System.Text.StringBuilder("pausa: ");
  foreach (var b in m.GetComponentsInChildren<UnityEngine.UI.Button>(false)) if (b.transform.parent.name == "papel" && b.transform.parent.parent.name == "cartao" && b.transform.parent.parent.parent.name == "menu") sb.Append(b.name + "='" + b.GetComponentInChildren<UnityEngine.UI.Text>().text + "' y=" + ((RectTransform)b.transform).anchoredPosition.y + "; ");
  return sb.ToString();
} }

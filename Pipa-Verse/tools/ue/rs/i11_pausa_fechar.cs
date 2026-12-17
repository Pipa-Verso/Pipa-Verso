// item 11 (29/10): abre a pausa como o Esc (tela=Pausa, timeScale 0, menu de pausa) e as Configurações (fechar = config|pausa|fechar)
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>();
  if (j == null || m == null) return "sem jogo/menu";
  var ft = typeof(PipaVerse.Jogo).GetField("tela", BindingFlags.Instance | BindingFlags.NonPublic);
  if ("fechar" == "fechar") { m.Mostrar(false); ft.SetValue(j, PipaVerse.TelaDemo.Jogo); Time.timeScale = 1f; return "fechou"; }
  ft.SetValue(j, PipaVerse.TelaDemo.Pausa); Time.timeScale = 0f; m.Mostrar(true, true);
  if ("fechar" == "config") typeof(PipaVerse.Demo.MenuInicial).GetMethod("AbrirConfig", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(m, new object[] { true });
  return "pausa fechar";
} }

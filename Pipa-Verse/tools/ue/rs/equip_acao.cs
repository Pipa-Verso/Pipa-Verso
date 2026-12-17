// 16/10/2026: aperta o botão @ARG@ (1 = principal, 2 = segundo) e devolve a mensagem
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var inv = Object.FindFirstObjectByType<PipaVerse.Demo.Inventario>(); var T = typeof(PipaVerse.Demo.Inventario); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  T.GetMethod("@ARG@" == "2" ? "Acao2" : "Acao", F).Invoke(inv, null);
  return ((UnityEngine.UI.Text)T.GetField("mensagem", F).GetValue(inv)).text; } }

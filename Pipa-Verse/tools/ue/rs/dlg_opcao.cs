// 16/10/2026: escolhe a opção @ARG@ (1 ou 2) da pergunta do Dialogo
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var d = (PipaVerse.Demo.Dialogo)typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(j);
  if (!d.Perguntando) return "sem pergunta";
  var m = typeof(PipaVerse.Demo.Dialogo).GetMethod("Escolher", F) ?? typeof(PipaVerse.Demo.Dialogo).GetMethod("Responder", F);
  if (m != null) { m.Invoke(d, new object[] { int.Parse("@ARG@") }); return "escolheu (metodo) @ARG@"; }
  var a = (System.Action)typeof(PipaVerse.Demo.Dialogo).GetField("@ARG@" == "1" ? "aoOpcao1" : "aoOpcao2", F).GetValue(d);
  typeof(PipaVerse.Demo.Dialogo).GetField("perguntando", F).SetValue(d, false); a?.Invoke(); return "escolheu (acao) @ARG@"; } }

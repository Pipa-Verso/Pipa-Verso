// 29/10 T05/T06/T12: o save de teste está no Prólogo (jogo novo) — SÓ NA MEMÓRIA (SemGravar ligado) marca Prólogo e intro feitos, para o Continuar ir ao mundo livre
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;   // igual ao continuar_sem_gravar.cs
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var e = typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
  e.GetType().GetField("introConcluida", F).SetValue(e, true);
  var c = e.GetType().GetField("campanha", F).GetValue(e); c.GetType().GetField("prologoConcluido", F).SetValue(c, true);
  var l = (System.Collections.Generic.List<string>)c.GetType().GetField("capitulosConcluidos", F).GetValue(c); if (!l.Contains("cap01")) l.Add("cap01");
  return "estado na memória: prólogo/intro/cap01 feitos (nada gravado)"; } }

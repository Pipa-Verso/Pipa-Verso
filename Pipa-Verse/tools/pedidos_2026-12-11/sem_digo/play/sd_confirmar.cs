// 11/12/2026 teste (sem gravar): confirma a criação (Genies) com o avatar atual
using UnityEngine; using System.Reflection; using PipaVerse; using PipaVerse.Demo;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; EstadoDemo.SemGravar = true;
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var av = typeof(Jogo).GetField("avatarJogador", F)?.GetValue(j); string def = av?.GetType().GetMethod("Definicao")?.Invoke(av, null) as string;
  var m = typeof(Jogo).GetMethod("ConfirmarCriacaoGenies", F);
  if (m != null) m.Invoke(j, new object[] { "Teste", def ?? "" }); else typeof(Jogo).GetMethod("ConfirmarCriacao", F).Invoke(j, new object[] { 0, "Teste" });
  return "confirmado (" + (m != null ? "Genies" : "simples") + ")"; } }

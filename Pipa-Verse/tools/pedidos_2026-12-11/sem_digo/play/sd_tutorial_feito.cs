// 11/12/2026 teste (sem gravar): marca o tutorial como feito na memória para ver o relô do Digo no mapa
using UnityEngine; using System.Reflection; using PipaVerse; using PipaVerse.Demo;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; EstadoDemo.SemGravar = true;
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var e = (EstadoDemo)typeof(Jogo).GetField("estado", F).GetValue(j); PipaVerse.Historia.RodaVila.ConcluirTutorial(e.rodaVila); e.introConcluida = true;
  var fd = typeof(Jogo).GetField("falarDigoTutorial", F).GetValue(j) as Interativo; if (fd != null) Object.Destroy(fd.gameObject);
  return "tutorial feito (memória)"; } }

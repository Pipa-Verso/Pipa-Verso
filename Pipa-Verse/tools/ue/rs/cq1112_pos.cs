using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var cam = Camera.main; return $"jog={jog.Posicao:F1} cam={cam.transform.position:F1} fwd={cam.transform.forward:F2} t={Time.time:F0}"; } }

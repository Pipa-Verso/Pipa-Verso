using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { var T = typeof(PipaVerse.Jogo); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var c = ((PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j)).campanha;
  return $"missao={c.missao}/{c.passo} inicio={c.inicioMissao:F2} spawn={T.GetField("spawn", F)?.GetValue(j)}"; } }

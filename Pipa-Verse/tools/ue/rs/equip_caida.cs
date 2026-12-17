using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var T = typeof(PipaVerse.Jogo); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var pipa = (PipaVerse.Pipa)T.GetField("pipa", F).GetValue(j);
  return $"state={pipa.state} desde={T.GetField("pipaCaidaDesde", F).GetValue(j)} t={Time.time} tela={T.GetField("tela", F).GetValue(j)}"; } }

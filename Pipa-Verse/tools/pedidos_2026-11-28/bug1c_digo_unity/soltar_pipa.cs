// BUG1C (b): o que o F faz (Jogo.cs:775-777) sem a checagem de equipamento (o save do Eduardo não tem pipa equipada): solta a pipa
using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { var T = typeof(PipaVerse.Jogo); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var pipa = T.GetField("pipa", F).GetValue(j); var eq = PipaVerse.Demo.Equip.PodeEmpinar(((PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j)).equip, out var motivo);
  pipa.GetType().GetMethod("Lancar").Invoke(pipa, new object[] { jog.PosicaoMao() }); T.GetField("empinando", F).SetValue(j, true);
  return $"PodeEmpinar={eq} ({motivo}) -> Lancar; estado pipa={pipa.GetType().GetField("state").GetValue(pipa)}"; } }

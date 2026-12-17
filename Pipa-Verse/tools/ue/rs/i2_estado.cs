using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!j) return "sem jogo";
  var F = BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
  var aj = j.GetType().GetField("avatarJogador",F)?.GetValue(j);
  var tela = j.GetType().GetField("tela",F)?.GetValue(j);
  return $"tela={tela} aj={(aj!=null)} pronto={(aj!=null? aj.GetType().GetProperty("Pronto").GetValue(aj):null)} log={System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/ue/i2_log.txt")}"; } }

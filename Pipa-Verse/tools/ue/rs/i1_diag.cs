using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var aj = j.GetType().GetField("avatarJogador", F)?.GetValue(j);
  var pronto = aj != null ? aj.GetType().GetProperty("Pronto")?.GetValue(aj) : null;
  return $"tela {j.GetType().GetField("tela", F)?.GetValue(j)} | aj {(aj!=null)} pronto {pronto} | menu {PipaVerse.Demo.TelaAbertura.MenuAberto} | t {Time.timeSinceLevelLoad:F0}"; } }

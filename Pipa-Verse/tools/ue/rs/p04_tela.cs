using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var g = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  var f = g.GetType().GetField("tela", B); var pan = Object.FindFirstObjectByType<PipaVerse.Panorama>();
  return $"tela={(f != null ? f.GetValue(g) : "?")} panorama={(pan != null ? pan.isActiveAndEnabled.ToString() : "nenhum")}"; } }

using System.Linq; using UnityEngine;
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var i = Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None).Where(x => x.name.Contains(ARG)).FirstOrDefault();
  if (i == null) return "nenhum interativo " + ARG; i.aoInteragir?.Invoke(); return "acionado " + i.name; } }

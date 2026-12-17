using System.Linq; using UnityEngine;
// aciona o interativo do prólogo cujo nome contém ARG (ou o primeiro), levando o jogador até perto dele
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var i = Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None).Where(x => x.name.Contains("prologo") && (ARG == "" || x.name.Contains(ARG))).FirstOrDefault();
  if (i == null) return "nenhum interativo " + ARG;
  i.aoInteragir?.Invoke(); return "acionado " + i.name + " (" + i.rotulo + ")"; } }

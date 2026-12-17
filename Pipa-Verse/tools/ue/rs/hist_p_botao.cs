using System.Reflection; using UnityEngine;
// aperta o botão do menu como o jogador: "principal" (Começar jogo / Continuar explorando) ou "segundo" (Começar de novo)
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); if (m == null) return "sem menu";
  foreach (var b in m.GetComponentsInChildren<UnityEngine.UI.Button>(true)) { }
  var raiz = GameObject.Find(ARG == "segundo" ? "segundo" : "principal");
  if (raiz == null) return "botão não achado";
  raiz.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); return "clicou " + ARG; } }

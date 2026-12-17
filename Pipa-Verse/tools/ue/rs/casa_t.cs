// 16/10/2026: teste da casa — @ARG@ = entrar | quarto | garagem | bau | sair | onde
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var T = typeof(PipaVerse.Jogo); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  string a = "@ARG@";
  if (a == "entrar") T.GetMethod("EntrarInterior", F).Invoke(j, new object[] { "casa" });
  else if (a == "sair") T.GetMethod("SairInterior", F).Invoke(j, null);
  else if (a != "onde") {
    var nome = a == "quarto" ? "casa_porta_garagem" : a == "garagem" ? "casa_porta_quarto" : a == "porta" ? "casa_entrar" : a == "portao" ? "casa_portao" : a == "sairbike" ? "casa_sair_bike" : "casa_bau";
    var it = GameObject.Find("interativo_" + nome); if (it == null) return "sem " + nome;
    var c = it.GetComponent<PipaVerse.Demo.Interativo>(); var acao = typeof(PipaVerse.Demo.Interativo).GetField("aoInteragir");
    if (acao == null) { var fs = ""; foreach (var f in typeof(PipaVerse.Demo.Interativo).GetFields(F)) fs += f.Name + ","; return "campos: " + fs; }
    ((System.Action)acao.GetValue(c))();
  }
  return $"{a}: jogador {jog.transform.position} interior={T.GetField("interiorAtual", F).GetValue(j)}"; } }

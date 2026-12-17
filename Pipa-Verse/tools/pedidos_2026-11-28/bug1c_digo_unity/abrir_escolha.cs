// BUG1C (2º): abre o MESMO painel de 3 escolhas do Reencontro (EscolhaUI no Jogo, Configurar(hud.canvas, entrada) + Perguntar), só para a prova
// da trava (o Reencontro é na cidade, que não cabe na memória). A resposta escolhida fica em BUG1C_escolha (log do editor).
using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo"; var T = typeof(PipaVerse.Jogo);
  var dlg = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", F).GetValue(j); if (dlg.Ativo) dlg.Cancelar();
  var esc = j.GetComponent<PipaVerse.Historia.EscolhaUI>(); if (esc == null) { esc = j.gameObject.AddComponent<PipaVerse.Historia.EscolhaUI>(); var hud = T.GetField("hud", F).GetValue(j); esc.Configurar((Canvas)hud.GetType().GetField("canvas", F).GetValue(hud), (PipaVerse.Entrada)T.GetField("entrada", F).GetValue(j)); }
  esc.Perguntar("", "Você reconhece o Digo na hora.", new[] { "O Digo é firmeza, claro que conheço", "Disfarçar a emoção", "Provocar: \"Demorou, hein?\"" }, k => Debug.Log("BUG1C_escolha " + k));
  return "painel aberto escolha=" + PipaVerse.Historia.EscolhaUI.AlgumaAtiva; } }

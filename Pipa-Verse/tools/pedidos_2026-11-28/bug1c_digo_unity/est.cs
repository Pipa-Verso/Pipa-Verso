// BUG1C (2º): estado do caminho real (cena, tela, emPrologo, PipaLiberada, fala, escolha aberta, jogador)
using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play"; var cn = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "cena=" + cn + " sem Jogo"; var T = typeof(PipaVerse.Jogo);
  var dlg = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", F).GetValue(j); var txt = (string)typeof(PipaVerse.Demo.Dialogo).GetField("textoCompleto", F)?.GetValue(dlg) ?? "";
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j); var c = ((PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j)).campanha;
  return $"cena={cn} jogoCena={j.gameObject.scene.name} tela={T.GetField("tela", F).GetValue(j)} emPrologo={T.GetField("emPrologo", F).GetValue(j)} pipaLib={T.GetMethod("PipaLiberada", F).Invoke(j, null)} prologoConcluido={c.prologoConcluido} dlg={dlg.Ativo} txt='{(txt.Length > 50 ? txt.Substring(0, 50) : txt)}' escolha={PipaVerse.Historia.EscolhaUI.AlgumaAtiva} pos={jog.Posicao:F2} transicao={T.GetField("emTransicao", F)?.GetValue(j)}"; } }

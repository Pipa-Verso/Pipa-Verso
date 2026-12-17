// BUG1C: começa a 1.3 "Tu esqueceu mesmo?" (digo_perto -> fala -> escolha de 3) com a pipa liberada, só na memória (SemGravar)
using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
 public static string Run() { PipaVerse.Demo.EstadoDemo.SemGravar = true; var T = typeof(PipaVerse.Jogo); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j); var c = est.campanha;
  c.prologoConcluido = true; c.tutorialBasico = true; est.introConcluida = true; c.capitulo = "cap01"; c.missao = "1.3"; c.passo = 0; c.missoesConcluidas.Clear(); c.missoesConcluidas.Add("1.1"); c.missoesConcluidas.Add("1.2");
  T.GetField("emPrologo", F).SetValue(j, false); PipaVerse.Historia.MotorHistoria.EmCena = false;
  foreach (var e in Object.FindObjectsByType<PipaVerse.Historia.EscolhaUI>(FindObjectsSortMode.None)) e.Cancelar();
  var h = (PipaVerse.Historia.MotorHistoria)T.GetField("historia", F).GetValue(j); var tg = typeof(PipaVerse.Historia.MotorHistoria);
  var fg = tg.GetField("geracao", F); fg.SetValue(h, (int)fg.GetValue(h) + 1); tg.GetField("passoAtivo", F)?.SetValue(h, null);
  ((PipaVerse.Demo.Dialogo)T.GetField("dialogo", F).GetValue(j)).Cancelar();
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j); var d = ((PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j)).digo;
  var longe = jog.Posicao + jog.transform.right * 10f; if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(UnityEngine.AI.NavMesh.SamplePosition(longe, out var hh, 6f, -1) ? hh.position : longe);
  h.CarregarCapitulos(); h.Continuar(); return $"1.3: jogador {jog.Posicao:F2} Digo {d.transform.position:F2} missao={c.missao}/{c.passo}"; } }

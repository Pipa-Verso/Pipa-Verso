// BUG1C: recomeça a 1.1 do passo 0 onde o jogador está (só na memória), Digo longe (> 5 m) para o digo_perto pô-lo perto como na missão
using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { PipaVerse.Demo.EstadoDemo.SemGravar = true; var T = typeof(PipaVerse.Jogo); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var c = ((PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j)).campanha; c.capitulo = "cap01"; c.missao = "1.1"; c.passo = 0; c.missoesConcluidas.Clear();
  var h = (PipaVerse.Historia.MotorHistoria)T.GetField("historia", F).GetValue(j); var tg = typeof(PipaVerse.Historia.MotorHistoria);
  var fg = tg.GetField("geracao", F); fg.SetValue(h, (int)fg.GetValue(h) + 1); tg.GetField("passoAtivo", F)?.SetValue(h, null);
  ((PipaVerse.Demo.Dialogo)T.GetField("dialogo", F).GetValue(j)).Cancelar();
  T.GetField("seguirDigoGeracao", F).SetValue(j, (int)T.GetField("seguirDigoGeracao", F).GetValue(j) + 1);
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j); var mis = (PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j); var d = mis.digo;
  var longe = jog.Posicao + new Vector3(0, 0, -12f); if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(UnityEngine.AI.NavMesh.SamplePosition(longe, out var hh, 6f, -1) ? hh.position : longe); d.Parar();
  h.Continuar(); return $"1.1 do passo 0; jogador {jog.Posicao:F2} yaw={jog.facing:F2} Digo {d.transform.position:F2}"; } }

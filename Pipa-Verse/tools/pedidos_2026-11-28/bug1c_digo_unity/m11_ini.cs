// BUG1C: põe a campanha no começo da 1.1 "Cola aí" (só na memória: SemGravar) e o jogador no marcador calcada_digo; começa a missão
// como o marcador faz (MotorHistoria.Continuar). A 1.2 que estava rodando fica invalidada (geracao++).
using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play"; PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var T = typeof(PipaVerse.Jogo); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j); var c = est.campanha;
  c.capitulo = "cap01"; c.missao = "1.1"; c.passo = 0; c.missoesConcluidas.Clear();
  var h = (PipaVerse.Historia.MotorHistoria)T.GetField("historia", F).GetValue(j);
  var tg = typeof(PipaVerse.Historia.MotorHistoria); var fg = tg.GetField("geracao", F); fg.SetValue(h, (int)fg.GetValue(h) + 1); tg.GetField("passoAtivo", F)?.SetValue(h, null);
  var dlg = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", F).GetValue(j); dlg.Cancelar();
  var cao = GameObject.Find("Cachorro_Mandado"); if (cao != null) Object.Destroy(cao);
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var P = T.GetMethod("PontoHistoria", F); var p = (Vector3?)P.Invoke(j, new object[] { new Newtonsoft.Json.Linq.JValue("calcada_digo") });
  jog.Teleportar(p.Value); 
  return "jogador em " + p.Value.ToString("F2") + " missão " + c.missao; } }

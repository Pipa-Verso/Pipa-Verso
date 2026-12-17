// 16/10/2026: começa o Capítulo 1 para as fotos (Prólogo dado como feito, jogador e Digo na calçada)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j);
  est.campanha.prologoConcluido = true; est.campanha.missao = ""; est.campanha.passo = 0; est.campanha.missoesConcluidas.Clear(); est.campanha.capitulosConcluidos.Clear();
  if (string.IsNullOrEmpty(est.nome)) { est.nome = "Eduardo"; est.apelido = "Edu"; }
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var P = T.GetMethod("PontoHistoria", F); var c = (Vector3?)P.Invoke(j, new object[] { new Newtonsoft.Json.Linq.JValue("calcada") });
  jog.Teleportar(c.Value); jog.Virar(PipaVerse.Tri.YawDe(Vector3.right));
  var h = (PipaVerse.Historia.MotorHistoria)T.GetField("historia", F).GetValue(j);
  h.CarregarCapitulos(); h.Continuar();
  return "cap1 começou: " + est.campanha.missao; } }

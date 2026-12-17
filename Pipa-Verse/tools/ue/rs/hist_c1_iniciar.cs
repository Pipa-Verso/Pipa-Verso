using System.Reflection; using UnityEngine;
// teste: marca o Prólogo como feito, tira a demo do caminho, põe o jogador na porta de casa e começa o Capítulo 1
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var e = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
  e.campanha.prologoConcluido = true; e.campanha.missao = ""; e.campanha.missoesConcluidas.Clear(); e.campanha.capitulosConcluidos.Clear(); e.Salvar();
  typeof(PipaVerse.Jogo).GetMethod("EntrarNoJogo", F).Invoke(j, null);
  var menu = (Component)typeof(PipaVerse.Jogo).GetField("menu", F).GetValue(j); menu.SendMessage("Mostrar", false, SendMessageOptions.DontRequireReceiver);
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  jog.Teleportar(new Vector3(-11.9f, 0.16f, 57.6f));
  var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j); m.SairDoConvite();
  var h = (PipaVerse.Historia.MotorHistoria)typeof(PipaVerse.Jogo).GetField("historia", F).GetValue(j); h.Continuar();
  return "capítulo 1 iniciado"; } }

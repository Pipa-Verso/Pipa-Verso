using System.Linq; using System.Reflection; using UnityEngine;
// teste: começa o Capítulo 1 a partir da missão seguinte às listadas em ARG (ex.: "1.1"), com o jogador em x;y;z do 2º campo
public static class Script { const string ARG = "1.1,1.2,1.3|770;0.3;96.5"; public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var tc = typeof(PipaVerse.Jogo).GetField("telaCarregando", F).GetValue(j); tc.GetType().GetMethod("Concluir").Invoke(tc, new object[] { null });
  var menu = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); var mt = typeof(PipaVerse.Demo.MenuInicial).GetMethods().First(x => x.Name == "Mostrar");
  mt.Invoke(menu, mt.GetParameters().Select((p, i) => i == 0 ? (object)false : (p.HasDefaultValue ? p.DefaultValue : (p.ParameterType.IsValueType ? System.Activator.CreateInstance(p.ParameterType) : null))).ToArray());
  var e = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
  var a = ARG.Split('|');
  e.campanha.prologoConcluido = true; e.campanha.missao = ""; e.campanha.missoesConcluidas.Clear(); e.campanha.capitulosConcluidos.Clear();
  foreach (var m in a[0].Split(',')) if (m.Length > 0) e.campanha.missoesConcluidas.Add(m);
  e.Salvar();
  typeof(PipaVerse.Jogo).GetMethod("EntrarNoJogo", F).Invoke(j, null);
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var c = a[1].Split(';').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); jog.Teleportar(new Vector3(c[0], c[1], c[2]));
  var ms = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j); ms.SairDoConvite();
  var h = (PipaVerse.Historia.MotorHistoria)typeof(PipaVerse.Jogo).GetField("historia", F).GetValue(j); h.Continuar();
  return "capítulo 1 desde depois de [" + a[0] + "]"; } }

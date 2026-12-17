using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { var T = typeof(PipaVerse.Jogo); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var all = Object.FindObjectsByType<PipaVerse.Jogador>(FindObjectsSortMode.None); string s = "";
  foreach (var x in all) s += $" [{x.name} {x.transform.position:F2} ativo={x.isActiveAndEnabled}]";
  var cc = jog.GetComponent<CharacterController>();
  return $"tela={T.GetField("tela", F)?.GetValue(j)} emPrologo={T.GetField("emPrologo", F)?.GetValue(j)} jog={jog.name} pos={jog.transform.position:F2} Posicao={jog.Posicao:F2} ccCentro={cc.bounds.center:F2} cam={Camera.main?.transform.position:F2} jogadores:{s} EmCena={PipaVerse.Historia.MotorHistoria.EmCena} cenaLoja={T.GetField("cenaLoja", F)?.GetValue(j)}"; } }

// 11/11/2026 item 14: leva o jogador para dentro da Barbearia (loja de porta aberta, item 12) e chama EntrarLojaAndando
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var T = typeof(PipaVerse.Jogo);
  if (!(bool)T.GetField("interioresProntos", bf).GetValue(j)) T.GetMethod("PrepararInteriores", bf).Invoke(j, null);
  var lista = (IList)T.GetField("lojasAndando", bf).GetValue(j); object l = null;
  foreach (var x in lista) if ((string)x.GetType().GetField("id").GetValue(x) == "barbearia") l = x;
  if (l == null) return "sem loja barbearia (" + lista.Count + ")";
  var sala = (Transform)l.GetType().GetField("sala").GetValue(l);
  if (!(bool)l.GetType().GetField("ligada").GetValue(l)) T.GetMethod("LigarLojaAndando", bf).Invoke(j, new object[] { l, true });
  var cena = sala.Find("cena"); var f = cena.forward; f.y = 0; f.Normalize();
  var jog = PipaVerse.Jogador.Atual; jog.Teleportar(cena.position + f * 1.2f + Vector3.up * 0.05f);
  var interior = T.GetField("interiorAtual", bf).GetValue(j);
  if (interior == null) T.GetMethod("EntrarLojaAndando", bf).Invoke(j, new object[] { l });
  return $"t={Time.time:F1} sala={sala.name} cena={cena.position} jog={jog.Posicao} interior={T.GetField("interiorAtual", bf).GetValue(j)} bag={(T.GetField("bagObj", bf).GetValue(j) as GameObject)?.activeSelf}";
} }

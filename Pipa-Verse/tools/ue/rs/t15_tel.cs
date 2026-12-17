// t15: põe o jogador em (x;z) no chão e vira a câmera para (ax;az) por 6 s. ARG "x;z;ax;az"
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float F(int i) => float.Parse(a[i], ci);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual;
  var p = new Vector3(F(0), 200f, F(1));
  if (Physics.Raycast(p, Vector3.down, out var h, 400f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y + 0.05f; else return "sem chão";
  jog.Teleportar(p);
  var alvo = new Vector3(F(2), p.y + 1.2f, F(3));
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  IEnumerator R() { for (float t = 0; t < 6f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, 0f }); yield return null; } }
  if (mi != null) j.StartCoroutine(R());
  return "jogador em " + p + (mi == null ? " (sem ConferirOlhar)" : " olhando " + alvo); } }

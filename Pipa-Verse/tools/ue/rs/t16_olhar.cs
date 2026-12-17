// t16: ARG "x;y;z;dx;dz;dist" — jogador em (x+dx, z+dz), câmera olhando para (x,y,z) a dist m por 30 s (ConferirOlhar)
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float P(int i) => float.Parse(a[i], ci);
  var alvo = new Vector3(P(0), P(1), P(2)); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var pe = new Vector3(alvo.x + P(3), alvo.y + 3f, alvo.z + P(4)); if (Physics.Raycast(pe, Vector3.down, out var h, 10f, PipaVerse.Tri.MascaraCenario)) pe.y = h.point.y + 0.05f; else pe.y = alvo.y;
  jog.Teleportar(pe);
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", F); float dist = P(5);
  IEnumerator R() { for (float t = 0; t < 30f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, dist }); yield return null; } typeof(PipaVerse.Jogo).GetMethod("ConferirFim", F).Invoke(j, null); }
  j.StartCoroutine(R()); return "olhando " + alvo + " de " + pe; } }

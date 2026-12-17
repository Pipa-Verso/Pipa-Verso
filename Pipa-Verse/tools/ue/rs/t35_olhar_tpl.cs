// t35: câmera do jogo olha para o ponto ARG "x;y;z;dist" por 25 s (Jogo.ConferirOlhar, sem câmera temporária)
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var a = ARG.Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
  var alvo = new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci)); float d = float.Parse(a[3], ci);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  IEnumerator R() { for (float t = 0; t < 25f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, d }); yield return null; } }
  j.StartCoroutine(R()); return "olhando " + alvo; } }

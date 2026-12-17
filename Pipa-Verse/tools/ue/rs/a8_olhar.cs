using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  IEnumerator R() { for (float t = 0; t < 20f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { new Vector3(755f, 1.5f, 40f), false, 0f }); yield return null; } }
  j.StartCoroutine(R()); return "olhando 20 s"; } }

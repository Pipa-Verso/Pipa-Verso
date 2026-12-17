// t09: em Play, ARG "nome;dist": jogador a dist m do cão da vitrine (T09_Vitrine/nome), câmera 1ª pessoa nele por 20 s
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    var a = "chihuahua;1.6".Split(';'); var g = GameObject.Find("T09_Vitrine/" + a[0]); if (g == null) return "sem " + a[0];
    float d = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    var lado = -g.transform.forward; // a vitrine olha para -dir; o jogador fica do lado do flanco
    var p = g.transform.position + Quaternion.Euler(0, 90, 0) * g.transform.forward * d; jog.Teleportar(p + Vector3.up * 0.05f);
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", F); var alvo = g.transform.position + Vector3.up * 0.3f;
    IEnumerator R() { for (float t = 0; t < 20f && g != null; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, 0f }); yield return null; } }
    j.StartCoroutine(R()); return "perto de " + a[0] + " em " + p; } }

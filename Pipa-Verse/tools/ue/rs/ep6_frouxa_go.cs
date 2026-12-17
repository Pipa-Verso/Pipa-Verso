// 04/12/2026 (ep. 6, linha frouxa na tomada): SÓ NO PLAY. ARG "ESPERA;METROS;SEGUNDOS": depois de ESPERA s, dá METROS de linha
// em SEGUNDOS (como o jogador soltando), para a linha ficar frouxa de verdade durante a gravação. Não grava nada em Assets.
using System.Collections; using UnityEngine;
public static class Script { const string ARG = "6;14;2.5";
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; var a = ARG.Split(';');
    float e = float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture), m = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), s = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Dar(e, m, s)); return $"vai dar {m} m em {s} s daqui a {e} s"; }
  static IEnumerator Dar(float e, float m, float s) { yield return new WaitForSeconds(e); var pj = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador;
    float t = 0; while (t < s) { float dt = Time.deltaTime; t += dt; pj.lineLength += m * dt / s; yield return null; } } }

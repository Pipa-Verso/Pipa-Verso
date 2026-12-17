// 03/12/2026 (ep. 6): esconde o cartão "Clique para jogar" a cada quadro enquanto grava (só visual, nada grava)
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { static bool ligado;
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; if (ligado) return "já"; ligado = true;
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Sem()); return "sem cartão"; }
  static IEnumerator Sem() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); var f = typeof(PipaVerse.UI.HudUI).GetField("start", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
    while (Application.isPlaying) { var st = f?.GetValue(hud) as Component; if (st != null && st.gameObject.activeSelf) st.gameObject.SetActive(false); yield return null; } }
}

// 04/12/2026: também o cartão "Sua pipa" (painel kite: linha/tensão/altura). O trecho carretel → pinça NÃO é mais escondido
// (foi corrigido no jogo, CarretelNaMao). BaloesDeFala achado uma vez (GameObject.Find por quadro derrubou o editor às 04:52).
// 03/12/2026 (ep. 6): só na captura — esconde a cada quadro as etiquetas de distância (metros_pipa), os rótulos do mundo
// ("Sua pipa"), o cartão de dicas (prompt) e o cartão "Clique para jogar", a barra "Para trocar as manobras" (aviso_trocar) e os balões de fala dos NPCs (canvas BaloesDeFala). Nada grava; some ao sair do Play.
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Limpo()); return "hud limpo"; }
  static IEnumerator Limpo() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
    Canvas cvBal = null; var fP = typeof(PipaVerse.UI.HudUI).GetField("promptTxt", F); var fS = typeof(PipaVerse.UI.HudUI).GetField("start", F);
    while (Application.isPlaying) {
      foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)) if ((t.name == "metros_pipa" || t.name == "rotulos" || t.name == "aviso_trocar" || t.name == "kite") && t.gameObject.activeSelf) t.gameObject.SetActive(false);
      var p = fP?.GetValue(hud) as Component; if (p != null && p.transform.parent != null) p.transform.parent.gameObject.SetActive(false);
      var s = fS?.GetValue(hud) as Component; if (s != null) s.gameObject.SetActive(false);
      if (cvBal == null && Time.frameCount % 30 == 0) { var bal = GameObject.Find("BaloesDeFala"); if (bal != null) cvBal = bal.GetComponent<Canvas>(); }
      if (cvBal != null && cvBal.enabled) cvBal.enabled = false;
      yield return null; } }
}

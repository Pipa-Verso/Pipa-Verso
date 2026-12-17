// T11 (29/10/2026): mapa no PLAY. ARG: "abrir" | "fechar" | "zoom F;x;z" (zoom F vezes, centrado no ponto do mundo x;z) | "medir"
// "medir": nos ícones de lugar visíveis do mapa grande (fullPool) e do minimapa (miniPool): quantos têm círculo/aro ligado, pares
// de ícones com os quadrados sobrepostos (lado = tamanho do ícone), ícones sob o nome de um bairro. Não usa câmera nem RenderTexture.
using UnityEngine; using UnityEngine.UI; using System.Reflection; using System.Collections.Generic; using System.Globalization; using PipaVerse.UI;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static float P(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  static string Medir(List<RectTransform> pool, List<Text> nomes, string rot) {
    var ic = new List<RectTransform>(); int circ = 0;
    foreach (var rt in pool) { if (!rt.gameObject.activeInHierarchy) continue; var ico = rt.GetChild(1).GetComponent<Image>();
      if (!ico.enabled || rt.sizeDelta.x < 16f) continue;   // só ícones de lugar (selo); bolinhas de rota/rival/pipa são menores
      if (rt.GetComponent<Image>().enabled || rt.GetChild(0).GetComponent<Image>().enabled) circ++; ic.Add(rt); }
    int sob = 0; float menorCheb = 999; string ex = "";
    for (int i = 0; i < ic.Count; i++) for (int j = i + 1; j < ic.Count; j++) {
      var d = ic[i].anchoredPosition - ic[j].anchoredPosition; float lado = (ic[i].sizeDelta.x + ic[j].sizeDelta.x) / 2f;
      float ch = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)); menorCheb = Mathf.Min(menorCheb, ch - lado);
      if (ch < lado - 0.5f) { sob++; if (ex.Length < 160) ex += ic[i].GetChild(1).GetComponent<Image>().sprite?.name + "x" + ic[j].GetChild(1).GetComponent<Image>().sprite?.name + " "; } }
    int sobNome = 0;
    if (nomes != null) foreach (var rt in ic) foreach (var nb in nomes) {
      var c = nb.rectTransform.anchoredPosition; float hw = nb.preferredWidth / 2f, hh = 9f, m = rt.sizeDelta.x / 2f;
      if (Mathf.Abs(rt.anchoredPosition.x - c.x) < hw + m - 1f && Mathf.Abs(rt.anchoredPosition.y - c.y) < hh + m - 1f) sobNome++; }
    return $"[{rot}] ícones={ic.Count} com círculo/aro={circ} pares sobrepostos={sob} {ex}menor folga entre quadrados={menorCheb:F1}px sob nome de bairro={sobNome}";
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var g = Object.FindFirstObjectByType<GpsMapa>(); if (g == null) return "sem GpsMapa";
    var a = "@ARG@";
    if (a == "abrir" || a == "fechar") { g.Abrir(a == "abrir"); return "mapa aberto=" + g.open + " zoom=" + g.Zoom; }
    if (a.StartsWith("zoom ")) { var p = a.Substring(5).Split(';'); float f = P(p[0]); if (Mathf.Abs(f - g.Zoom) > 0.01f) g.ZoomNoCentro(f / g.Zoom); if (p.Length > 2) g.CentrarEm(new Vector3(P(p[1]), 0, P(p[2]))); return "zoom=" + g.Zoom; }
    if (a.StartsWith("roda ")) {   // T10: 3 cliques da roda pelo mesmo caminho do mapa (CliquesDaRoda + PASSO_RODA)
      int cl = int.Parse(a.Substring(5)); var mod = UnityEngine.EventSystems.EventSystem.current != null ? UnityEngine.EventSystems.EventSystem.current.currentInputModule : null;
      float porUnidade = GpsMapa.CliquesDaRoda(1f, mod); float scroll = cl / Mathf.Max(1e-4f, porUnidade);
      float z0 = g.Zoom; float d = GpsMapa.CliquesDaRoda(scroll, mod); g.ZoomNoPonto(Mathf.Pow(GpsMapa.PASSO_RODA, Mathf.Clamp(d, -3f, 3f)), Vector2.zero);
      return $"roda: módulo={(mod != null ? mod.GetType().Name : "nenhum")} scroll={scroll:F1} -> {d:F2} cliques; zoom {z0:F2} -> {g.Zoom:F2} (esperado ×{Mathf.Pow(GpsMapa.PASSO_RODA, cl):F2})"; }
    var full = (List<RectTransform>)typeof(GpsMapa).GetField("fullPool", F).GetValue(g);
    var mini = (List<RectTransform>)typeof(GpsMapa).GetField("miniPool", F).GetValue(g);
    var nomes = (List<Text>)typeof(GpsMapa).GetField("nomesBairros", F).GetValue(g);
    return (g.open ? Medir(full, nomes, "mapa grande zoom " + g.Zoom.ToString("F2")) : "(mapa fechado)") + " || " + Medir(mini, null, "minimapa");
  }
}

// 20/10/2026: centro e tamanho dos prédios do Centro (renderers com material de PrediosCentro), para fotografar o bairro.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    Bounds? b = null; int n = 0;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      var t = r.transform; bool ok = false; while (t != null) { if (t.name == "Bairro_Centro") { ok = true; break; } t = t.parent; }
      if (!ok || !r.enabled) continue; n++; if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; } }
    return b == null ? "nada" : $"{n} renderers; centro {b.Value.center} tamanho {b.Value.size}";
  }
}

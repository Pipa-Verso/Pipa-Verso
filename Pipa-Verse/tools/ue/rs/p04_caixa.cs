// 26/11/2026 (P04 SOLA DO APOIO): onde está um objeto da cena pelo nome, para o "tp" — "@ARG@" = nome exato (ex.: Entrada_Rampa_O).
// Devolve "POS x y z; caixa LxAxC m; sobe A m em C m (~N %)" pelo colisor/renderer do objeto (POS = centro, 1 m acima do topo), ou "não carregado".
// As rampas da cena (Entrada_Rampa_O/L, Palco_rampa, Rampa_LN_*) ficam em objetos na origem do bairro; a posição de verdade está na malha.
using UnityEngine; using UnityEditor; using System.Globalization;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var g = GameObject.Find(ARG.Trim()); if (g == null) return ARG + ": não carregado (GameObject.Find não achou)";
    var ci = CultureInfo.InvariantCulture; Bounds b = new Bounds(g.transform.position, Vector3.zero); bool tem = false;
    foreach (var c in g.GetComponentsInChildren<Collider>()) { if (!tem) { b = c.bounds; tem = true; } else b.Encapsulate(c.bounds); }
    if (!tem) foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
    if (!tem) return ARG + ": sem colisor nem malha";
    float comp = Mathf.Max(b.size.x, b.size.z);
    return string.Format(ci, "POS {0:F1} {1:F1} {2:F1}; {3}: caixa {4:F1} x {5:F2} x {6:F1} m; sobe {5:F2} m em {7:F1} m (~{8:F0} %)", b.center.x, b.max.y + 1f, b.center.z, ARG, b.size.x, b.size.y, b.size.z, comp, comp > 0.01f ? b.size.y / comp * 100f : 0f);
  }
}

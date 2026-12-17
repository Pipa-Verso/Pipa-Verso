// 17/10/2026 (lojas_rodas): só lê — filhos de ReeloCityBairros com a caixa de cada um
using UnityEngine; using System.Text;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    var r = GameObject.Find("ReeloCityBairros");
    foreach (Transform c in r.transform) {
      var rs = c.GetComponentsInChildren<Renderer>(true); Bounds b = default; bool ok = false;
      foreach (var x in rs) { if (!ok) { b = x.bounds; ok = true; } else b.Encapsulate(x.bounds); }
      sb.Append($"{c.name}|{c.childCount}|{c.gameObject.activeSelf}|{(ok ? $"x {b.min.x:F0}..{b.max.x:F0} z {b.min.z:F0}..{b.max.z:F0}" : "-")}\n");
    }
    return sb.ToString();
  }
}

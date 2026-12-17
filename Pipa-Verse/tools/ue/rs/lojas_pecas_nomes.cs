// 17/10/2026 (lojas_rodas): só lê — nomes das peças/materiais da BMX azul e de um skate do mapa
using UnityEngine; using System.Text;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder($"play={UnityEditor.EditorApplication.isPlaying}\n");
    foreach (var n in new[] { "BMX_Azul_inicio", "Skate_BMX_Azul_inicio" }) {
      var g = GameObject.Find(n); if (g == null) { sb.Append(n + " nao achei\n"); continue; }
      foreach (var r in g.GetComponentsInChildren<Renderer>(true)) {
        sb.Append($"{n} | {r.name} | {r.GetType().Name} | ");
        foreach (var m in r.sharedMaterials) sb.Append((m ? m.name + "[" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-") + "]" : "null") + ", ");
        sb.Append("\n");
      }
      foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true)) sb.Append($"  comp {c.GetType().Name} em {c.name}\n");
    }
    return sb.ToString();
  }
}

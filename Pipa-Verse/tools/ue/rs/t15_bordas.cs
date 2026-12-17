// T15 20/10: bordas com desnível real (>= 1 m) SEM proteção perto dos trechos de mureta removidos (leitura). ARG ignorado
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static List<Collider> chao = new List<Collider>();
  static float G(float x, float z, float yref) { float best = -999; foreach (var c in chao) if (c.Raycast(new Ray(new Vector3(x, yref + 2.5f, z), Vector3.down), out var h, 40) && h.point.y > best) best = h.point.y; return best; }
  public static string Run() {
    var zona = new Bounds(new Vector3(-10, 8, 330), new Vector3(300, 40, 200)); var nomesChao = new HashSet<Collider>();
    foreach (var col in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) {
      if (!col.enabled || !col.gameObject.activeInHierarchy || !col.bounds.Intersects(zona)) continue; var n = col.name;
      if (n.Contains("Asfalto") || n.Contains("Calcada") || n.StartsWith("Chao") || n.StartsWith("Patamar") || n.StartsWith("Laje_Principal") || n.StartsWith("Praca_Piso") || n.StartsWith("Patio")) chao.Add(col);
    }
    var centros = new[] { new Vector3(-111, 12.3f, 362), new Vector3(-82, 6.1f, 326), new Vector3(-66, 6.3f, 324), new Vector3(-19, 6.4f, 343), new Vector3(93, 12.4f, 363), new Vector3(99, 12.4f, 372) };
    var sb = new StringBuilder();
    foreach (var c in centros) {
      var semProt = new List<Vector3>(); int bordas = 0;
      for (float x = c.x - 12; x <= c.x + 12; x += 0.5f) for (float z = c.z - 12; z <= c.z + 12; z += 0.5f) {
        float g = G(x, z, c.y); if (Mathf.Abs(g - c.y) > 0.6f) continue;
        bool borda = false; foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) if (G(x + d.x * 0.6f, z + d.z * 0.6f, c.y) < g - 1.0f) borda = true;
        if (!borda) continue; bordas++;
        var p = new Vector3(x, g + 0.7f, z);
        bool prot = Physics.OverlapSphere(p, 0.55f, ~0, QueryTriggerInteraction.Ignore).Any(o => !chao.Contains(o));
        if (!prot) semProt.Add(new Vector3(x, g, z));
      }
      sb.Append($"centro {c}: pontos de borda {bordas}, sem proteção {semProt.Count}");
      if (semProt.Count > 0) sb.Append(" ex: ").Append(string.Join(" ", semProt.Where((v, i) => i % Mathf.Max(1, semProt.Count / 8) == 0).Select(v => v.ToString("F1"))));
      sb.Append("\n");
    }
    return sb.ToString();
  }
}

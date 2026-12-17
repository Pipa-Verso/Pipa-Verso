using UnityEngine; using System.Text; using PipaVerse;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    foreach (var p in new[] { new Vector3(37f, 6f, 8f), new Vector3(30f, 6f, 2f), new Vector3(44f, 6f, 14f), new Vector3(33f, 6f, 20f) }) {
      sb.Append($"({p.x},{p.z}): ");
      foreach (var h in Physics.RaycastAll(p, Vector3.down, 10f, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) sb.Append($"{h.collider.name}@{h.point.y:F4} ");
      sb.AppendLine();
    }
    // plano das linhas: renderer fino dentro do campo com textura
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      var b = r.bounds; if (b.size.y > 0.2f || b.size.x < 20f || b.size.x > 40f) continue;
      if (b.center.x < 20f || b.center.x > 55f || b.center.z < -10f || b.center.z > 26f) continue;
      sb.AppendLine($"plano: {r.name} y={b.center.y:F4} tam={b.size:F2} mat={(r.sharedMaterial != null ? r.sharedMaterial.name : "-")} ativo={r.enabled}");
    }
    return sb.ToString();
  }
}

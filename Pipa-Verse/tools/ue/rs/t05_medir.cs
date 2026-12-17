using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  string s = "";
  foreach (var n in new[]{"Criança na amarelinha 1","Criança na amarelinha 2"}) {
    var go = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t => t.name == n && t.gameObject.scene.IsValid());
    if (go == null) { s += n + ": NAO ACHEI\n"; continue; }
    var f = go.forward; float yaw = Mathf.Atan2(-f.x, f.z);
    s += $"{n}: pos={go.position} fwd={f} yawDeg={yaw*Mathf.Rad2Deg:F1} escala={go.lossyScale.x:F2} pai={go.parent?.name} ativo={go.gameObject.activeInHierarchy}\n";
    // chão na frente e atrás, a cada 0,5 m de -4 a +4
    for (float d = -4f; d <= 4.01f; d += 0.5f) {
      var p = go.position + f * d + Vector3.up * 3f;
      string hit = Physics.Raycast(p, Vector3.down, out var h, 8f) ? $"{h.point.y:F3} {h.collider.name}" : "nada";
      s += $"  d={d:F1}: {hit}\n";
    }
    // obstáculos na linha à frente/atrás a 0,5 m de altura
    foreach (var dir in new[]{f,-f}) {
      if (Physics.Raycast(go.position + Vector3.up*0.5f, dir, out var h2, 5f)) s += $"  obstaculo dir {dir}: {h2.distance:F2} m {h2.collider.name}\n";
      else s += $"  obstaculo dir {dir}: nenhum em 5 m\n";
    }
  }
  return s;
}}

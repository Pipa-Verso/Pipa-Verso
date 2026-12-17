using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03: depois de apagar, raios nas áreas onde estavam os retângulos: o que é a superfície de cima agora e a que altura
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var areas = new (string, float, float, float, float, float)[] { // nome, xmin, xmax, zmin, zmax, y antigo do retângulo
    ("obj10", -7.96f, 14f, 26f, 40.04f, 3.03f), ("obj21_0_0", -10f, 14f, -96f, -80.04f, 13.03f), ("obj21_200_0", -13.96f, -10f, -96f, -80.04f, 13.03f),
    ("obj17_0_0", -30f, -6f, -40f, -16f, 6.03f), ("obj17_200_0", -45.96f, -30f, -40f, -16f, 6.03f), ("obj17_0_200", -30f, -6f, -16f, -12.04f, 6.03f), ("obj17_200_200", -45.96f, -30f, -16f, -12.04f, 6.03f),
    ("obj9", -0.04f, 8f, 40f, 48.04f, 0.025f), ("obj16", -10f, 2f, 8f, 14f, 3.02f), ("obj19", -29f, -23f, -46f, -40.96f, 6.02f), ("obj20", 57f, 63f, -46f, -40.96f, 6.02f),
    ("obj5_0_0", 66f, 70.16f, 73.12f, 73.98f, 0.085f), ("obj5_200_0", 57.9f, 66f, 73.12f, 73.98f, 0.10f) };
  foreach (var (n, x0, x1, z0, z1, y) in areas) {
    int tot = 0, sem = 0; float maxd = 0, mind = 99; var sup = new Dictionary<string,int>();
    for (int i = 0; i < 9; i++) for (int j = 0; j < 9; j++) {
      var x = Mathf.Lerp(x0, x1, (i + .5f) / 9f); var z = Mathf.Lerp(z0, z1, (j + .5f) / 9f);
      // raio de cima, ignorando o que estiver mais de 1,2 m acima do piso antigo (telhado/árvore)
      if (!Physics.Raycast(new Vector3(x, y + 1.2f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) { sem++; continue; }
      tot++; var d = y - h.point.y; maxd = Mathf.Max(maxd, d); mind = Mathf.Min(mind, d); var nm = P(h.collider.transform); sup[nm] = (sup.TryGetValue(nm, out var c) ? c : 0) + 1; }
    o.AppendLine(n + ": raios com chão=" + tot + "/81 sem chão=" + sem + " | queda em relação ao piso antigo: min=" + mind.ToString("F3") + " max=" + maxd.ToString("F3") + " m | superfície: " + string.Join("; ", sup.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " x" + kv.Value)));
  }
  return o.ToString(); }}

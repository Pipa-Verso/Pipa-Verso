using UnityEngine; using System.Linq;
public static class Script { public static string Run() { string s = ""; int mask = PipaVerse.Tri.MascaraCenario;
  for (float x = 700; x <= 840; x += 10) for (float z = 20; z <= 95; z += 7.5f) {
    var p = new Vector3(x, 20, z); if (!Physics.Raycast(p, Vector3.down, out var h, 40f, mask, QueryTriggerInteraction.Ignore)) continue;
    var c = h.point;
    // 18 m livres para -X e 6 m de largura, de 0,2 a 2,5 m de altura
    bool livre = !Physics.CheckBox(c + new Vector3(-8f, 1.35f, 0), new Vector3(10f, 1.15f, 3.5f), Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
    if (!livre) continue;
    // chão quase plano: 7 raios ao longo de -X
    float ymin = 99, ymax = -99; bool ok = true;
    for (int k = 0; k <= 18; k += 3) { if (!Physics.Raycast(c + new Vector3(-k, 5, 0), Vector3.down, out var g, 10f, mask, QueryTriggerInteraction.Ignore)) { ok = false; break; } ymin = Mathf.Min(ymin, g.point.y); ymax = Mathf.Max(ymax, g.point.y); }
    if (ok && ymax - ymin < 0.3f) s += $"({x};{c.y:F2};{z}) chao={h.collider.name} desnivel={ymax - ymin:F2}\n";
  }
  return s.Length > 0 ? s : "nenhum"; } }

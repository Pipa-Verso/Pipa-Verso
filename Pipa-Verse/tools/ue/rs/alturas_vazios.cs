using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var s = "";
  var zonas = new (string n, float x0, float x1, float z0, float z1)[] { ("leste da Vila", 95, 170, -120, 65), ("oeste da Vila", -200, -100, -120, 65), ("norte da Vila", -190, 170, 80, 170) };
  foreach (var z in zonas) {
    float mn = 1e9f, mx = -1e9f; int n = 0; var nomes = new System.Collections.Generic.Dictionary<string, int>();
    for (float x = z.x0; x <= z.x1; x += 10) for (float y = z.z0; y <= z.z1; y += 10) {
      if (!Physics.Raycast(new Vector3(x, 300, y), Vector3.down, out var h, 600f)) continue;
      mn = Mathf.Min(mn, h.point.y); mx = Mathf.Max(mx, h.point.y); n++;
      var k = h.collider.name.Length > 16 ? h.collider.name.Substring(0, 16) : h.collider.name; nomes[k] = nomes.TryGetValue(k, out var c) ? c + 1 : 1; }
    s += $"{z.n}: {n} pontos, chão {mn:F1}..{mx:F1} m; " + string.Join(", ", nomes.OrderByDescending(p => p.Value).Take(4).Select(p => p.Key + "=" + p.Value)) + "\n";
  }
  return s;
} }

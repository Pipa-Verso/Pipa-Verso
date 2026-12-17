using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (2a tentativa): diagnóstico só leitura. Objetos flutuando nas áreas dos retângulos apagados, degrau do obj5/obj9, Rua_Calcada por cima do chão.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var areas = new (string, float, float, float, float, float)[] {
    ("obj10", -7.96f, 14f, 26f, 40.04f, 3.03f), ("obj21", -13.96f, 14f, -96f, -80.04f, 13.03f),
    ("obj17", -45.96f, -6f, -40f, -12.04f, 6.03f), ("obj9", -0.04f, 8f, 40f, 48.04f, 0.025f), ("obj16", -10f, 2f, 8f, 14f, 3.02f),
    ("obj19", -29f, -23f, -46f, -40.96f, 6.02f), ("obj20", 57f, 63f, -46f, -40.96f, 6.02f), ("obj5", 57.9f, 70.16f, 73.12f, 73.98f, 0.10f) };
  // 1) objetos (renderers) cuja base está na altura do piso antigo dentro da área: o que tem embaixo agora
  o.AppendLine("== objetos com base na altura do piso apagado ==");
  var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  var vistos = new HashSet<Transform>();
  foreach (var (n, x0, x1, z0, z1, y) in areas) foreach (var r in rends) {
    var b = r.bounds; if (b.max.x < x0 - .5f || b.min.x > x1 + .5f || b.max.z < z0 - .5f || b.min.z > z1 + .5f) continue;
    if (Mathf.Abs(b.min.y - y) > 0.06f) continue; var nm = P(r.transform);
    if (nm.Contains("Patamares_pedra") || nm.Contains("Chao_grama") || nm.Contains("MalhaViaria")) continue;
    // raios de baixo de pontos da base (5x5) partindo de 0,5 m acima da base, ignorando o próprio objeto
    float minGap = 99, maxGap = -99; int semChao = 0; var sup = new Dictionary<string,int>();
    for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) {
      var px = Mathf.Lerp(b.min.x, b.max.x, (i + .5f) / 5f); var pz = Mathf.Lerp(b.min.z, b.max.z, (j + .5f) / 5f);
      var hits = Physics.RaycastAll(new Vector3(px, b.min.y + 0.5f, pz), Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
      bool ok = false; foreach (var h in hits) { if (h.collider.transform.IsChildOf(r.transform.root == r.transform ? r.transform : r.transform) ) continue; if (h.collider.transform == r.transform) continue;
        var g = b.min.y - h.point.y; if (h.point.y > b.min.y + 0.05f) continue; minGap = Mathf.Min(minGap, g); maxGap = Mathf.Max(maxGap, g); var k = P(h.collider.transform); sup[k] = (sup.TryGetValue(k, out var c) ? c : 0) + 1; ok = true; break; }
      if (!ok) semChao++; }
    o.AppendLine(n + " | " + nm + " baseY=" + b.min.y.ToString("F3") + " bounds x[" + b.min.x.ToString("F1") + "," + b.max.x.ToString("F1") + "] z[" + b.min.z.ToString("F1") + "," + b.max.z.ToString("F1") + "] vão min=" + minGap.ToString("F3") + " max=" + maxGap.ToString("F3") + " semchao=" + semChao + " sob: " + string.Join("; ", sup.Select(kv => kv.Key + " x" + kv.Value)));
  }
  // 2) perfil da faixa do obj5 (z 73,12-73,98) e vizinhos: superfície de cima por raio, em linhas de x
  o.AppendLine("== perfil obj5 (x 56..71, z 72.6..74.6) ==");
  for (float z = 72.6f; z <= 74.61f; z += 0.25f) { var linha = "z=" + z.ToString("F2") + ":";
    for (float x = 56f; x <= 71.01f; x += 1f) { if (Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) linha += " " + h.point.y.ToString("F2") + "(" + h.collider.name.Substring(0, Mathf.Min(6, h.collider.name.Length)) + ")"; else linha += " --"; }
    o.AppendLine(linha); }
  o.AppendLine("== perfil obj9 (x -1..9, z 39..49) ==");
  for (float z = 39f; z <= 49.01f; z += 1f) { var linha = "z=" + z.ToString("F1") + ":";
    for (float x = -1f; x <= 9.01f; x += 1f) { if (Physics.Raycast(new Vector3(x, 1.2f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) linha += " " + h.point.y.ToString("F3") + "(" + h.collider.name.Substring(0, Mathf.Min(6, h.collider.name.Length)) + ")"; else linha += " --"; }
    o.AppendLine(linha); }
  // 3) Rua_Calcada: cada renderer, e se embaixo dele (até 0,3 m) existe outra superfície (chão por baixo)
  o.AppendLine("== renderers com Rua_Calcada / Concrete026 / Concrete044C ==");
  foreach (var r in rends) { var ms = r.sharedMaterials; if (ms == null) continue;
    var mm = ms.Where(m => m != null && (m.name.StartsWith("Rua_Calcada") || (m.mainTexture != null && (m.mainTexture.name.Contains("Concrete026") || m.mainTexture.name.Contains("Concrete044"))))).Select(m => m.name).Distinct().ToArray();
    if (mm.Length == 0) continue; var b = r.bounds; int sob = 0, tot = 0; var sup = new Dictionary<string,int>();
    for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) {
      var px = Mathf.Lerp(b.min.x, b.max.x, (i + .5f) / 5f); var pz = Mathf.Lerp(b.min.z, b.max.z, (j + .5f) / 5f);
      var hits = Physics.RaycastAll(new Vector3(px, b.max.y + 0.3f, pz), Vector3.down, b.size.y + 0.8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
      int idx = System.Array.FindIndex(hits, h => h.collider.transform == r.transform); if (idx < 0) continue; tot++;
      for (int k = idx + 1; k < hits.Length; k++) { if (hits[idx].point.y - hits[k].point.y < 0.3f && hits[k].collider.transform != r.transform) { sob++; var kk = P(hits[k].collider.transform); sup[kk] = (sup.TryGetValue(kk, out var c) ? c : 0) + 1; break; } } }
    o.AppendLine(P(r.transform) + " mat=" + string.Join(",", mm) + " centro=(" + b.center.x.ToString("F0") + "," + b.center.y.ToString("F1") + "," + b.center.z.ToString("F0") + ") tam=(" + b.size.x.ToString("F0") + "x" + b.size.z.ToString("F0") + ") raiosNoProprio=" + tot + " comChaoAte30cmEmbaixo=" + sob + " " + string.Join("; ", sup.Select(kv => kv.Key + " x" + kv.Value))); }
  return o.ToString(); }}

using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (2a): medição DEPOIS — escadas (pé e topo), objetos soltos (vão), buraco obj5 (grade 2 cm), áreas dos retângulos apagados.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  float Chao(Vector3 de, Transform ignora, out string quem) { quem = "--"; foreach (var h in Physics.RaycastAll(de, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (ignora && h.collider.transform.IsChildOf(ignora)) continue; quem = h.collider.name; return h.point.y; } return float.NaN; }
  o.AppendLine("== escadas ==");
  foreach (var nm in new[] { "Escada_1461", "Escada_1462", "Escada_1464", "Escada_1465" }) {
    var g = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Mapa_EscadasBlender/" + nm); var b = g.GetComponent<Renderer>().bounds;
    float pe = Chao(new Vector3(b.center.x, b.min.y + 0.3f, b.max.z + 0.3f), g.transform, out var q1); float topo = Chao(new Vector3(b.center.x, b.max.y + 0.3f, b.min.z - 0.3f), g.transform, out var q2);
    float sob = Chao(new Vector3(b.center.x, b.min.y + 0.01f, b.max.z - 0.05f), g.transform, out var q3);
    o.AppendLine(nm + " pos.y=" + g.transform.position.y.ToString("F3") + " base=" + b.min.y.ToString("F3") + " chão no pé=" + pe.ToString("F3") + "(" + q1 + ") chão sob o 1o degrau=" + sob.ToString("F3") + " -> vão " + (b.min.y - sob).ToString("F3") + " | topo da escada=" + b.max.y.ToString("F3") + " patamar=" + topo.ToString("F3") + "(" + q2 + ") -> desnível " + (b.max.y - topo).ToString("F3")); }
  o.AppendLine("== objetos soltos (vão das peças de apoio) ==");
  foreach (var nome in new[] { "Bicicletas/BMX_Preta_mirante", "Bicicletas/BMX_Azul_inicio", "Skates/Skate_BMX_Azul_inicio", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Varal_Vento", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Folhas_Secas" }) {
    var g = GameObject.Find(nome); var rs = g.GetComponentsInChildren<Renderer>(); float ymin = rs.Min(r => r.bounds.min.y); var l = nome + " pos.y=" + g.transform.position.y.ToString("F3") + ":";
    foreach (var r in rs) { var b = r.bounds; if (b.min.y > ymin + 0.06f) continue; var c = Chao(new Vector3(b.center.x, b.min.y + 0.3f, b.center.z), g.transform, out var q); l += " " + r.name + "=" + (b.min.y - c).ToString("F3"); }
    o.AppendLine(l); }
  o.AppendLine("== calçada do obj5 (x 57,5..70,5 z 72,9..74,2, grade 2 cm) ==");
  int baixo = 0, tot = 0; float ymn = 9, ymx = -9; var sup = new Dictionary<string,int>();
  for (float x = 57.51f; x < 70.5f; x += 0.02f) for (float z = 72.91f; z < 74.2f; z += 0.02f) { var y = Chao(new Vector3(x, 3f, z), null, out var q); tot++; if (y < 0.10f) baixo++; ymn = Mathf.Min(ymn, y); ymx = Mathf.Max(ymx, y); sup[q] = (sup.TryGetValue(q, out var c) ? c : 0) + 1; }
  o.AppendLine("raios=" + tot + " na grama/abaixo de 0,10=" + baixo + " altura min=" + ymn.ToString("F3") + " max=" + ymx.ToString("F3") + " | " + string.Join("; ", sup.Select(kv => kv.Key + " x" + kv.Value)));
  o.AppendLine("== áreas dos retângulos apagados (9x9 raios) ==");
  var areas = new (string, float, float, float, float, float)[] {
    ("obj10", -7.96f, 14f, 26f, 40.04f, 3.03f), ("obj21", -13.96f, 14f, -96f, -80.04f, 13.03f), ("obj17", -45.96f, -6f, -40f, -12.04f, 6.03f),
    ("obj9", -0.04f, 8f, 40f, 48.04f, 0.025f), ("obj16", -10f, 2f, 8f, 14f, 3.02f), ("obj19", -29f, -23f, -46f, -40.96f, 6.02f), ("obj20", 57f, 63f, -46f, -40.96f, 6.02f) };
  foreach (var (n, x0, x1, z0, z1, y) in areas) { int sem = 0; var s2 = new Dictionary<string,int>();
    for (int i = 0; i < 9; i++) for (int j = 0; j < 9; j++) { var c = Chao(new Vector3(Mathf.Lerp(x0, x1, (i + .5f) / 9f), y + 1.2f, Mathf.Lerp(z0, z1, (j + .5f) / 9f)), null, out var q); if (float.IsNaN(c)) sem++; else s2[q] = (s2.TryGetValue(q, out var k) ? k : 0) + 1; }
    o.AppendLine(n + " sem chão=" + sem + " | " + string.Join("; ", s2.Select(kv => kv.Key + " x" + kv.Value))); }
  int nCalc = 0; foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name.StartsWith("calcada_obj") || t.name.StartsWith("Rampa_LN_Sul_Calcada")) nCalc++;
  o.AppendLine("objetos calcada_obj*/Rampa_LN_Sul_Calcada* na cena: " + nCalc);
  return o.ToString(); }}

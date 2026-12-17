using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (3a rodada): medição por raio sobre a cena atual (só leitura).
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  float Chao(Vector3 de, Transform ignora, out string quem, float dist = 3f) { quem = "--"; foreach (var h in Physics.RaycastAll(de, Vector3.down, dist, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (ignora && h.collider.transform.IsChildOf(ignora)) continue; quem = h.collider.name; return h.point.y; } return float.NaN; }
  Physics.SyncTransforms();
  var pedraGo = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n"); var pedraCol = pedraGo.GetComponent<MeshCollider>();
  var pm = pedraGo.GetComponent<MeshFilter>().sharedMesh;
  o.AppendLine("== malha da pedra: v=" + pm.vertexCount + " tri=" + pm.triangles.Length / 3 + " colisor=" + (pedraCol.sharedMesh == pm) + " material=" + pedraGo.GetComponent<MeshRenderer>().sharedMaterial.name);
  // ---------- obj9 ----------
  o.AppendLine("== área do antigo obj9: grade 5 cm x[-0,04..8,00] z[43,00..48,04] (raio de y=2,5) ==");
  int tot = 0, grama = 0, sem = 0; var sup = new Dictionary<string, int>(); float pmin = 9, pmax = -9;
  for (float x = -0.015f; x < 8f; x += 0.05f) for (float z = 43.025f; z < 48.04f; z += 0.05f) { tot++; var y = Chao(new Vector3(x, 2.5f, z), null, out var q, 5f);
    if (float.IsNaN(y)) { sem++; continue; } sup[q] = (sup.TryGetValue(q, out var c) ? c : 0) + 1; if (q == "Chao_grama_cidade") grama++; if (q == pedraGo.name) { pmin = Mathf.Min(pmin, y); pmax = Mathf.Max(pmax, y); } }
  o.AppendLine("raios=" + tot + " sem chão=" + sem + " grama=" + grama + " pedra y " + pmin.ToString("F3") + ".." + pmax.ToString("F3") + " | " + string.Join("; ", sup.Select(kv => kv.Key + " x" + kv.Value)));
  o.AppendLine("== borda da extensão (perfil em x=4, z 47,9..48,5 e em z=45,5, x -0,5..0,1 e 7,9..8,5) ==");
  var lin = "z:"; for (float z = 47.90f; z <= 48.501f; z += 0.05f) lin += " " + z.ToString("F2") + "=" + Chao(new Vector3(4, 2.5f, z), null, out var q, 5f).ToString("F3") + q.Substring(0, 2); o.AppendLine(lin);
  lin = "x oeste:"; for (float x = -0.50f; x <= 0.101f; x += 0.05f) lin += " " + x.ToString("F2") + "=" + Chao(new Vector3(x, 2.5f, 45.5f), null, out var q, 5f).ToString("F3") + q.Substring(0, 2); o.AppendLine(lin);
  lin = "x leste:"; for (float x = 7.90f; x <= 8.501f; x += 0.05f) lin += " " + x.ToString("F2") + "=" + Chao(new Vector3(x, 2.5f, 45.5f), null, out var q, 5f).ToString("F3") + q.Substring(0, 2); o.AppendLine(lin);
  o.AppendLine("== Escada_1461: perfil x=4 (z 48,0 -> 46,4) e base x chão ==");
  var e1461 = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Mapa_EscadasBlender/Escada_1461");
  lin = ""; for (float z = 48.0f; z >= 46.39f; z -= 0.04f) lin += " " + z.ToString("F2") + "=" + Chao(new Vector3(4, 2.9f, z), null, out var q, 5f).ToString("F3"); o.AppendLine(lin);
  { var b = e1461.GetComponent<Renderer>().bounds; var pisos = new List<float>();
    foreach (var x in new[] { 1.2f, 2.5f, 4f, 5.5f, 6.8f }) foreach (var z in new[] { 43.5f, 45f, 47.3f }) pisos.Add(Chao(new Vector3(x, 0.05f, z), e1461.transform, out var q));
    float fr = Chao(new Vector3(4, 0.3f, 47.7f), null, out var qf, 1f); float d1 = Chao(new Vector3(4, 0.5f, 47.35f), null, out var qd, 1f);
    o.AppendLine("base da escada=" + b.min.y.ToString("F3") + " chão debaixo (15 raios) " + pisos.Min().ToString("F3") + ".." + pisos.Max().ToString("F3") + " -> vão " + (b.min.y - pisos.Max()).ToString("F3") + ".." + (b.min.y - pisos.Min()).ToString("F3") + " | chão na frente do 1º degrau=" + fr.ToString("F3") + "(" + qf + ") 1º piso=" + d1.ToString("F3") + "(" + qd + ") -> espelho do 1º degrau=" + (d1 - fr).ToString("F3")); }
  o.AppendLine("== blocos Casa_C14xx_Pedras / C234 (base x chão) ==");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => (r.name.StartsWith("Casa_C146") || r.name == "Casa_C234_Pedras") && r.name.EndsWith("_Pedras")).OrderBy(r => r.name)) {
    var b = r.bounds; var ys = new List<float>(); foreach (var fx in new[] { 0.1f, 0.5f, 0.9f }) foreach (var fz in new[] { 0.1f, 0.5f, 0.9f }) { var y = Chao(new Vector3(Mathf.Lerp(b.min.x, b.max.x, fx), b.min.y + 0.02f, Mathf.Lerp(b.min.z, b.max.z, fz)), r.transform, out var q); if (!float.IsNaN(y)) ys.Add(y); }
    o.AppendLine(" " + r.name + " base=" + b.min.y.ToString("F3") + " chão " + (ys.Count > 0 ? ys.Min().ToString("F3") + ".." + ys.Max().ToString("F3") + " vão máx " + (b.min.y - ys.Min()).ToString("F3") : "nenhum") + " raios=" + ys.Count); }
  // ---------- obj5 ----------
  o.AppendLine("== calçada do obj5 (x 57,5..70,5 z 72,9..74,2, grade 2 cm) ==");
  int baixo = 0; tot = 0; float ymn = 9, ymx = -9; sup.Clear();
  for (float x = 57.51f; x < 70.5f; x += 0.02f) for (float z = 72.91f; z < 74.2f; z += 0.02f) { var y = Chao(new Vector3(x, 3f, z), null, out var q); tot++; if (y < 0.10f) baixo++; ymn = Mathf.Min(ymn, y); ymx = Mathf.Max(ymx, y); sup[q] = (sup.TryGetValue(q, out var c) ? c : 0) + 1; }
  o.AppendLine("raios=" + tot + " na grama/abaixo de 0,10=" + baixo + " altura min=" + ymn.ToString("F3") + " max=" + ymx.ToString("F3") + " | " + string.Join("; ", sup.Select(kv => kv.Key + " x" + kv.Value)));
  { float pm2 = 9, px2 = -9; int np = 0; for (float x = 57.51f; x < 70.5f; x += 0.02f) for (float z = 72.91f; z < 74.2f; z += 0.02f) { var y = Chao(new Vector3(x, 3f, z), null, out var q); if (q != pedraGo.name) continue; np++; pm2 = Mathf.Min(pm2, y); px2 = Mathf.Max(px2, y);
      // vizinho mais alto em volta (4 cm)
    } o.AppendLine("pontos em pedra=" + np + " y " + pm2.ToString("F3") + ".." + px2.ToString("F3")); }
  // ---------- áreas dos retângulos ----------
  o.AppendLine("== áreas dos 13 retângulos apagados (9x9 raios cada) ==");
  var areas = new (string, float, float, float, float, float)[] {
    ("obj10", -7.96f, 14f, 26f, 40.04f, 3.03f), ("obj21_0_0", -10f, 14f, -96f, -80.04f, 13.03f), ("obj21_200_0", -13.96f, -10f, -96f, -80.04f, 13.03f), ("obj17_0_0", -30f, -6f, -40f, -16f, 6.03f), ("obj17_200_0", -45.96f, -30f, -40f, -16f, 6.03f),
    ("obj17_0_200", -30f, -6f, -16f, -12.04f, 6.03f), ("obj17_200_200", -45.96f, -30f, -16f, -12.04f, 6.03f),
    ("obj9", -0.04f, 8f, 43f, 48.04f, 0.025f), ("obj16", -10f, 2f, 8f, 14f, 3.02f), ("obj19", -29f, -23f, -46f, -40.96f, 6.02f), ("obj20", 57f, 63f, -46f, -40.96f, 6.02f), ("obj5_0_0", 66f, 70.16f, 73.12f, 73.98f, 0.09f), ("obj5_200_0", 57.9f, 66f, 73.12f, 73.98f, 0.11f) };
  foreach (var (n, x0, x1, z0, z1, y) in areas) { int s0 = 0, gr = 0; var s2 = new Dictionary<string, int>(); float dmin = 9, dmax = -9;
    for (int i = 0; i < 9; i++) for (int j = 0; j < 9; j++) { var c = Chao(new Vector3(Mathf.Lerp(x0, x1, (i + .5f) / 9f), y + 1.2f, Mathf.Lerp(z0, z1, (j + .5f) / 9f)), null, out var q); if (float.IsNaN(c)) { s0++; continue; } s2[q] = (s2.TryGetValue(q, out var k) ? k : 0) + 1; if (q == "Chao_grama_cidade") gr++;
      if (q == pedraGo.name || q.Contains("Calcada") || q.Contains("Preenchimento")) { dmin = Mathf.Min(dmin, c - y); dmax = Mathf.Max(dmax, c - y); } }
    o.AppendLine(n + " sem chão=" + s0 + " grama=" + gr + " piso-retângulo antigo " + dmin.ToString("F3") + ".." + dmax.ToString("F3") + " | " + string.Join("; ", s2.Select(kv => kv.Key + " x" + kv.Value))); }
  // ---------- escadas e objetos soltos ----------
  o.AppendLine("== escadas 1462/1464/1465 ==");
  foreach (var nm in new[] { "Escada_1462", "Escada_1464", "Escada_1465" }) {
    var g = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Mapa_EscadasBlender/" + nm); var b = g.GetComponent<Renderer>().bounds;
    float topo = Chao(new Vector3(b.center.x, b.max.y + 0.3f, b.min.z - 0.3f), g.transform, out var q2); float sob = Chao(new Vector3(b.center.x, b.min.y + 0.01f, b.max.z - 0.05f), g.transform, out var q3);
    o.AppendLine(nm + " pos.y=" + g.transform.position.y.ToString("F3") + " base=" + b.min.y.ToString("F3") + " chão sob o 1º degrau=" + sob.ToString("F3") + "(" + q3 + ") vão " + (b.min.y - sob).ToString("F3") + " | topo=" + b.max.y.ToString("F3") + " patamar=" + topo.ToString("F3") + "(" + q2 + ") desnível " + (b.max.y - topo).ToString("F3")); }
  o.AppendLine("== objetos soltos (vão das peças de apoio) ==");
  foreach (var nome in new[] { "Bicicletas/BMX_Preta_mirante", "Bicicletas/BMX_Azul_inicio", "Skates/Skate_BMX_Azul_inicio", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Varal_Vento", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Folhas_Secas" }) {
    var g = GameObject.Find(nome); if (!g) { o.AppendLine("sem " + nome); continue; } var rs = g.GetComponentsInChildren<Renderer>(); float ymin = rs.Min(r => r.bounds.min.y); var l = nome + " pos.y=" + g.transform.position.y.ToString("F3") + ":";
    foreach (var r in rs) { var b = r.bounds; if (b.min.y > ymin + 0.06f) continue; var c = Chao(new Vector3(b.center.x, b.min.y + 0.3f, b.center.z), g.transform, out var q); l += " " + r.name + "=" + (b.min.y - c).ToString("F3"); }
    o.AppendLine(l); }
  // ---------- rampas ----------
  o.AppendLine("== Rampas_LajeNova (filhos) e chão onde ficavam as Rampa_LN_Sul_Calcada* (0,0,33) ==");
  var ramp = GameObject.Find("ReeloCityBairros/Rampas_LajeNova");
  if (ramp) foreach (Transform t in ramp.transform) { var mf = t.GetComponent<MeshFilter>(); o.AppendLine(" " + t.name + " pos=" + t.position + " v=" + (mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : -1)); }
  { var ys = new Dictionary<string, int>(); float mn = 99, mx = -99; for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) { var y = Chao(new Vector3(i * 0.5f, 6f, 33 + j * 0.5f), null, out var q, 10f); ys[q] = (ys.TryGetValue(q, out var c) ? c : 0) + 1; mn = Mathf.Min(mn, y); mx = Mathf.Max(mx, y); }
    o.AppendLine(" 25 raios em volta de (0,_,33): y " + mn.ToString("F3") + ".." + mx.ToString("F3") + " | " + string.Join("; ", ys.Select(kv => kv.Key + " x" + kv.Value))); }
  // ---------- textura Concrete026 por cima da pedra ----------
  o.AppendLine("== renderers com a textura do print (Concrete026) — vértices por cima do chão de pedra? ==");
  int nR = 0, nSobre = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var ms = r.sharedMaterials.Where(m => m && m.GetTexturePropertyNames().Any(p => m.GetTexture(p) && m.GetTexture(p).name.StartsWith("Concrete026"))).ToList(); if (ms.Count == 0) continue; nR++;
    var mf = r.GetComponent<MeshFilter>(); var b = r.bounds; int amost = 0, sobre = 0;
    var pts = new List<Vector3>();
    if (mf && mf.sharedMesh && mf.sharedMesh.isReadable) { var vs = mf.sharedMesh.vertices; int passo = Mathf.Max(1, vs.Length / 600); for (int k = 0; k < vs.Length; k += passo) pts.Add(r.transform.TransformPoint(vs[k])); }
    else for (int i = 0; i < 12; i++) for (int j = 0; j < 12; j++) pts.Add(new Vector3(Mathf.Lerp(b.min.x, b.max.x, (i + .5f) / 12), b.max.y, Mathf.Lerp(b.min.z, b.max.z, (j + .5f) / 12)));
    foreach (var p in pts) { amost++; if (pedraCol.Raycast(new Ray(p + Vector3.up * 0.02f, Vector3.down), out var h, 1.0f)) sobre++; }
    if (sobre > 0) nSobre++;
    o.AppendLine(" " + P(r.transform) + " ativo=" + r.gameObject.activeInHierarchy + " mats=" + string.Join(",", ms.Select(m => m.name)) + " b=" + b.min.ToString("F1") + "-" + b.max.ToString("F1") + " amostras=" + amost + " POR_CIMA_DA_PEDRA=" + sobre); }
  o.AppendLine("total renderers com Concrete026=" + nR + " ; com algum ponto por cima da pedra=" + nSobre);
  int nCalc = 0; foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name.StartsWith("calcada_obj") || t.name.StartsWith("Rampa_LN_Sul_Calcada") || t.name.StartsWith("Preenchimento_frestas_obj5") || t.name.StartsWith("t03_")) nCalc++;
  o.AppendLine("objetos calcada_obj*/Rampa_LN_Sul_Calcada*/Preenchimento_frestas_obj5/t03_* na cena: " + nCalc);
  return o.ToString(); }}

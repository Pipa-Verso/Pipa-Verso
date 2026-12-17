using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (2a tentativa): só leitura. Buraco do obj5, escadas (topo x patamar), palmeira, lista exata de Rua_Calcada.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  o.AppendLine("== buraco obj5: pontos com chão < 0,10 (grade 5 cm, x 57,5..70,5 z 72,9..74,2) ==");
  float bx0 = 99, bx1 = -99, bz0 = 99, bz1 = -99; int n = 0; var viz = new Dictionary<string,int>();
  for (float x = 57.5f; x <= 70.5f; x += 0.05f) for (float z = 72.9f; z <= 74.2f; z += 0.05f) {
    if (!Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) { n++; continue; }
    if (h.point.y < 0.10f) { n++; bx0 = Mathf.Min(bx0, x); bx1 = Mathf.Max(bx1, x); bz0 = Mathf.Min(bz0, z); bz1 = Mathf.Max(bz1, z); var k = P(h.collider.transform); viz[k] = (viz.TryGetValue(k, out var c) ? c : 0) + 1; } }
  o.AppendLine("pontos baixos=" + n + " x[" + bx0.ToString("F2") + "," + bx1.ToString("F2") + "] z[" + bz0.ToString("F2") + "," + bz1.ToString("F2") + "] " + string.Join("; ", viz.Select(kv => kv.Key + " x" + kv.Value)));
  if (n > 0) for (float z = bz0 - 0.15f; z <= bz1 + 0.16f; z += 0.05f) { var l = "z=" + z.ToString("F2") + ":";
    for (float x = bx0 - 0.15f; x <= bx1 + 0.16f; x += 0.05f) { if (Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) l += " " + h.point.y.ToString("F2") + h.collider.name.Substring(0, 2); else l += " --"; } o.AppendLine(l); }
  // colisores e renderers do Preenchimento_frestas e da calçada vizinha
  foreach (var nome in new[] { "ReeloCityBairros/MalhaViaria/Preenchimento_frestas" }) { var g = GameObject.Find(nome); if (!g) { o.AppendLine("sem " + nome); continue; }
    var mf = g.GetComponent<MeshFilter>(); var mr = g.GetComponent<MeshRenderer>(); var mc = g.GetComponent<MeshCollider>();
    o.AppendLine(nome + " malha=" + (mf ? AssetDatabase.GetAssetPath(mf.sharedMesh) + ":" + mf.sharedMesh.name + " v=" + mf.sharedMesh.vertexCount : "-") + " mat=" + (mr ? string.Join(",", mr.sharedMaterials.Select(m => m ? m.name : "null")) : "-") + " col=" + (mc ? (mc.sharedMesh ? mc.sharedMesh.name : "null") : "-") + " static=" + g.isStatic); }
  o.AppendLine("== escadas ==");
  foreach (var nm in new[] { "Escada_1461", "Escada_1462", "Escada_1464", "Escada_1465" }) {
    var g = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Mapa_EscadasBlender/" + nm); if (!g) { o.AppendLine("sem " + nm); continue; }
    var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    o.AppendLine(nm + " pos=" + g.transform.position.ToString("F3") + " rot=" + g.transform.eulerAngles.ToString("F1") + " esc=" + g.transform.lossyScale.ToString("F3") + " static=" + g.isStatic + " filhos=" + g.transform.childCount + " cols=" + g.GetComponentsInChildren<Collider>().Length + " bounds min=" + b.min.ToString("F3") + " max=" + b.max.ToString("F3"));
    // perfil ao longo do maior eixo horizontal, no centro do outro
    bool eixoX = b.size.x > b.size.z; float c0 = eixoX ? b.center.z : b.center.x; var l = " perfil(" + (eixoX ? "x" : "z") + "):";
    float a0 = (eixoX ? b.min.x : b.min.z) - 1.0f, a1 = (eixoX ? b.max.x : b.max.z) + 1.0f;
    for (float a = a0; a <= a1 + 0.001f; a += 0.25f) { var p = eixoX ? new Vector3(a, b.max.y + 1f, c0) : new Vector3(c0, b.max.y + 1f, a);
      if (Physics.Raycast(p, Vector3.down, out var h, b.size.y + 4f, ~0, QueryTriggerInteraction.Ignore)) l += " " + a.ToString("F2") + "=" + h.point.y.ToString("F3") + "(" + h.collider.name.Substring(0, Mathf.Min(5, h.collider.name.Length)) + ")"; else l += " " + a.ToString("F2") + "=--"; }
    o.AppendLine(l);
    // pés: cantos inferiores, vão até o chão abaixo (ignorando a própria escada)
    foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var vs = mf.sharedMesh.vertices; float ymin = float.MaxValue; foreach (var v in vs) ymin = Mathf.Min(ymin, r.transform.TransformPoint(v).y);
      int cont = 0; float gmin = 99, gmax = -99; foreach (var v in vs) { var w = r.transform.TransformPoint(v); if (w.y > ymin + 0.005f) continue; cont++;
        foreach (var h in Physics.RaycastAll(w + Vector3.up * 0.3f, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (h.collider.transform.IsChildOf(g.transform)) continue; var gap = w.y - h.point.y; gmin = Mathf.Min(gmin, gap); gmax = Mathf.Max(gmax, gap); break; } }
      o.AppendLine("  " + r.name + " vértices da base=" + cont + " yBase=" + ymin.ToString("F3") + " vão até o chão min=" + gmin.ToString("F3") + " max=" + gmax.ToString("F3")); }
  }
  o.AppendLine("== palmeira obj5 ==");
  { var g = GameObject.Find("ModelosCenario/arvore_palmeira"); if (g) { foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var mf = r.GetComponent<MeshFilter>(); var vs = mf.sharedMesh.vertices; float ymin = float.MaxValue; Vector3 pm = Vector3.zero; foreach (var v in vs) { var w = r.transform.TransformPoint(v); if (w.y < ymin) { ymin = w.y; pm = w; } }
      Physics.Raycast(new Vector3(pm.x, 3f, pm.z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore);
      o.AppendLine(r.name + " ponto mais baixo=" + pm.ToString("F3") + " chão ali=" + (h.collider ? h.point.y.ToString("F3") + " " + P(h.collider.transform) : "--")); } } }
  o.AppendLine("== Rua_Calcada (material exato) ==");
  var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Rua_Calcada t:Material").First(gd => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(gd)) == "Rua_Calcada")));
  o.AppendLine("material: " + AssetDatabase.GetAssetPath(mat) + " textura=" + (mat.mainTexture ? mat.mainTexture.name : "-"));
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    if (!r.sharedMaterials.Contains(mat)) continue; var b = r.bounds;
    o.AppendLine(P(r.transform) + " ativo=" + r.gameObject.activeInHierarchy + " x[" + b.min.x.ToString("F0") + "," + b.max.x.ToString("F0") + "] y[" + b.min.y.ToString("F2") + "," + b.max.y.ToString("F2") + "] z[" + b.min.z.ToString("F0") + "," + b.max.z.ToString("F0") + "]"); }
  return o.ToString(); }}

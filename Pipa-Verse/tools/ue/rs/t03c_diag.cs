using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (3a rodada): diagnóstico só leitura — chão de pedra da Vila, área do obj9, obj5, Rua_Calcada por cima da pedra.
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
  var o = new System.Text.StringBuilder();
  var pedra = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra");
  o.AppendLine("== Vila_Patamares_pedra pos=" + pedra.transform.position + " rot=" + pedra.transform.eulerAngles + " esc=" + pedra.transform.lossyScale);
  foreach (Transform c in pedra.GetComponentsInChildren<Transform>(true)) {
    var mf = c.GetComponent<MeshFilter>(); var mr = c.GetComponent<MeshRenderer>(); var mc = c.GetComponent<MeshCollider>();
    o.AppendLine(" " + P(c) + " pos=" + c.position.ToString("F3") + " rot=" + c.eulerAngles + " esc=" + c.lossyScale.ToString("F3") + " layer=" + c.gameObject.layer + " static=" + GameObjectUtility.GetStaticEditorFlags(c.gameObject));
    if (mf && mf.sharedMesh) { var m = mf.sharedMesh; o.AppendLine("   mesh=" + m.name + " path=" + AssetDatabase.GetAssetPath(m) + " v=" + m.vertexCount + " sub=" + m.subMeshCount + " readable=" + m.isReadable + " idx=" + m.indexFormat + " bounds=" + mr.bounds.min.ToString("F3") + "-" + mr.bounds.max.ToString("F3") + " uvch=" + string.Join(",", Enumerable.Range(0, 4).Where(i => m.HasVertexAttribute((UnityEngine.Rendering.VertexAttribute)(4 + i)))) + " attrs=" + string.Join(",", m.GetVertexAttributes().Select(a => a.attribute + ":" + a.format + "x" + a.dimension))); }
    if (mr) o.AppendLine("   mats=" + string.Join(",", mr.sharedMaterials.Select(x => x ? x.name + "(" + AssetDatabase.GetAssetPath(x) + ")" : "null")) + " sombra=" + mr.shadowCastingMode + " lightmapIdx=" + mr.lightmapIndex + " probes=" + mr.lightProbeUsage);
    if (mc) o.AppendLine("   col=" + (mc.sharedMesh ? mc.sharedMesh.name + " " + AssetDatabase.GetAssetPath(mc.sharedMesh) + " v=" + mc.sharedMesh.vertexCount : "null") + " convex=" + mc.convex + " en=" + mc.enabled);
    foreach (var comp in c.GetComponents<Component>()) o.Append("   [" + comp.GetType().Name + "]"); o.AppendLine();
  }
  Physics.SyncTransforms();
  // UV: amostra raios na pedra perto de (3,?,33) e (-26,?,-26)
  o.AppendLine("== UV da pedra (textureCoord x mundo) ==");
  foreach (var q in new[] { new Vector2(3, 30), new Vector2(4, 30), new Vector2(3, 31), new Vector2(-26, -26), new Vector2(-25, -26), new Vector2(-26, -25), new Vector2(0, -88) }) {
    foreach (var h in Physics.RaycastAll(new Vector3(q.x, 40, q.y), Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
      if (h.collider.transform.IsChildOf(pedra.transform)) { o.AppendLine(" xz=" + q + " y=" + h.point.y.ToString("F3") + " uv=" + h.textureCoord.ToString("F4") + " uv2=" + h.textureCoord2.ToString("F4") + " n=" + h.normal.ToString("F2") + " tri=" + h.triangleIndex); break; }
  }
  // grade em volta do obj9: x -4..12, z 36..52, passo 0,5
  o.AppendLine("== área obj9 (x -4..12, z 36..52, passo 0,5): y + código do 1º objeto ==");
  var cods = new Dictionary<string, string>();
  for (float z = 52; z >= 36f; z -= 0.5f) { var lin = "z=" + z.ToString("F1") + ":";
    for (float x = -4; x <= 12f; x += 0.5f) {
      if (Physics.Raycast(new Vector3(x, 2.5f, z), Vector3.down, out var h, 10, ~0, QueryTriggerInteraction.Ignore)) {
        var n = P(h.collider.transform); if (!cods.ContainsKey(n)) cods[n] = "#" + cods.Count; lin += " " + h.point.y.ToString("F2") + cods[n]; } else lin += " --"; }
    o.AppendLine(lin); }
  foreach (var kv in cods) o.AppendLine(kv.Value + " = " + kv.Key);
  // objetos que encostam na área
  o.AppendLine("== renderers na área obj9 (bounds tocam x -1..9 z 39..49, y<1,5) ==");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var b = r.bounds;
    if (b.max.x < -1 || b.min.x > 9 || b.max.z < 39 || b.min.z > 49 || b.min.y > 1.5f || b.max.y < -0.5f) continue; if (b.size.x > 60 || b.size.z > 60) continue;
    o.AppendLine(" " + P(r.transform) + " b=" + b.min.ToString("F3") + "-" + b.max.ToString("F3") + " mat=" + (r.sharedMaterial ? r.sharedMaterial.name : "-") + " col=" + (r.GetComponent<Collider>() ? r.GetComponent<Collider>().GetType().Name : "-")); }
  // obj5
  var f5 = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas_obj5");
  o.AppendLine("== Preenchimento_frestas_obj5: " + (f5 ? f5.GetComponent<Renderer>().bounds.min.ToString("F3") + "-" + f5.GetComponent<Renderer>().bounds.max.ToString("F3") + " mesh=" + AssetDatabase.GetAssetPath(f5.GetComponent<MeshFilter>().sharedMesh) : "não existe"));
  // obj5 grade: o que há embaixo de cada ponto se ignorar o obj5
  o.AppendLine("== obj5 x 57,5..70,5 z 72,9..74,2 passo 0,1 (ignorando Preenchimento_frestas_obj5): resumo por objeto ==");
  var cont = new Dictionary<string, (int n, float mn, float mx)>();
  for (float x = 57.5f; x <= 70.5f; x += 0.1f) for (float z = 72.9f; z <= 74.2f; z += 0.1f) {
    foreach (var h in Physics.RaycastAll(new Vector3(x, 3, z), Vector3.down, 6, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) {
      if (f5 && h.collider.gameObject == f5) continue; var n = P(h.collider.transform);
      cont.TryGetValue(n, out var v); cont[n] = (v.n + 1, v.n == 0 ? h.point.y : Mathf.Min(v.mn, h.point.y), v.n == 0 ? h.point.y : Mathf.Max(v.mx, h.point.y)); break; } }
  foreach (var kv in cont) o.AppendLine(" " + kv.Key + " n=" + kv.Value.n + " y " + kv.Value.mn.ToString("F3") + ".." + kv.Value.mx.ToString("F3"));
  o.AppendLine("pedra mais próxima do obj5? raios em x 50..76 z 66..82 passo 1: " );
  int np = 0; for (float x = 50; x <= 76; x += 1) for (float z = 66; z <= 82; z += 1) foreach (var h in Physics.RaycastAll(new Vector3(x, 40, z), Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore)) if (h.collider.transform.IsChildOf(pedra.transform)) np++;
  o.AppendLine(" pontos com pedra = " + np);
  // todos os renderers com Concrete026 / Rua_Calcada
  o.AppendLine("== renderers com textura Concrete026 (qualquer material) ==");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var ms = r.sharedMaterials.Where(m => m && (m.name.StartsWith("Rua_Calcada") || m.GetTexturePropertyNames().Any(p => m.GetTexture(p) && m.GetTexture(p).name.Contains("Concrete026")))).ToList();
    if (ms.Count == 0) continue; var b = r.bounds;
    // 25 raios dentro do bounds: o que tem embaixo (ignorando o próprio)
    int sobPedra = 0, tot = 0, so = 0; var sob = new Dictionary<string, int>();
    for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) { var x = Mathf.Lerp(b.min.x, b.max.x, (i + .5f) / 5); var z = Mathf.Lerp(b.min.z, b.max.z, (j + .5f) / 5);
      var hs = Physics.RaycastAll(new Vector3(x, b.max.y + 0.5f, z), Vector3.down, b.size.y + 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToList();
      int k = hs.FindIndex(h => h.collider.gameObject == r.gameObject); if (k < 0) continue; tot++;
      var abaixo = hs.Skip(k + 1).FirstOrDefault(h => h.point.y > hs[k].point.y - 0.6f && h.collider.gameObject != r.gameObject);
      if (abaixo.collider == null) { so++; continue; }
      var n = abaixo.collider.name; sob.TryGetValue(n, out var c); sob[n] = c + 1; if (abaixo.collider.transform.IsChildOf(pedra.transform)) sobPedra++; }
    o.AppendLine(" " + P(r.transform) + " ativo=" + r.gameObject.activeInHierarchy + " mats=" + string.Join(",", ms.Select(m => m.name)) + " b=" + b.min.ToString("F2") + "-" + b.max.ToString("F2") + " raios=" + tot + " SOBRE_PEDRA=" + sobPedra + " únicaSuperf=" + so + " sob:" + string.Join(";", sob.Select(kv => kv.Key + "x" + kv.Value)));
  }
  return o.ToString(); } }

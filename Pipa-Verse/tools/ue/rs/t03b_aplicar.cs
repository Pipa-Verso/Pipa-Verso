using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
// 21/10 T03 (2a tentativa) — corrige o que a remoção dos retângulos deixou:
//  1) Escada_1462/1464/1465 estavam com y=+0,02 (apoiadas nas calçadas apagadas): volta a y=0 -> pé no chão de pedra e topo igual ao patamar.
//  2) Objetos soltos que estavam apoiados nas calçadas apagadas (BMX, skate, varal, folhas): descem exatamente o vão medido por raio.
//  3) Buraco de grama no lugar do calcada_obj5 (calçada da rua, x~58 e x~65, z 73,1-74): preenchido rente com a mesma calçada vizinha (Rua_Calcada), com colisor.
//  4) Malhas e dados órfãos dos retângulos apagados: apaga (substituído = apagado).
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var cena = EditorSceneManager.GetActiveScene(); if (!cena.path.EndsWith("ReeloCity.unity")) return "cena errada: " + cena.path;
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "em Play — abortado";

  // 1) escadas
  foreach (var nm in new[] { "Escada_1462", "Escada_1464", "Escada_1465" }) {
    var g = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Mapa_EscadasBlender/" + nm); if (!g) { o.AppendLine("sem " + nm); continue; }
    var p = g.transform.position; if (Mathf.Abs(p.y - 0.02f) > 0.001f) { o.AppendLine(nm + " y=" + p.y.ToString("F3") + " (não é 0,02, não mexi)"); continue; }
    Undo.RecordObject(g.transform, "T03"); g.transform.position = new Vector3(p.x, 0f, p.z); o.AppendLine(nm + " y 0,020 -> 0,000"); }
  Physics.SyncTransforms();

  // 2) objetos soltos: desce o vão medido (vértices mais baixos -> chão embaixo, ignorando o próprio objeto)
  foreach (var nome in new[] { "Bicicletas/BMX_Preta_mirante", "Bicicletas/BMX_Azul_inicio", "Skates/Skate_BMX_Azul_inicio", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Varal_Vento", "ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Folhas_Secas" }) {
    var g = GameObject.Find(nome); if (!g) { o.AppendLine("sem " + nome); continue; }
    var pts = new List<Vector3>(); float ymin = float.MaxValue;
    foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue; foreach (var v in mf.sharedMesh.vertices) { var w = mf.transform.TransformPoint(v); pts.Add(w); ymin = Mathf.Min(ymin, w.y); } }
    // por peça de apoio: menor vão entre os vértices até 2 cm acima da base de cada peça (rodas, postes, folhas)
    float gap = float.MaxValue, gapMax = 0; int nRaios = 0;
    foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var ws = mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray(); float ym = ws.Min(w => w.y); if (ym > ymin + 0.06f) continue;
      float gp = float.MaxValue; foreach (var w in ws) { if (w.y > ym + 0.005f) continue;
        foreach (var h in Physics.RaycastAll(w + Vector3.up * 0.3f, Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (h.collider.transform.IsChildOf(g.transform)) continue; gp = Mathf.Min(gp, w.y - h.point.y); nRaios++; break; } }
      if (gp < float.MaxValue) { gap = Mathf.Min(gap, gp); gapMax = Mathf.Max(gapMax, gp); } }
    if (gap == float.MaxValue || gap < 0.003f || gap > 0.1f) { o.AppendLine(nome + " vão=" + (gap == float.MaxValue ? "sem chão" : gap.ToString("F3")) + " — não mexi"); continue; }
    Undo.RecordObject(g.transform, "T03"); g.transform.position -= new Vector3(0, gap, 0);
    o.AppendLine(nome + " desceu " + gap.ToString("F3") + " m (vão das peças de apoio antes: " + gap.ToString("F3") + ".." + gapMax.ToString("F3") + ", depois: 0.." + (gapMax - gap).ToString("F3") + ", raios=" + nRaios + ")"); }
  Physics.SyncTransforms();

  // 3) buraco do obj5: grade de 2 cm, pontos com chão < 0,10 m (grama) entre as calçadas a 0,156-0,160
  var viz = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas"); var rv = viz.GetComponent<MeshRenderer>();
  var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada.mat");
  // UV da calçada vizinha: uv = A*(x,z)+c tirado de 3 raios no Preenchimento perto do buraco
  var amostras = new List<(Vector2 xz, Vector2 uv)>();
  foreach (var q in new[] { new Vector2(62f, 73.3f), new Vector2(63.5f, 73.3f), new Vector2(62f, 73.8f), new Vector2(60f, 73.6f) }) {
    if (Physics.Raycast(new Vector3(q.x, 3f, q.y), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) && h.collider.gameObject == viz) amostras.Add((q, h.textureCoord)); }
  Vector2 ux = new Vector2(0.25f, 0), uz = new Vector2(0, 0.25f), u0 = Vector2.zero;
  if (amostras.Count >= 3) { var a = amostras[0]; var b = amostras[1]; var c = amostras[2]; ux = (b.uv - a.uv) / (b.xz.x - a.xz.x); uz = (c.uv - a.uv) / (c.xz.y - a.xz.y); u0 = a.uv - ux * a.xz.x - uz * a.xz.y; }
  o.AppendLine("UV vizinho: amostras=" + amostras.Count + " ux=" + ux.ToString("F4") + " uz=" + uz.ToString("F4"));
  const float S = 0.02f; float X0 = 57.5f, Z0 = 72.9f; int NX = Mathf.RoundToInt((70.5f - X0) / S), NZ = Mathf.RoundToInt((74.2f - Z0) / S);
  var baixo = new bool[NX, NZ]; int nb = 0;
  for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) { var x = X0 + (i + .5f) * S; var z = Z0 + (j + .5f) * S;
    if (Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) && h.point.y < 0.10f && h.collider.name == "Chao_grama_cidade") { baixo[i, j] = true; nb++; } }
  o.AppendLine("buraco obj5: células de 2 cm na grama = " + nb + " (" + (nb * S * S).ToString("F2") + " m²)");
  if (nb > 0) {
    const float Y = 0.155f, ESP = 0.15f, MARGEM = 0.01f; // topo 1 mm abaixo do Preenchimento (0,156), corpo maciço de 15 cm até abaixo da grama
    var vs = new List<Vector3>(); var uvs = new List<Vector2>(); var ts = new List<int>(); int nret = 0;
    void Caixa(float xa, float xb, float za, float zb) { // topo + 4 lados (fundo não aparece)
      Vector3[] c = { new Vector3(xa, Y, za), new Vector3(xb, Y, za), new Vector3(xb, Y, zb), new Vector3(xa, Y, zb), new Vector3(xa, Y - ESP, za), new Vector3(xb, Y - ESP, za), new Vector3(xb, Y - ESP, zb), new Vector3(xa, Y - ESP, zb) };
      int[][] faces = { new[] { 0, 3, 2, 1 }, new[] { 0, 1, 5, 4 }, new[] { 1, 2, 6, 5 }, new[] { 2, 3, 7, 6 }, new[] { 3, 0, 4, 7 } };
      foreach (var f in faces) { int b0 = vs.Count; foreach (var k in f) { vs.Add(c[k]); uvs.Add(u0 + ux * c[k].x + uz * c[k].z); } ts.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 }); } nret++; }
    for (int j = 0; j < NZ; j++) { int i = 0; while (i < NX) { if (!baixo[i, j]) { i++; continue; } int k = i; while (k < NX && baixo[k, j]) k++;
        Caixa(X0 + i * S - MARGEM, X0 + k * S + MARGEM, Z0 + j * S - MARGEM, Z0 + (j + 1) * S + MARGEM); i = k; } }
    var malha = new Mesh { name = "Preenchimento_calcada_obj5" }; malha.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    malha.SetVertices(vs); malha.SetUVs(0, uvs); malha.SetTriangles(ts, 0); malha.RecalculateNormals(); malha.RecalculateTangents(); malha.RecalculateBounds();
    var caminho = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_calcada_obj5.asset";
    AssetDatabase.DeleteAsset(caminho); AssetDatabase.CreateAsset(malha, caminho);
    var velho = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_calcada_obj5"); if (velho) Object.DestroyImmediate(velho);
    var go = new GameObject("Preenchimento_calcada_obj5"); go.transform.SetParent(viz.transform.parent, false); go.layer = viz.layer;
    GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(viz));
    go.AddComponent<MeshFilter>().sharedMesh = malha; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = rv.shadowCastingMode; mr.receiveShadows = rv.receiveShadows;
    go.AddComponent<MeshCollider>().sharedMesh = malha; Undo.RegisterCreatedObjectUndo(go, "T03");
    o.AppendLine("Preenchimento_calcada_obj5: " + nret + " faixas, " + vs.Count + " vértices, topo y=" + Y + ", material " + mat.name);
  }
  Physics.SyncTransforms();
  EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena); o.AppendLine("cena salva=" + ok);

  // 4) órfãos
  var apagar = AssetDatabase.FindAssets("", new[] { "Assets/PipaVerse" }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
    .Where(p => { var n = System.IO.Path.GetFileName(p); return (n.Contains("calcada_obj") || n.Contains("Rampa_LN_Sul_Calcada")) && !AssetDatabase.IsValidFolder(p); }).ToList();
  int ap = 0; foreach (var p in apagar) if (AssetDatabase.DeleteAsset(p)) ap++;
  o.AppendLine("órfãos apagados: " + ap + "/" + apagar.Count);
  var cont = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Mapa_ChaoIrregular.asset"; int sub = 0;
  foreach (var a in AssetDatabase.LoadAllAssetsAtPath(cont)) { if (a is Mesh m && m.name.StartsWith("calcada_obj") && !AssetDatabase.IsMainAsset(m)) { AssetDatabase.RemoveObjectFromAsset(m); Object.DestroyImmediate(m, true); sub++; } }
  AssetDatabase.SaveAssets(); o.AppendLine("sub-malhas calcada_obj* removidas de Vila_Mapa_ChaoIrregular.asset: " + sub);
  return o.ToString(); }}

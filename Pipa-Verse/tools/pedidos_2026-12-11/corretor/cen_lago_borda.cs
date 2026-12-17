// Pedido 11/12 item 15 (CORRETOR, 2ª volta): entre o topo da parede da bacia (Terreno_borda_lago, contorno em y 0) e a beira de dentro do
// Passeio_lago (0,08) sobrava uma faixa da grama da cidade (−0,08), visível como "anel de grama" dentro do lago (ponta leste: 0,3–0,6 m).
// Gerador (o contorno inteiro, não remendo): para cada vértice do contorno mede, para fora (normal do contorno), onde começa o piso do
// passeio (raio de cima: 1º acerto acima de 0 que não é a grama) e faz a borda do lago: piso no material do Passeio_lago a 0,075
// (5 mm abaixo do passeio: some embaixo dele), do contorno até 0,25 m DENTRO do passeio, e a face da borda do contorno de 0,075 até 0.
// Objeto Bairro_Parque/Lago_borda (com colisor = malha). ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);
  public static string Run() {
    var borda = GameObject.Find("ReeloCityBairros/Bairro_Parque/Terreno_borda_lago"); var parque = GameObject.Find("ReeloCityBairros/Bairro_Parque"); var pas = GameObject.Find("ReeloCityBairros/Bairro_Parque/Passeio_lago");
    if (!borda || !parque || !pas) return "faltou objeto"; Physics.SyncTransforms();
    var bm = borda.GetComponent<MeshFilter>().sharedMesh; var bv = bm.vertices.Select(v => borda.transform.TransformPoint(v)).ToList();
    var topo = bv.Where(v => v.y > -0.5f).ToList(); var cen = new Vector2(topo.Average(v => v.x), topo.Average(v => v.z)); float ytopo = topo.Average(v => v.y);
    var ord = topo.Select(v => XZ(v)).OrderBy(p => Mathf.Atan2(p.y - cen.y, p.x - cen.x)).ToList();
    var poli = new List<Vector2>(); foreach (var p in ord) if (poli.Count == 0 || (poli[poli.Count - 1] - p).sqrMagnitude > 1e-4f) poli.Add(p); if ((poli[0] - poli[poli.Count - 1]).sqrMagnitude < 1e-4f) poli.RemoveAt(poli.Count - 1);
    int n = poli.Count; var nor = new Vector2[n]; var larg = new float[n]; float maxGap = 0, somaGap = 0; int semPasseio = 0;
    for (int i = 0; i < n; i++) { var a = poli[(i - 1 + n) % n]; var b = poli[(i + 1) % n]; var tg = (b - a).normalized; var nn = new Vector2(tg.y, -tg.x); if (Vector2.Dot(nn, poli[i] - cen) < 0) nn = -nn; nor[i] = nn;
      float gap = -1; for (float d = 0.02f; d <= 4f; d += 0.02f) { var q = poli[i] + nn * d; if (Physics.Raycast(new Vector3(q.x, 5f, q.y), Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore) && h.point.y > 0.02f && !h.collider.name.Contains("grama")) { gap = d; break; } }
      if (gap < 0) { semPasseio++; gap = 0.5f; } larg[i] = gap + 0.25f; maxGap = Mathf.Max(maxGap, gap); somaGap += gap; }
    string r = $"contorno {n} pontos, topo da parede y {ytopo:F3}; vão até o passeio: máx {maxGap:F2} m, médio {somaGap / n:F2} m; pontos sem passeio em 4 m: {semPasseio}";
    if ("@ARG@" != "APLICAR") return r;
    var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const float Y = 0.075f;
    for (int i = 0; i < n; i++) { var pi = poli[i]; var po = poli[i] + nor[i] * larg[i];
      v.Add(new Vector3(pi.x, Y, pi.y)); v.Add(new Vector3(po.x, Y, po.y)); v.Add(new Vector3(pi.x, ytopo, pi.y)); v.Add(new Vector3(pi.x, Y, pi.y));
      uv.Add(pi / 2f); uv.Add(po / 2f); uv.Add(new Vector2((pi.x + pi.y) / 2f, ytopo / 2f)); uv.Add(new Vector2((pi.x + pi.y) / 2f, Y / 2f)); }
    for (int i = 0; i < n; i++) { int a = i * 4, b = ((i + 1) % n) * 4;
      // piso (normal para cima) e face da borda (normal para dentro do lago)
      var e = new Vector3(v[b].x - v[a].x, 0, v[b].z - v[a].z); var o = new Vector3(v[a + 1].x - v[a].x, 0, v[a + 1].z - v[a].z);
      if (Vector3.Cross(e, o).y > 0) t.AddRange(new[]{ a, b, b + 1, a, b + 1, a + 1 }); else t.AddRange(new[]{ a, a + 1, b + 1, a, b + 1, b });
      if (Vector3.Cross(e, o).y > 0) t.AddRange(new[]{ a + 2, a + 3, b + 3, a + 2, b + 3, b + 2 }); else t.AddRange(new[]{ a + 2, b + 2, b + 3, a + 2, b + 3, a + 3 }); }
    var m = new Mesh { name = "Lago_borda_2026-12-11" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
    int cima = 0; foreach (var nn in m.normals) if (nn.y > 0.9f) cima++;
    const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Lago_borda_2026-12-11.asset"; AssetDatabase.DeleteAsset(A); AssetDatabase.CreateAsset(m, A); AssetDatabase.SaveAssets(); var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A);
    var velho = parque.transform.Find("Lago_borda"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var g = new GameObject("Lago_borda"); g.transform.SetParent(parque.transform, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity; g.layer = pas.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(pas));
    g.AddComponent<MeshFilter>().sharedMesh = mm; g.AddComponent<MeshRenderer>().sharedMaterial = pas.GetComponent<Renderer>().sharedMaterial; g.AddComponent<MeshCollider>().sharedMesh = mm;
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(parque.scene); return r + $"; criado Lago_borda ({v.Count} vértices, {cima} normais para cima, material {pas.GetComponent<Renderer>().sharedMaterial.name})"; } }

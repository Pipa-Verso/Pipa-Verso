// Pedido 11/12 item 9 (CORRETOR, 2ª volta): a 1ª volta fechou os dois buracos da Calcada_quadra_21 com CAIXAS maiores que o buraco (x 274,4–279,1,
// topo 0,145) — entravam 1,6 m na base do prédio (faixa cinza elevada com fenda na porta de enrolar) e cobriam a calçada (mancha clara).
// Agora o preenchimento é exatamente o buraco, lido das arestas de borda da própria Calcada_quadra_21 (c_bordas.cs): x 276,00–278,89,
// z 448,22–464,37 e x 276,00–277,14, z 497,87–509,08; só o piso, a 0,15 (mesma altura), material e UV (mundo/1,5) da calçada. ARG = APLICAR
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script { public static string Run() {
  var g = GameObject.Find("ReeloCityBairros/Bairro_Centro/Calcada_q21_preenche"); if (!g) return "sem objeto"; if ("@ARG@" != "APLICAR") return "ok";
  var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
  void Q(float x0, float x1, float z0, float z1) { int i = v.Count; foreach (var p in new[]{ new Vector3(x0,0.15f,z0), new Vector3(x0,0.15f,z1), new Vector3(x1,0.15f,z1), new Vector3(x1,0.15f,z0) }) { v.Add(p); uv.Add(new Vector2(p.x / 1.5f, p.z / 1.5f)); } t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3}); }
  Q(276.00f, 278.89f, 448.22f, 464.37f); Q(276.00f, 277.14f, 497.87f, 509.08f);
  var m = new Mesh { name = "Calcada_q21_preenche_2026-12-11" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
  const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Calcada_q21_preenche_2026-12-11.asset"; AssetDatabase.DeleteAsset(A); AssetDatabase.CreateAsset(m, A); AssetDatabase.SaveAssets(); var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A);
  g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity; g.transform.localScale = Vector3.one; g.GetComponent<MeshFilter>().sharedMesh = mm; var mc = g.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = mm;
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(g.scene); return "preenchimento = buracos exatos; normal " + m.normals[0] + " material " + g.GetComponent<Renderer>().sharedMaterial.name; } }

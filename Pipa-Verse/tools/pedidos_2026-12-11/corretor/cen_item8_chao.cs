// Pedido 11/12 item 8 (CORRETOR, causa achada no Play): as "abas" escuras tortas na ponta da LN_R1_Q2_4 são as paredes de um BURACO no chão
// desenhado da Laje Nova. O Chao_Nivel_Baixo tem um recorte com a forma da rua (a rua cobre); nas cenas derivadas o chão vira LOD simplificado e o
// recorte se deforma e fica maior que a ponta redonda (chifres), mostrando a grama de baixo (-0,90). O colisor está inteiro (só visual).
// Correção: chão contínuo (LN_piso, UV = mundo/4) debaixo de toda a rua + 2 m, a 0,22 (3 cm abaixo do chão, escondido pela rua e pelo
// chão quando ele existe), sem colisor. Assim nenhum LOD do chão abre buraco. ARG = APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var chao = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Chao_Nivel_Baixo"); var rua = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_LOD0");
  float X0 = 120, Z0 = 248, P = 0.5f; int NX = 96, NZ = 64; var cob = new bool[NX, NZ];
  var R = Script_c_descoberto.Tris(rua, true);
  for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) cob[i, j] = Script_c_descoberto.Dentro(R, X0 + (i + 0.5f) * P, Z0 + (j + 0.5f) * P);
  var dil = new bool[NX, NZ]; int D = 4; for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) if (cob[i, j]) for (int a = -D; a <= D; a++) for (int b = -D; b <= D; b++) { int x = i + a, z = j + b; if (x >= 0 && z >= 0 && x < NX && z < NZ && a * a + b * b <= D * D) dil[x, z] = true; }
  var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const float Y = 0.22f; int q = 0;
  for (int j = 0; j < NZ; j++) { int i = 0; while (i < NX) { if (!dil[i, j]) { i++; continue; } int k = i; while (k < NX && dil[k, j]) k++;
      float xa = X0 + i * P, xb = X0 + k * P, za = Z0 + j * P, zb = za + P; int n = v.Count;
      foreach (var p in new[]{ new Vector3(xa,Y,za), new Vector3(xa,Y,zb), new Vector3(xb,Y,zb), new Vector3(xb,Y,za) }) { v.Add(p); uv.Add(new Vector2(p.x / 4f, p.z / 4f)); }
      t.AddRange(new[]{ n, n+1, n+2, n, n+2, n+3 }); q++; i = k; } }
  if ("@ARG@" != "APLICAR") return $"quads {q}";
  var m = new Mesh { name = "Chao_LN_sob_rua_Q2_4_2026-12-11" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
  const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Chao_LN_sob_rua_Q2_4_2026-12-11.asset"; AssetDatabase.CreateAsset(m, A); AssetDatabase.SaveAssets(); var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A);
  var g = new GameObject("Chao_LN_sob_rua_Q2_4"); g.transform.SetParent(chao.transform.parent, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
  g.layer = chao.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(chao));
  g.AddComponent<MeshFilter>().sharedMesh = mm; g.AddComponent<MeshRenderer>().sharedMaterial = chao.GetComponent<Renderer>().sharedMaterials[0];
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(chao.scene); return $"criado {g.name}, quads {q}, caixa {m.bounds.min:F1}->{m.bounds.max:F1}"; } }

public static class Script_c_descoberto {
  public static List<Vector3[]> Tris(GameObject g, bool soTopo) { var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var l = new List<Vector3[]>();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; if (soTopo && Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y) < 0.3f) continue; l.Add(new[]{a,b,c}); } } return l; }
  public static bool Dentro(List<Vector3[]> l, float x, float z) { foreach (var t in l) { if (x < Mathf.Min(t[0].x,t[1].x,t[2].x) || x > Mathf.Max(t[0].x,t[1].x,t[2].x) || z < Mathf.Min(t[0].z,t[1].z,t[2].z) || z > Mathf.Max(t[0].z,t[1].z,t[2].z)) continue;
      float d1 = (x - t[1].x) * (t[0].z - t[1].z) - (t[0].x - t[1].x) * (z - t[1].z), d2 = (x - t[2].x) * (t[1].z - t[2].z) - (t[1].x - t[2].x) * (z - t[2].z), d3 = (x - t[0].x) * (t[2].z - t[0].z) - (t[2].x - t[0].x) * (z - t[0].z);
      if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) return true; } return false; }
}

// Pedido 11/12 item 8 (CORRETOR, 2ª volta): com a tampa redonda nova da ponta da LN_R1_Q2_4 (cen_item8_tampa.cs, menor que o recorte antigo)
// e sem o Chao_LN_sob_rua_Q2_4, ficaram buracos no Chao_Nivel_Baixo da Laje Nova em volta da ponta: via-se a grama da cidade (−0,84) — as
// "cunhas verde-oliva". Gerador em grade (0,25 m) na área da ponta (x 144–159,5, z 252–274; a leste de 159,5 é a calçada da outra rua):
// célula que não está sob o Chao_Nivel_Baixo nem sob a rua = buraco; enche com piso no material do chão (LN_piso, a 0,247 — 3 mm sob o chão —, UV = mundo/4 como o
// chão) e também as células da rua a até 0,5 m de um buraco (ficam escondidas sob a rua/saia, que desce até 0,20: sem fresta na borda curva).
// Objeto Bairro_LajeNova/Chao_Nivel_Baixo_ponta_Q2_4 com colisor = malha. ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var chao = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Chao_Nivel_Baixo"); var rua = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_LOD0"); if (!chao || !rua) return "faltou objeto";
    const float X0 = 144f, X1 = 159.5f, Z0 = 252f, Z1 = 274f, P = 0.25f, Y = 0.247f;   // 3 mm abaixo do chão: onde a célula pega um pedaço do Chao_Nivel_Baixo, o chão fica por cima (sem z-fighting)
    var C = Script2.Tris(chao, false).Where(t => t.Max(q => q.x) > X0 - 5 && t.Min(q => q.x) < X1 + 5 && t.Max(q => q.z) > Z0 - 5 && t.Min(q => q.z) < Z1 + 5).ToList(); var R = Script2.Tris(rua, true);
    int nx = Mathf.RoundToInt((X1 - X0) / P), nz = Mathf.RoundToInt((Z1 - Z0) / P); var tipo = new int[nx, nz]; // 0 chão, 1 rua, 2 buraco
    for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { float x = X0 + (i + 0.5f) * P, z = Z0 + (k + 0.5f) * P; tipo[i, k] = Script2.Dentro(C, x, z) ? 0 : Script2.Dentro(R, x, z) ? 1 : 2; }
    var encher = new bool[nx, nz]; int nb = 0, nr = 0;
    for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { if (tipo[i, k] == 2) { encher[i, k] = true; nb++; continue; } if (tipo[i, k] != 1) continue;
      bool perto = false; for (int di = -2; di <= 2 && !perto; di++) for (int dk = -2; dk <= 2; dk++) { int a = i + di, b = k + dk; if (a >= 0 && b >= 0 && a < nx && b < nz && tipo[a, b] == 2) { perto = true; break; } } if (perto) { encher[i, k] = true; nr++; } }
    string r = $"buracos {nb} células ({nb * P * P:F2} m²), células da rua junto da borda {nr}";
    if ("@ARG@" != "APLICAR") return r;
    var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var idx = new Dictionary<long, int>();
    int V(int i, int k) { long key = (long)i * 100000 + k; if (idx.TryGetValue(key, out var n)) return n; var p = new Vector3(X0 + i * P, Y, Z0 + k * P); v.Add(p); uv.Add(new Vector2(p.x / 4f, p.z / 4f)); idx[key] = v.Count - 1; return v.Count - 1; }
    for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) if (encher[i, k]) { int a = V(i, k), b = V(i, k + 1), c = V(i + 1, k + 1), d = V(i + 1, k); t.AddRange(new[]{ a, b, c, a, c, d }); }
    var m = new Mesh { name = "Chao_Nivel_Baixo_ponta_Q2_4_2026-12-11" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
    const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Chao_Nivel_Baixo_ponta_Q2_4_2026-12-11.asset"; AssetDatabase.DeleteAsset(A); AssetDatabase.CreateAsset(m, A); AssetDatabase.SaveAssets(); var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A);
    var velho = chao.transform.parent.Find("Chao_Nivel_Baixo_ponta_Q2_4"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var g = new GameObject("Chao_Nivel_Baixo_ponta_Q2_4"); g.transform.SetParent(chao.transform.parent, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity; g.layer = chao.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(chao));
    g.AddComponent<MeshFilter>().sharedMesh = mm; g.AddComponent<MeshRenderer>().sharedMaterial = chao.GetComponent<Renderer>().sharedMaterials[0]; g.AddComponent<MeshCollider>().sharedMesh = mm;
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(chao.scene); return r + $"; criado ({v.Count} vértices, normal {m.normals[0]}, material {chao.GetComponent<Renderer>().sharedMaterials[0].name})"; } }

public static class Script2 {
  public static List<Vector3[]> Tris(GameObject g, bool soTopo) { var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var l = new List<Vector3[]>();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; if (soTopo && Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y) < 0.3f) continue; l.Add(new[]{a,b,c}); } } return l; }
  public static bool Dentro(List<Vector3[]> l, float x, float z) { foreach (var t in l) { if (x < Mathf.Min(t[0].x,t[1].x,t[2].x) || x > Mathf.Max(t[0].x,t[1].x,t[2].x) || z < Mathf.Min(t[0].z,t[1].z,t[2].z) || z > Mathf.Max(t[0].z,t[1].z,t[2].z)) continue;
      float d1 = (x - t[1].x) * (t[0].z - t[1].z) - (t[0].x - t[1].x) * (z - t[1].z), d2 = (x - t[2].x) * (t[1].z - t[2].z) - (t[1].x - t[2].x) * (z - t[2].z), d3 = (x - t[0].x) * (t[2].z - t[0].z) - (t[2].x - t[0].x) * (z - t[0].z);
      if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) return true; } return false; }
}

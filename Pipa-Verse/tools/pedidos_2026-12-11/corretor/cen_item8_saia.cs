// Pedido 11/12 item 8 (CORRETOR, 2ª passada): na ponta da LN_R1_Q2_4 a "saia" de concreto (R1_Concreto_aparente) que desce da borda da calçada
// até o chão ficou com o pé a 0,30–0,38 m (subiu junto com a rua na correção do sub-corretor), acima do chão vizinho (Chao_Nivel_Baixo 0,25):
// a saia flutua e a borda aparece torta/dobrada. Regra única (igual ao platô, onde o pé está a 0,20, enterrado): todo vértice de PÉ da saia
// (há outro vértice da saia no mesmo ponto xz, 2 cm, mais alto 4 cm ou mais) vai a y = 0,20 se estiver acima disso. LOD0/1/2. ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { bool ap = "@ARG@" == "APLICAR"; string r = ""; string dir = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/";
  for (int L = 0; L < 3; L++) { var go = GameObject.Find($"ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_LOD{L}"); var W = go.transform.localToWorldMatrix; var I = W.inverse;
    var m = go.GetComponent<MeshFilter>().sharedMesh; string path = AssetDatabase.GetAssetPath(m); var mats = go.GetComponent<Renderer>().sharedMaterials; int sC = System.Array.FindIndex(mats, x => x && x.name.StartsWith("R1_Concreto"));
    var v = m.vertices; var w = v.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var idx = m.GetIndices(sC).Distinct().ToList();
    var top = new Dictionary<Vector2Int, float>(); foreach (var i in idx) { var k = new Vector2Int(Mathf.RoundToInt(w[i].x * 50), Mathf.RoundToInt(w[i].z * 50)); top[k] = top.TryGetValue(k, out var t) ? Mathf.Max(t, w[i].y) : w[i].y; }
    int n = 0; float maxAntes = -9;
    foreach (var i in idx) { var k = new Vector2Int(Mathf.RoundToInt(w[i].x * 50), Mathf.RoundToInt(w[i].z * 50)); if (top[k] - w[i].y >= 0.04f && w[i].y > 0.205f) { n++; maxAntes = Mathf.Max(maxAntes, w[i].y); var q = w[i]; q.y = 0.20f; v[i] = I.MultiplyPoint3x4(q); } }
    r += $"LOD{L} {path} sub{sC} pés movidos {n} (pé mais alto antes {maxAntes:F2}); ";
    if (ap && n > 0) { m.vertices = v; m.RecalculateBounds(); EditorUtility.SetDirty(m); } }
  if (ap) AssetDatabase.SaveAssets(); return r; } }

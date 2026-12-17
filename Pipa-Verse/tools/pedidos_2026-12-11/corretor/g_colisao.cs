// Pedido 11/12 item 9 (guia nova): LEI 02/12 "colisão de chão = malha do visual". Regera SÓ a colisão da MalhaViaria/Calcadas
// (ColisaoO12J/3e7fff5e…_8588303597469763606, origem de face dupla) com os triângulos do visual ATUAL + o verso — a mesma rotina
// Regerar(dupla) do tools/ue/rs/i03_chao_col.cs. As quadras 20/21/25, o preenche e o Asfalto usam a própria malha no colisor.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var go = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var mc = go.GetComponent<MeshCollider>(); var vis = go.GetComponent<MeshFilter>().sharedMesh; var dest = mc.sharedMesh;
  var p = AssetDatabase.GetAssetPath(dest); if (!p.StartsWith("Assets/PipaVerse/Otimizado/ColisaoO12J/3e7fff5e48bd43d4d8df215aca29ca7f_8588303597469763606")) return "colisor inesperado: " + p;
  int antes = (int)Enumerable.Range(0, dest.subMeshCount).Sum(s => (long)dest.GetIndexCount(s)) / 3;
  var V = vis.vertices; var T = new List<int>(); for (int s = 0; s < vis.subMeshCount; s++) T.AddRange(vis.GetTriangles(s));
  int n = T.Count; for (int k = 0; k + 2 < n; k += 3) { T.Add(T[k]); T.Add(T[k + 2]); T.Add(T[k + 1]); }
  var m = new Mesh { name = dest.name, indexFormat = V.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
  m.SetVertices(V); m.SetTriangles(T, 0); m.RecalculateBounds(); EditorUtility.CopySerialized(m, dest); Object.DestroyImmediate(m);
  var so = new SerializedObject(dest); var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
  EditorUtility.SetDirty(dest); AssetDatabase.SaveAssets(); mc.sharedMesh = null; mc.sharedMesh = dest;
  return $"colisão da Calcadas regerada: {antes} → {T.Count / 3} tri (visual {n / 3} × 2) em {p}"; } }

// T1: desfaz a 2ª subida das frestas (raio 1,5 m) só nos triângulos de ASFALTO — asfalto não pode subir à altura da calçada.
// Altura de volta = a da malha da 1ª passada (Preenchimento_frestas_T1s.asset), casando vértice por x,z. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var fr = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas"); var mf = fr.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var mr = fr.GetComponent<MeshRenderer>();
  var ant = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_frestas_T1s.asset"); if (!ant) return "sem T1s";
  long Q(Vector3 p) => ((long)Mathf.RoundToInt(p.x * 400) + 4000000) * 10000000L + ((long)Mathf.RoundToInt(p.z * 400) + 4000000);
  var yAnt = new Dictionary<long, float>(); foreach (var v in ant.vertices) { var k = Q(v); if (!yAnt.TryGetValue(k, out var y) || v.y > y) yAnt[k] = v.y; }
  var V = m.vertices; int n = 0, nAsf = 0; var mexer = new HashSet<int>();
  for (int s = 0; s < m.subMeshCount; s++) { var mat = mr.sharedMaterials[s]; if (!mat || !mat.name.StartsWith("Rua_Asfalto")) continue; foreach (var i in m.GetTriangles(s)) mexer.Add(i); }
  foreach (var i in mexer) { nAsf++; if (yAnt.TryGetValue(Q(V[i]), out var y) && V[i].y > y + 0.003f) { V[i].y = y; n++; } }
  if (n == 0) return "nada a desfazer";
  var nm = Object.Instantiate(m); nm.name = "Preenchimento_frestas_T1s3"; nm.vertices = V; nm.RecalculateBounds();
  string p0 = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_frestas_T1s3.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p0)) AssetDatabase.DeleteAsset(p0); AssetDatabase.CreateAsset(nm, p0);
  mf.sharedMesh = nm; var mc = fr.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nm; EditorUtility.SetDirty(fr); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(fr.scene);
  return $"vértices de asfalto {nAsf}, devolvidos à altura anterior {n}, salva=" + EditorSceneManager.SaveScene(fr.scene); } }

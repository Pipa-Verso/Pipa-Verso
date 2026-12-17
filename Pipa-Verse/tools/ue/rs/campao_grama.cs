// [07/10/2026] Campão (Praça do Vento): o gramado nascia de dentro do piso da praça (vértices abaixo e acima do piso) e a linha
// onde cruzam piscava. Volta à altura original e cada vértice do gramado sobre o piso fica no mínimo 2,5 cm acima dele.
using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var arq = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/zfight_desfazer.json"; var D = JObject.Parse(System.IO.File.ReadAllText(arq));
  const string cam = "ReeloCityBairros/Bairro_Praca/Campao_grama_terra"; var t = GameObject.Find(cam).transform;
  float dy = (float?)D[cam] ?? 0f; t.position -= Vector3.up * dy; D.Remove(cam); System.IO.File.WriteAllText(arq, D.ToString()); Physics.SyncTransforms();
  var piso = GameObject.Find("ReeloCityBairros/Bairro_Praca/Praca_piso").GetComponent<Collider>();
  var mf = t.GetComponent<MeshFilter>(); var m = Object.Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name.Replace("_grama", "_grama") + "_sobre_piso";
  var V = m.vertices; var M = t.localToWorldMatrix; var Mi = t.worldToLocalMatrix; int sub = 0;
  for (int i = 0; i < V.Length; i++) { var w = M.MultiplyPoint3x4(V[i]);
    if (piso.Raycast(new Ray(new Vector3(w.x, w.y + 3f, w.z), Vector3.down), out var h, 6f) && w.y < h.point.y + 0.025f) { w.y = h.point.y + 0.025f; V[i] = Mi.MultiplyPoint3x4(w); sub++; } }
  m.vertices = V; m.RecalculateNormals(); m.RecalculateBounds();
  var p = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + m.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p)) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p);
  mf.sharedMesh = m; var mc = t.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m;
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
  return $"altura original de volta ({-dy:+0.000;-0.000}); vértices levantados para 2,5 cm acima do piso: {sub} de {V.Length}";
} }

// [07/10/2026] Escadaria_Leste (Laje Nova): a placa de base, virada para cima, fica na cota do chão (0,25) = z-fighting. Saem os
// triângulos dela que estão a < 1 cm do chão (o chão aparece no lugar, igual). Degraus não mudam.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var mf = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).First(m => m.name == "Escadaria_Leste");
  var chao = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).First(c => c.name == "Chao_Nivel_Baixo");
  var m = mf.sharedMesh; var V = m.vertices; var M = mf.transform.localToWorldMatrix; int tir = 0; var nova = Object.Instantiate(m); nova.name = m.name + "_base";
  for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); var nt = new List<int>();
    for (int k = 0; k < T.Length; k += 3) { Vector3 a = M.MultiplyPoint3x4(V[T[k]]), b = M.MultiplyPoint3x4(V[T[k + 1]]), c = M.MultiplyPoint3x4(V[T[k + 2]]); var n = Vector3.Cross(b - a, c - a).normalized; var q = (a + b + c) / 3f;
      bool fora = n.y > 0.9f && Mathf.Max(a.y, b.y, c.y) < 0.27f && chao.Raycast(new Ray(q + Vector3.up * 0.5f, Vector3.down), out var h, 1f) && Mathf.Abs(h.point.y - q.y) < 0.04f;
      if (fora) { tir++; continue; } nt.Add(T[k]); nt.Add(T[k + 1]); nt.Add(T[k + 2]); }
    nova.SetTriangles(nt, s); }
  var arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + nova.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nova, arq);
  mf.sharedMesh = nova; var mc = mf.GetComponent<MeshCollider>(); if (mc && mc.sharedMesh == m) mc.sharedMesh = nova;
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mf.gameObject.scene); return $"Escadaria_Leste: {tir} triângulos da base tirados";
} }

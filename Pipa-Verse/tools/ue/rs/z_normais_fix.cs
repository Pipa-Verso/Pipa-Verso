// 05/11/2026 agente Z — corrige "placa preta" dos Z_Rodape: separa os vértices por triângulo (cada face com a SUA normal; o verso
// do rodapé de dois lados não anula mais a frente) e tira triângulos de área zero. Uso: Z_casas/normais_modo.txt = testar | aplicar.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "em Play";
  string modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Z_casas/normais_modo.txt").Trim();
  int nm = 0, tri = 0, tirados = 0;
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.name == "Z_Rodape")) {
    var m = mf.sharedMesh; var v = m.vertices; var uv = m.uv; var pos = new List<Vector3>(); var uvs = new List<Vector2>(); var nor = new List<Vector3>(); var subs = new List<List<int>>();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var l = new List<int>();
      for (int k = 0; k + 2 < t.Length; k += 3) { var a = v[t[k]]; var b = v[t[k + 1]]; var c = v[t[k + 2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f) { tirados++; continue; } n.Normalize();
        for (int j = 0; j < 3; j++) { l.Add(pos.Count); pos.Add(v[t[k + j]]); uvs.Add(uv.Length == v.Length ? uv[t[k + j]] : Vector2.zero); nor.Add(n); } tri++; }
      subs.Add(l); }
    var nmesh = new Mesh { name = m.name }; nmesh.SetVertices(pos); nmesh.SetUVs(0, uvs); nmesh.SetNormals(nor); nmesh.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) nmesh.SetTriangles(subs[s], s);
    nmesh.RecalculateTangents(); nmesh.RecalculateBounds(); mf.sharedMesh = nmesh; nm++; }
  string fim = ""; if (modo == "aplicar") { var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c); fim = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c) ? " CENA SALVA" : " ERRO"; }
  return $"modo={modo} malhas={nm} triangulos={tri} degenerados_tirados={tirados}{fim}"; } }

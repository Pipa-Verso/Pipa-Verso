// [19/10/2026] Calçada quebrada da Laje Nova (Eduardo): Bairro_LajeNova/Calcadas (calçada antiga do bairro) ficava no MESMO lugar e altura
// das calçadas novas da MalhaViaria (Calcada_LN_Rua_Alta/Media) -> z-fight. Tira da malha antiga só os triângulos que ficam sobre a
// malha nova (< 6 cm), grava a sobra num asset novo (Cenario/ReeloCity/MalhaViaria/LN_Calcadas_sobra.asset), apaga a malha antiga do objeto. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var cid = GameObject.Find("ReeloCityBairros").transform; var raiz = cid.Find("MalhaViaria");
  var tris = new List<(Vector3 a, Vector3 b, Vector3 c, string n)>(); var grade = new Dictionary<(int, int), List<int>>();
  foreach (Transform t in raiz) { var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); if (!mf || !mr) continue; var m = mf.sharedMesh; var V = m.vertices;
    for (int s = 0; s < m.subMeshCount - 1; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = t.TransformPoint(V[tr[i]]); var b = t.TransformPoint(V[tr[i + 1]]); var c = t.TransformPoint(V[tr[i + 2]]);
      if (a.x < -200 || a.x > 180 || a.z < 190 || a.z > 460) continue; int id = tris.Count; tris.Add((a, b, c, t.name));
      for (int gx = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / 4); gx <= Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / 4); gx++) for (int gz = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / 4); gz <= Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / 4); gz++) { if (!grade.TryGetValue((gx, gz), out var l)) grade[(gx, gz)] = l = new List<int>(); l.Add(id); } } } }
  float? Altura(Vector3 p, out string n) { n = null; if (!grade.TryGetValue((Mathf.FloorToInt(p.x / 4), Mathf.FloorToInt(p.z / 4)), out var l)) return null;
    foreach (var i in l) { var (a, b, c, nm) = tris[i]; var v0 = new Vector2(b.x - a.x, b.z - a.z); var v1 = new Vector2(c.x - a.x, c.z - a.z); var v2 = new Vector2(p.x - a.x, p.z - a.z); float den = v0.x * v1.y - v1.x * v0.y; if (Mathf.Abs(den) < 1e-6f) continue;
      float u = (v2.x * v1.y - v1.x * v2.y) / den, w = (v0.x * v2.y - v2.x * v0.y) / den; if (u < 0 || w < 0 || u + w > 1) continue; n = nm; return a.y + u * (b.y - a.y) + w * (c.y - a.y); } return null; }
  if (EditorApplication.isPlaying) return "em Play";
  var go = cid.Find("Bairro_LajeNova/Calcadas"); var mf2 = go.GetComponent<MeshFilter>(); var mr2 = go.GetComponent<MeshRenderer>(); var mv = mf2.sharedMesh;
  var Vv = mv.vertices; var UVv = mv.uv; var subs = new List<List<int>>(); int tirados = 0, ficam = 0;
  for (int s = 0; s < mv.subMeshCount; s++) { var tr = mv.GetTriangles(s); var l = new List<int>();
    for (int i = 0; i < tr.Length; i += 3) { var a = go.TransformPoint(Vv[tr[i]]); var b = go.TransformPoint(Vv[tr[i + 1]]); var c = go.TransformPoint(Vv[tr[i + 2]]); var p = (a + b + c) / 3f;
      var nrm = Vector3.Cross(b - a, c - a).normalized; var h = Altura(p, out var nm);
      bool dup = h != null && (Mathf.Abs(nrm.y) >= 0.9f ? Mathf.Abs(p.y - h.Value) < 0.06f : p.y < h.Value + 0.3f && p.y > h.Value - 0.5f);
      if (dup) { tirados++; continue; } ficam++; l.Add(tr[i]); l.Add(tr[i + 1]); l.Add(tr[i + 2]); }
    subs.Add(l); }
  var nova = new Mesh { name = "LN_Calcadas_sobra", indexFormat = mv.indexFormat }; nova.SetVertices(Vv); if (UVv != null && UVv.Length == Vv.Length) nova.SetUVs(0, UVv); nova.subMeshCount = subs.Count;
  for (int s = 0; s < subs.Count; s++) nova.SetTriangles(subs[s], s, false); nova.RecalculateNormals(); nova.RecalculateBounds(); nova.RecalculateTangents();
  string caminho = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_Calcadas_sobra.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(caminho)) AssetDatabase.DeleteAsset(caminho); AssetDatabase.CreateAsset(nova, caminho);
  string antiga = AssetDatabase.GetAssetPath(mv);
  mf2.sharedMesh = nova; var mc = go.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nova; EditorUtility.SetDirty(go);
  AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(go.gameObject.scene);
  return $"tirados {tirados}, ficam {ficam}; malha antiga era {mv.name} em [{antiga}]; salva=" + EditorSceneManager.SaveScene(go.gameObject.scene);
} }

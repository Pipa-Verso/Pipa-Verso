// [07/10/2026] Preenchimento das frestas (preencher_frestas.py → frestas.bin): uma submalha por material vizinho (lista guardada
// pelo auditar_frestas.cs no AppDomain), MeshCollider. Raiz ReeloCityBairros/MalhaViaria/Preenchimento_frestas.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var mats = System.AppDomain.CurrentDomain.GetData("frestas_mats") as List<Material>; if (mats == null) return "ERRO: rode auditar_frestas.cs antes";
  var raiz = GameObject.Find("ReeloCityBairros/MalhaViaria").transform; var velho = raiz.Find("Preenchimento_frestas"); if (velho) Object.DestroyImmediate(velho.gameObject);
  int nv, nt; Vector3[] V; var porMat = new SortedDictionary<int, List<int>>();
  using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/frestas.bin"))) {
    nv = br.ReadInt32(); nt = br.ReadInt32(); V = new Vector3[nv]; for (int i = 0; i < nv; i++) V[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
    for (int i = 0; i < nt; i++) { int a = br.ReadInt32(), b = br.ReadInt32(), c = br.ReadInt32(), m = br.ReadInt32(); if (m < 0 || m >= mats.Count) m = -1;
      if (!porMat.TryGetValue(m, out var l)) porMat[m] = l = new List<int>(); l.Add(a); l.Add(b); l.Add(c); } }
  var calcada = raiz.Find("Calcadas").GetComponent<MeshRenderer>().sharedMaterials[0];
  var m_ = new Mesh { name = "Preenchimento_frestas", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m_.vertices = V; m_.subMeshCount = porMat.Count;
  var asf = raiz.Find("Asfalto").GetComponent<MeshRenderer>().sharedMaterials[0];
  Material Mat(int k) { if (k < 0) return calcada; var n = mats[k].name.ToLower(); return n.Contains("faixa") || n.Contains("sinaliz") ? asf : mats[k]; }   // pintura de faixa não se estende
  var ms = new List<Material>(); int s = 0; foreach (var kv in porMat) { m_.SetTriangles(kv.Value, s++); ms.Add(Mat(kv.Key)); }
  var uv = new Vector2[nv]; for (int i = 0; i < nv; i++) uv[i] = new Vector2(V[i].x / 2f, V[i].z / 2f); m_.uv = uv; m_.RecalculateNormals(); m_.RecalculateTangents(); m_.RecalculateBounds();
  var arq = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_frestas.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(m_, arq);
  var go = new GameObject("Preenchimento_frestas"); go.transform.SetParent(raiz, false); go.AddComponent<MeshFilter>().sharedMesh = m_;
  go.AddComponent<MeshRenderer>().sharedMaterials = ms.ToArray(); go.AddComponent<MeshCollider>().sharedMesh = m_;
  GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(go.scene);
  return $"frestas preenchidas: {nt} triângulos, materiais: " + string.Join(", ", porMat.Select(kv => (kv.Key >= 0 ? mats[kv.Key].name : "calçada") + "=" + kv.Value.Count / 3));
} }

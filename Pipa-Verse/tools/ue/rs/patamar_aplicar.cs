// [07/10/2026] Corte da Rampa Direita no Patamar_Medio — passo 3: malha cortada (corte_rampa.py → patamar_cortado.bin) no
// Patamar_Medio (render + collider). Asset novo ao lado do recortado (o anterior fica). ATENÇÃO: recorte_desfazer/aplicar
// devolvem a malha sem o corte — depois deles, rodar patamar_dump.cs → corte_rampa.py → patamar_aplicar.cs de novo.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var t = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_LajeNova"); var pm = t.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Patamar_Medio");
  var W = pm.transform.worldToLocalMatrix; int nv, ns; Vector3[] V; Vector2[] UV; int[][] T;
  using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/patamar_cortado.bin"))) {
    nv = br.ReadInt32(); ns = br.ReadInt32(); V = new Vector3[nv]; UV = new Vector2[nv];
    for (int i = 0; i < nv; i++) { V[i] = W.MultiplyPoint3x4(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle())); UV[i] = new Vector2(br.ReadSingle(), br.ReadSingle()); }
    T = new int[ns][]; for (int s = 0; s < ns; s++) { int n = br.ReadInt32(); T[s] = new int[n]; for (int k = 0; k < n; k++) T[s][k] = br.ReadInt32(); } }
  var antes = AssetDatabase.GetAssetPath(pm.sharedMesh);
  var m = new Mesh { name = "Bairro_LajeNova_Patamar_Medio_corte", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.vertices = V; m.uv = UV; m.subMeshCount = ns;
  for (int s = 0; s < ns; s++) m.SetTriangles(T[s], s);
  m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
  var arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_LajeNova_Patamar_Medio_corte.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(m, arq);
  pm.sharedMesh = m; var mc = pm.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m;
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(pm.gameObject.scene);
  return $"Patamar_Medio: {antes} → {arq} (v{nv}, tris {T.Sum(x => x.Length) / 3})";
} }

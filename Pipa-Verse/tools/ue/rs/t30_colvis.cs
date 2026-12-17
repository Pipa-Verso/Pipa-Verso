// 29/10 T30: colisor do piso do Predio_93 (Object_632) e do Object_3 do B263 não batiam com a malha visível (colisor com outra malha).
// Passa a usar a malha VISÍVEL da própria peça, com face dupla. Cópia: cena em tools/agentes_29-10/predios/antes. Termina com SaveScene.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Collections.Generic;
public static class Script {
  static Mesh Dupla(Mesh s) { var m = new Mesh(); m.name = s.name + "_T30vis_dupla"; Vector3[] v; int[] t;
    if (s.isReadable) { v = s.vertices; t = s.triangles; } else { using (var arr = Mesh.AcquireReadOnlyMeshData(s)) { var d = arr[0]; var nv = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(nv); v = nv.ToArray(); nv.Dispose();
      var l = new List<int>(); for (int k = 0; k < d.subMeshCount; k++) { var sm = d.GetSubMesh(k); if (sm.topology != MeshTopology.Triangles) continue; var ix = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ix, k); l.AddRange(ix); ix.Dispose(); } t = l.ToArray(); } }
    if (v.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; var r = new int[t.Length * 2]; System.Array.Copy(t, r, t.Length);
    for (int i = 0; i < t.Length; i += 3) { r[t.Length + i] = t[i]; r[t.Length + i + 1] = t[i + 2]; r[t.Length + i + 2] = t[i + 1]; } m.vertices = v; m.triangles = r; m.RecalculateBounds(); return m; }
  public static string Run() { if (EditorApplication.isPlaying) return "ERRO play"; var log = ""; var novas = new List<Mesh>();
    foreach (var p in new[] { "ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_93_mega_moduler_apartment_building/Sketchfab_model/root/GLTF_SceneRootNode/Floor_400x407_314/Object_632",
                              "ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_B263_modern_apartment_3d_model/Sketchfab_model/tripo_convert_76fc811c-a336-4f38-9a49-d9f844504a95.obj.cleaner.materialmerger.gles/Object_3" }) {
      var go = GameObject.Find(p); if (!go) { log += "NAO " + p + "; "; continue; } var mf = go.GetComponent<MeshFilter>(); var mc = go.GetComponent<MeshCollider>();
      log += $"{go.name}: colisor={(mc && mc.sharedMesh ? mc.sharedMesh.name + " tri " + mc.sharedMesh.triangles.Length / 3 : "-")} visual={mf.sharedMesh.name} tri {mf.sharedMesh.triangles.Length / 3}; ";
      var d = Dupla(mf.sharedMesh); novas.Add(d); if (!mc) mc = Undo.AddComponent<MeshCollider>(go); Undo.RecordObject(mc, "t30"); mc.convex = false; mc.sharedMesh = d; }
    var cam = "Assets/PipaVerse/Cenario/Colisao_T30/colisao_face_dupla_t30_vis.asset"; AssetDatabase.CreateAsset(novas[0], cam); for (int k = 1; k < novas.Count; k++) AssetDatabase.AddObjectToAsset(novas[k], cam); AssetDatabase.SaveAssets();
    var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); return log + " SALVO"; } }

using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "ABORTADO: em Play";
  var g = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G124_Paredes_fada75"); if (!g) return "nao achei";
  var mf = g.GetComponent<MeshFilter>(); var src = mf.sharedMesh; if (src.name != "Casa_G124_Paredes_fada75_cortada") return "mesh inesperado: "+src.name;
  var M = g.transform.localToWorldMatrix; var v = src.vertices; var t = src.triangles; var nt = new List<int>(); int rem=0;
  for (int i=0;i<t.Length;i+=3){ var a=M.MultiplyPoint3x4(v[t[i]]);var b=M.MultiplyPoint3x4(v[t[i+1]]);var c=M.MultiplyPoint3x4(v[t[i+2]]); var n=Vector3.Cross(b-a,c-a).normalized;
    // tampa de baixo (y=0, normal para baixo): fica coplanar ao piso da barbearia -> z-fighting
    if (n.y < -0.99f && Mathf.Abs(a.y)<0.001f && Mathf.Abs(b.y)<0.001f && Mathf.Abs(c.y)<0.001f) { rem++; continue; }
    nt.Add(t[i]); nt.Add(t[i+1]); nt.Add(t[i+2]); }
  if (rem != 2) return "esperava 2 tris de fundo, achei "+rem;
  var m = Object.Instantiate(src); m.name = "Casa_G124_Paredes_fada75_cortada_semFundo"; m.SetTriangles(nt, 0); m.RecalculateBounds();
  var path = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Casa_G124_Paredes_fada75_cortada_semFundo.asset";
  AssetDatabase.CreateAsset(m, path); AssetDatabase.SaveAssets();
  var novo = AssetDatabase.LoadAssetAtPath<Mesh>(path);
  Undo.RecordObject(mf, "t20"); mf.sharedMesh = novo; EditorUtility.SetDirty(mf);
  var mc = g.GetComponent<MeshCollider>();
  EditorSceneManager.MarkSceneDirty(g.scene); bool ok = EditorSceneManager.SaveScene(g.scene);
  return $"removidos {rem} tris; render={mf.sharedMesh.name} tris={mf.sharedMesh.triangles.Length/3}; collider={(mc&&mc.sharedMesh?mc.sharedMesh.name:"-")} (inalterado); salvo={ok}";
}}

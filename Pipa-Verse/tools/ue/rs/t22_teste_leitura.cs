using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  int n=0, nr=0, mf=0, sk=0; string err="";
  var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
  foreach (var r in roots) { mf += r.GetComponentsInChildren<MeshFilter>(true).Length; sk += r.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length; }
  var fbx = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Environment/Shops/BarbeariaDaQuebrada/Models/SM_Shop_BarbeariaDaQuebrada.fbx").OfType<Mesh>().First();
  try { var v = fbx.vertices; n = v.Length; } catch (System.Exception e) { err = e.Message; }
  return $"scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().path} mf={mf} sk={sk} readable={fbx.isReadable} v={n} err={err} prefabs={AssetDatabase.FindAssets("t:Prefab").Length} meshes={AssetDatabase.FindAssets("t:Mesh").Length} models={AssetDatabase.FindAssets("t:Model").Length}";
}}

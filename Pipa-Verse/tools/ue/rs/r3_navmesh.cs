// R3 20/10: refaz o NavMesh da Vila (NavMeshSurface "Navegacao") com as frentes de pedra novas, MANTENDO os parâmetros atuais da surface.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run(){
  if(EditorApplication.isPlaying) return "ERRO Play"; var t0=System.Diagnostics.Stopwatch.StartNew();
  var go=GameObject.Find("Navegacao"); if(!go) return "sem Navegacao"; var surf=go.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
  var velho=surf.navMeshData; string caminho=velho?AssetDatabase.GetAssetPath(velho):""; var antesTri=UnityEngine.AI.NavMesh.CalculateTriangulation().indices.Length/3;
  int camada=LayerMask.NameToLayer("Default"); bool cobre=((int)surf.layerMask & (1<<0))!=0;
  var mor=GameObject.Find("Moradores"); if(mor) mor.SetActive(false); Physics.SyncTransforms();
  try{ surf.BuildNavMesh(); } finally { if(mor) mor.SetActive(true); }
  if(string.IsNullOrEmpty(caminho)) caminho="Assets/PipaVerse/Cenas/NavMesh_ReeloCity_Novo.asset";
  if(AssetDatabase.LoadAssetAtPath<Object>(caminho)) AssetDatabase.DeleteAsset(caminho); AssetDatabase.CreateAsset(surf.navMeshData,caminho);
  var tri=UnityEngine.AI.NavMesh.CalculateTriangulation(); EditorUtility.SetDirty(surf); EditorSceneManager.MarkSceneDirty(go.scene); EditorSceneManager.SaveScene(go.scene);
  // confere: ponto em frente à G125 e em cima de uma floreira
  UnityEngine.AI.NavMeshHit h; bool calc=UnityEngine.AI.NavMesh.SamplePosition(new Vector3(-22f,0.2f,56.5f),out h,0.6f,-1); bool flor=UnityEngine.AI.NavMesh.SamplePosition(new Vector3(-24.7f,0.98f,54.85f),out var h2,0.15f,-1);
  return $"navmesh refeito em {t0.Elapsed.TotalSeconds:F0}s: {antesTri} -> {tri.indices.Length/3} tris; asset {caminho}; volume centro={surf.center} tam={surf.size} geometria={surf.useGeometry} camada Default na máscara={cobre}; calçada G125 navegável={calc}; topo de floreira navegável={flor}";
} }

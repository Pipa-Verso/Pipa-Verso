using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var all = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  return $"dupla={all.Count(m => m.sharedMesh && m.sharedMesh.name.EndsWith("_T14dupla"))} virada={all.Count(m => m.sharedMesh && m.sharedMesh.name.EndsWith("_T14virada"))} convex_restantes_lista={all.Count(m=>m.convex)} cena_suja={UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty}";
}}

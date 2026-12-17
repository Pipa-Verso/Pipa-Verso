// T09 só leitura: objetos raiz e candidatos a jogador/bike/NPC
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var r in SceneManager.GetActiveScene().GetRootGameObjects()) sb.Append(r.name + (r.activeSelf?"":"(off)") + " | ");
  sb.AppendLine();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    if ((t.name.Contains("Digo") || t.name.Contains("Jogador") || t.name.StartsWith("BMX") || t.name.Contains("Bike")) && t.parent && t.parent.parent == null) sb.AppendLine(AnimationUtility.CalculateTransformPath(t,null) + " " + t.position + " ativo=" + t.gameObject.activeInHierarchy);
  foreach (var p in AssetDatabase.FindAssets("t:Prefab Digo").Concat(AssetDatabase.FindAssets("t:Prefab BMX")).Concat(AssetDatabase.FindAssets("t:Prefab Bike")).Select(AssetDatabase.GUIDToAssetPath).Take(30)) sb.AppendLine("prefab " + p);
  return sb.ToString();
}}

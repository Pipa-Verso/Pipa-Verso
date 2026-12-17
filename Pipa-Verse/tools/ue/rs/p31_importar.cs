using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  var p = "Assets/PipaVerse/Cenario/Prologo/carretel_v3.glb";
  AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
  var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); var imp = AssetImporter.GetAtPath(p);
  return "go=" + (go != null) + " importer=" + (imp != null ? imp.GetType().Name : "null") + " existe=" + System.IO.File.Exists(p); } }

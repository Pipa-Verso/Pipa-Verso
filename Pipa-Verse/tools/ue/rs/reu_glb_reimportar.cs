// 11/11/2026 (pipa-verse-db): reimporta os glb do réu e diz o que saiu
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  string s = "";
  foreach (var p in new[] { "Assets/PipaVerse/Resources/Reu/reu_pedra.glb", "Assets/PipaVerse/Resources/Reu/reu_meada.glb" }) {
    AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
    var mf = go ? go.GetComponentInChildren<MeshFilter>(true) : null; var mr = go ? go.GetComponentInChildren<MeshRenderer>(true) : null;
    s += $"{p}: {(go ? "GameObject" : "NULL")} malha={(mf && mf.sharedMesh ? mf.sharedMesh.vertexCount + "v " + mf.sharedMesh.bounds.size.ToString("F3") : "-")} mat={(mr ? mr.sharedMaterials.Length + " " + (mr.sharedMaterial ? mr.sharedMaterial.shader.name : "") : "-")}; ";
    if (!go) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p)) if (o != null && o.GetType().Name == "ImportLog") { var js = EditorJsonUtility.ToJson(o); s += " log=" + js.Substring(0, System.Math.Min(600, js.Length)); }
  }
  return s;
} }

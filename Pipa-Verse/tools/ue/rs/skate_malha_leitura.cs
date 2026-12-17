using UnityEngine; using UnityEditor;
// 19/10/2026: liga Read/Write na malha do shape do skate (Skating_Board_3partes) para Jogo.DividirShape poder separar a lixa.
// Asset .asset: muda m_IsReadable; dentro de modelo (fbx/glb): liga isReadable no importador. Só fora do Play.
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    foreach (var guid in AssetDatabase.FindAssets("Skating_Board_3partes t:Mesh")) {
      var p = AssetDatabase.GUIDToAssetPath(guid);
      var imp = AssetImporter.GetAtPath(p) as ModelImporter;
      if (imp != null) { imp.isReadable = true; imp.SaveAndReimport(); return "modelo: " + p; }
      foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p)) {
        if (o is Mesh m && m.name == "Skating_Board_3partes") {
          var so = new SerializedObject(m); var pr = so.FindProperty("m_IsReadable");
          if (pr != null) { pr.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); return "asset: " + p + " readable=" + m.isReadable; }
        }
      }
    }
    return "malha não achada";
  }
}

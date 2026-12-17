using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/OtavioNPC01/Otavio_NPC01.prefab");
    var rs = go.GetComponentsInChildren<Renderer>(true);
    int on = rs.Count(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off), rec = rs.Count(r => r.receiveShadows);
    var msgs = UnityEditor.Compilation.CompilationPipeline.GetAssemblies().Length;
    return $"renderers {rs.Length}, projetam sombra {on}, recebem sombra {rec}; compilando={EditorApplication.isCompiling}";
  }
}

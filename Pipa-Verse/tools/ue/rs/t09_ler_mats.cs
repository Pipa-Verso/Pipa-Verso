// t09 (12/11/2026): só lê os materiais dos cães (nada grava)
using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    sb.Append($"play={EditorApplication.isPlaying}\n");
    foreach (var p in new[]{"Assets/PipaVerse/Personagens/cachorro_animado/cachorro_animado.gltf","Assets/PipaVerse/Personagens/cachorro/cachorro.gltf",
      "Assets/PipaVerse/Resources/Animais/Caes/cur.prefab","Assets/PipaVerse/Resources/Animais/Caes/germanshepherd.prefab"}) {
      sb.Append("== "+p+"\n");
      foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p)) {
        if (o is Material m) Desc(sb, m);
      }
      var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
      if (go!=null) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) { sb.Append(" R "+r.name+": "); Desc(sb,m); }
    }
    return sb.ToString();
  }
  static void Desc(StringBuilder sb, Material m) {
    if (m==null){sb.Append("null\n");return;}
    sb.Append($"  mat {m.name} shader={m.shader.name} kw=[{string.Join(",",m.shaderKeywords)}]\n");
    foreach (var n in m.GetTexturePropertyNames()) { var t=m.GetTexture(n); if(t!=null) sb.Append($"    {n}={t.name} {t.width}x{t.height}\n"); }
    foreach (var n in new[]{"metallicFactor","roughnessFactor","_Metallic","_Smoothness","_WorkflowMode","_SmoothnessTextureChannel"}) if (m.HasProperty(n)) sb.Append($"    {n}={m.GetFloat(n)}\n");
  }
}

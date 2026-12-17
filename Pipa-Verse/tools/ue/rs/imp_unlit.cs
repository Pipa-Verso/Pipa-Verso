// [07/10/2026] tinta 0,56/0,70/0,50 e corte 0,25: sem luz o cartão ficava mais claro/amarelado e ralo que as árvores iluminadas ao lado.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var un = Shader.Find("Universal Render Pipeline/Unlit"); int n = 0;
  foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/PipaVerse/Cenario/ReeloCity/Floresta/Impostores" })) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); var t = m.GetTexture("_BaseMap");
    m.shader = un; m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", new Color(0.56f, 0.70f, 0.50f)); m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.25f); m.SetFloat("_Cull", 0); m.enableInstancing = true; EditorUtility.SetDirty(m); n++; }
  AssetDatabase.SaveAssets(); return "impostores unlit: " + n;
} }

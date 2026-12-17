using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  string P = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/"; var s = "";
  var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Campao_grama_terra.mat");
  if (mat) { foreach (var n in new[]{"_DetailAlbedoMap","_MetallicGlossMap"}) if (mat.HasProperty(n)) mat.SetTexture(n, null); EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets(); s += "slots limpos; "; }
  foreach (var f in new[]{"Campao_Macro.png","Campao_Brilho.png"}) s += f + "=" + AssetDatabase.DeleteAsset(P + f) + " ";
  return s; } }

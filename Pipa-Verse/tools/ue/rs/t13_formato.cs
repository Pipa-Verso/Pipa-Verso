using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/Hall/Comprimido/Hall_Exposicao/Foto_6_compr.mat");
  var s = "kw: " + string.Join(",", m.shaderKeywords) + "\n"; var sh = m.shader;
  for (int i = 0; i < sh.GetPropertyCount(); i++) s += sh.GetPropertyName(i) + ":" + sh.GetPropertyType(i) + " ";
  s += "\nemissiveFactor=" + m.GetColor("emissiveFactor") + " emTex=" + m.GetTexture("emissiveTexture");
  var lk = sh.keywordSpace.keywordNames; s += "\nkeywords do shader: " + string.Join(",", lk);
  return s;
}}

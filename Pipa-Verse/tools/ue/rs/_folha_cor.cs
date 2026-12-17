using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Agua/Folha_aquatica.mat");
  m.SetColor("_CorEscura", new Color(0.13f, 0.28f, 0.06f)); m.SetColor("_CorClara", new Color(0.30f, 0.50f, 0.12f)); m.SetColor("_CorPonta", new Color(0.46f, 0.56f, 0.18f));
  m.SetFloat("_Translucidez", 0.7f); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
  var p = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Pedra_submersa.mat");
  return "folha ok; pedra cor " + p.GetColor("_BaseColor") + " shader " + p.shader.name;
} }

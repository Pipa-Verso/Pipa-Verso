// P02: Concreto_skate volta a ter reflexo do ambiente e brilho especular como antes da O12 (8c8f431d0 desligou os dois). Fora do Play, com a trava.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "ERRO: em Play";
  var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Concreto_skate.mat");
  m.SetFloat("_EnvironmentReflections", 1f); m.SetFloat("_SpecularHighlights", 1f); m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
  EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); return "Concreto_skate reflexo/brilho ligados; keywords [" + string.Join(",", m.shaderKeywords) + "]"; } }

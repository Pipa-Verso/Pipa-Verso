using UnityEngine; using UnityEditor;
// T09 (29/10): os cartões saíam 2x mais escuros que o gramado embaixo (medido no Play: linear 2,4/2,1 em R/G); tinta para igualar
public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "recusado";
  var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/GramaCurta/GramaCurta_Campao.mat"); var a=m.GetColor("_Tinta");
  m.SetColor("_Tinta", new Color(2.3f,2.1f,2.3f,1f)); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); return "tinta "+a+" -> "+m.GetColor("_Tinta"); } }

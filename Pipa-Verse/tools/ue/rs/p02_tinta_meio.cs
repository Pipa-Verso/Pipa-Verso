// 23/11/2026 (P02, autorizado pelo coordenador fora da vez): tinta meio-termo (t=0,375 entre a neutra 0,877/0,896/0,926 e a azul 0,80/1,00/1,35)
// no Concreto_skate = 0,848/0,935/1,085; MAT_Pista_* da Reelo com o mesmo fator relativo (0,967/1,044/1,172 × a tinta neutra deles). Fora do Play.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
  var NEU = new Color(0.877f, 0.896f, 0.926f); var c = new Color(0.848f, 0.935f, 1.085f, 1f); var f = new Color(c.r / NEU.r, c.g / NEU.g, c.b / NEU.b);
  const string R = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/"; var log = "";
  void S(string p, Color x) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); var a = m.GetColor("_BaseColor"); x.a = 1f; m.SetColor("_BaseColor", x); m.SetColor("_Color", x); EditorUtility.SetDirty(m); log += $"{m.name}: {a} -> {x}; "; }
  S("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Concreto_skate.mat", c);
  S(R + "MAT_Pista_Piso.mat", new Color(0.87f * f.r, 0.87f * f.g, 0.87f * f.b));
  S(R + "MAT_Pista_ConcretoLiso.mat", new Color(0.895f * f.r, 0.895f * f.g, 0.895f * f.b));
  S(R + "MAT_Pista_ConcretoLateral.mat", new Color(0.88f * f.r, 0.88f * f.g, 0.88f * f.b));
  AssetDatabase.SaveAssets(); return log; } }

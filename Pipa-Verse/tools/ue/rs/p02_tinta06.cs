// 25/11/2026 (P02): tinta t=0,6 (entre a neutra e a azul) para a manhã (07:00) também ficar com Δ(R−B) ≤ 8 contra a calçada a 25 m
// (t=0,5: 12h Δ3, 07:00 Δ11; medida 03:08). Concreto_skate 0,831/0,958/1,180; MAT_Pista_* × (0,948/1,069/1,274); Metal_cinza_pista 0,55 × o mesmo fator, fosco.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
  var NEU = new Color(0.877f, 0.896f, 0.926f); var c = Color.Lerp(NEU, new Color(0.80f, 1.00f, 1.35f), 0.6f); var f = new Color(c.r / NEU.r, c.g / NEU.g, c.b / NEU.b);
  const string R = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/", M = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/"; var log = "";
  void S(string p, float r, float g, float b) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); var a = m.GetColor("_BaseColor"); var x = new Color(r, g, b, 1f); m.SetColor("_BaseColor", x); m.SetColor("_Color", x); EditorUtility.SetDirty(m); log += $"{m.name}: {a} -> {x}; "; }
  S(M + "Concreto_skate.mat", c.r, c.g, c.b);
  S(R + "MAT_Pista_Piso.mat", 0.87f * f.r, 0.87f * f.g, 0.87f * f.b);
  S(R + "MAT_Pista_ConcretoLiso.mat", 0.895f * f.r, 0.895f * f.g, 0.895f * f.b);
  S(R + "MAT_Pista_ConcretoLateral.mat", 0.88f * f.r, 0.88f * f.g, 0.88f * f.b);
  S(M + "Metal_cinza_pista.mat", 0.55f * f.r, 0.55f * f.g, 0.55f * f.b);
  AssetDatabase.SaveAssets(); return log; } }

// o12e: lê no editor os valores de 3 materiais (confere que a reimportação pegou o texto)
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { var s = "";
  foreach (var p in new[]{ "Assets/PipaVerse/Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Aco_Galvanizado_compr.mat", "Assets/PipaVerse/Cenario/RedeEletrica/Comprimido/RE_Postes/EN_Luminaria_Lente_compr.mat", "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Pedra_bege.mat" }) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { s += "FALTA " + p + " | "; continue; }
    s += m.name + (m.HasProperty("metallicFactor") ? $" met={m.GetFloat("metallicFactor")} rough={m.GetFloat("roughnessFactor")}" : $" met={m.GetFloat("_Metallic")} smo={m.GetFloat("_Smoothness")} envOff={m.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF")} specOff={m.IsKeywordEnabled("_SPECULARHIGHLIGHTS_OFF")}") + " | "; }
  return s; } }

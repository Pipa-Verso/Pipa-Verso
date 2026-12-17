// 23/11/2026 (P02, decisão do coordenador: luz normal do mundo, só a COR DO MATERIAL certa). FORA DO PLAY, com a trava.
// Albedo (textura × tinta, sem luz) cinza neutro, média 150–175, |R−B| ≤ 6; metal cinza neutro mais escuro. Tira a tinta azulada de 17:37.
//   Concreto_skate: textura u_concreto_skate (188/184/178) × (0,877; 0,896; 0,926) = 165/165/165
//   Metal_cinza_pista: 0,55 neutro (era Metal_cinza 0,553/0,569/0,588 → 141/145/150, azulado)
//   Reelo: textura concreto_concreto_cor (184/184/184) — MAT_Pista_Piso (0,81/0,80/0,76 → 150/147/141, R−B 9) → 0,87 = 160;
//          MAT_Pista_ConcretoLiso (1 → 184) → 0,895 = 165; MAT_Pista_ConcretoLateral (0,886/0,871/0,839 → R−B 9) → 0,88 = 162.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
  const string M = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/", R = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/";
  var lista = new (string, Color)[] { (M + "Concreto_skate.mat", new Color(0.877f, 0.896f, 0.926f)), (M + "Metal_cinza_pista.mat", new Color(0.55f, 0.55f, 0.55f)),
    (R + "MAT_Pista_Piso.mat", new Color(0.87f, 0.87f, 0.87f)), (R + "MAT_Pista_ConcretoLiso.mat", new Color(0.895f, 0.895f, 0.895f)), (R + "MAT_Pista_ConcretoLateral.mat", new Color(0.88f, 0.88f, 0.88f)) };
  var log = new System.Text.StringBuilder();
  foreach (var (p, c) in lista) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { log.Append(p + " NÃO ACHADO; "); continue; }
    var a = m.GetColor("_BaseColor"); var cc = new Color(c.r, c.g, c.b, 1f); m.SetColor("_BaseColor", cc); m.SetColor("_Color", cc); EditorUtility.SetDirty(m);
    log.Append($"{m.name} ({m.shader.name}): {a} -> {cc}; "); }
  // metal da pista volta a ser METAL como antes da O12 (8c8f431d0 tirou do Metal_cinza: Metallic 0,5→0, reflexo e brilho desligados)
  var mm = AssetDatabase.LoadAssetAtPath<Material>(M + "Metal_cinza_pista.mat");
  if (mm != null) { mm.SetFloat("_Metallic", 0.5f); mm.SetFloat("_EnvironmentReflections", 1f); mm.SetFloat("_SpecularHighlights", 1f);
    mm.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); mm.DisableKeyword("_SPECULARHIGHLIGHTS_OFF"); EditorUtility.SetDirty(mm);
    log.Append($"Metal_cinza_pista: Metallic {mm.GetFloat("_Metallic")}, reflexo/brilho ligados (como antes da O12); "); }
  AssetDatabase.SaveAssets(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/albedo_log.txt", log.ToString().Replace("; ", "\n"));
  return log.ToString(); } }

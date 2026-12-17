// 23/11/2026 (P02 cor): o sol da cena é laranja o dia todo (Directional m_Color 1; 0,788; 0,541 — linear ≈ 1; 0,59; 0,25) e o concreto
// cinza claro da pista (u_concreto_skate.png, média sRGB 188/184/178) saía bege-alaranjado ao meio-dia (medido na tela: 199/156/112, R−B 87).
// Medição em Play (p02_cor.cs, 3 tintas): a cor na tela varia quase linear com a tinta por canal → tinta que compensa o sol só neste
// material (usado só pela pista da Praça: deck, bowl, quarters, funbox, plataforma): ARG = "r,g,b". FORA DO PLAY, com a trava.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
  var c = "@ARG@".Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
  var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Concreto_skate.mat");
  var antes = m.GetColor("_BaseColor"); var t = new Color(c[0], c[1], c[2], 1f);
  m.SetColor("_BaseColor", t); m.SetColor("_Color", t); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
  return $"Concreto_skate _BaseColor {antes} -> {m.GetColor("_BaseColor")}"; } }

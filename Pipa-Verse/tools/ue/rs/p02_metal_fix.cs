// 24/11/2026 (P02, tampo dos caixotes destoava: cantoneira Metal_cinza_pista com Metallic 0,5 refletia o entorno — R−B 34 num caixote, 53 no outro).
// Causa: metal refletindo o céu/praça de cada lado. Correção: cantoneira de metal PINTADO (fosco): Metallic 0, brilho 0,3, com a MESMA
// compensação de cor do concreto da pista (fator t=0,5: 0,956/1,058/1,229 sobre o cinza 0,55) → lê cinza como o concreto, mais escuro.
// Fora do Play, com a trava. Vale para cantoneiras, coping do bowl/quarters e corrimãos (todos Metal_cinza_pista).
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
  var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Metal_cinza_pista.mat");
  var a = m.GetColor("_BaseColor"); var c = new Color(0.55f * 0.956f, 0.55f * 1.058f, 0.55f * 1.229f, 1f);
  m.SetColor("_BaseColor", c); m.SetColor("_Color", c); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.3f);
  EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
  return $"Metal_cinza_pista: {a} -> {c}, Metallic 0, Smoothness 0,3"; } }

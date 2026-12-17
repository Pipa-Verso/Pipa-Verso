// P02 (23/11): o metal da pista (cantoneira do tampo dos caixotes, coping do bowl/quarters, corrimão do funbox) usa Metal_cinza, material
// de toda a cidade, que sai bege sob o sol laranja. Cria Metal_cinza_pista = cópia com a mesma compensação do Concreto_skate
// (tinta × 0,80/1,00/1,35). FORA DO PLAY, com a trava. A troca nas cenas é por texto (p02_metal_cenas.py).
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  const string O = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Metal_cinza.mat", D = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Metal_cinza_pista.mat";
  if (AssetDatabase.LoadAssetAtPath<Material>(D) == null && !AssetDatabase.CopyAsset(O, D)) return "ERRO ao copiar";
  var m = AssetDatabase.LoadAssetAtPath<Material>(D); var c = AssetDatabase.LoadAssetAtPath<Material>(O).GetColor("_BaseColor");
  var t = new Color(c.r * 0.80f, c.g * 1.00f, c.b * 1.35f, 1f); m.SetColor("_BaseColor", t); m.SetColor("_Color", t); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
  return $"Metal_cinza_pista guid={AssetDatabase.AssetPathToGUID(D)} cor {c} -> {t}"; } }

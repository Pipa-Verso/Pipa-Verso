// T09 v2 (21/10/2026): sobe o brilho geral do campão para o nível dos canteiros vizinhos (medido nas fotos com a luz do jogo):
// _BaseColor 1,2 x macro 1,4 = 1,68 sobre a foto Grass001 (sem mexer em matiz/saturação da foto). Salva a cena no fim.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Campao_grama_terra.mat");
  var c = new Color(1.2f, 1.2f, 1.2f, 1f); mat.SetColor("_BaseColor", c); mat.SetColor("_Color", c); EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets();
  var go = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra"); EditorSceneManager.MarkSceneDirty(go.scene);
  return "ok _BaseColor=" + mat.GetColor("_BaseColor") + " cena salva=" + EditorSceneManager.SaveScene(go.scene);
}}

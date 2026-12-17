// G1 (20/10/2026) v3: cores mais vivas no capim/grama (materiais) + distâncias de LOD/sombra menores (custo) e salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  const string V = "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/";
  var cap = AssetDatabase.LoadAssetAtPath<Material>(V + "G1_Capim_Alto.mat"); var gra = AssetDatabase.LoadAssetAtPath<Material>(V + "G1_Grama_Baixa.mat");
  cap.SetColor("_VerdeEscuro", new Color(0.15f, 0.21f, 0.06f)); cap.SetColor("_VerdeClaro", new Color(0.42f, 0.48f, 0.16f));
  cap.SetColor("_SecoEscuro", new Color(0.42f, 0.35f, 0.18f)); cap.SetColor("_SecoClaro", new Color(0.76f, 0.67f, 0.43f)); cap.SetFloat("_OcBase", 0.40f); cap.SetFloat("_Translucidez", 0.55f);
  gra.SetColor("_VerdeEscuro", new Color(0.19f, 0.27f, 0.08f)); gra.SetColor("_VerdeClaro", new Color(0.46f, 0.56f, 0.20f)); gra.SetFloat("_Secura", 0.18f);
  gra.SetColor("_SecoEscuro", new Color(0.40f, 0.34f, 0.18f)); gra.SetColor("_SecoClaro", new Color(0.66f, 0.58f, 0.36f)); gra.SetFloat("_OcBase", 0.25f);
  EditorUtility.SetDirty(cap); EditorUtility.SetDirty(gra); AssetDatabase.SaveAssets();
  var c = Object.FindAnyObjectByType<PipaVerse.VegetacaoChao>(); if (!c) return "ERRO: sem VegetacaoChao";
  c.FracaoLonge = 0.117f; c.DistanciaSombra = 0f; c.InicioRalear = 0.2f; c.DensidadeNoFim = 0.15f; c.DistanciaGrama = 30f; c.DistanciaCapim = 60f;
  EditorUtility.SetDirty(c); var cena = c.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena);
  return "ok salvo=" + EditorSceneManager.SaveScene(cena);
} }

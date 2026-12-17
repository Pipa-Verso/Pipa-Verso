// Pedido 11/12 item 10 (CQ: "o vidro virou painel bege opaco"): o vidro das vitrines era transparente (alfa 0,22) na frente da parede do
// fundo do vão (bege): de frente via-se a parede. Vidro de vitrine de rua é escuro e espelha o céu: material novo próprio
// (Vidro_vitrine_escuro_2026-12-11: URP Lit opaco, azul-acinzentado escuro, liso 0,93, metálico 0,35 — reflexo do céu e da rua) só
// nos 5 renderizadores Vitrines_vidro*. Opaco = sem ordenação de transparência (nada pisca). ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh && r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Vitrines_vidro")).ToList();
  var usos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.sharedMaterials.Any(m => m && m.name == "Vidro_vitrine_transp"));
  string s = $"vitrines {rs.Count}; o material transparente está em {usos} renderizadores; ";
  if ("@ARG@" != "APLICAR") return s;
  const string P = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Vidro_vitrine_escuro_2026-12-11.mat";
  var m = AssetDatabase.LoadAssetAtPath<Material>(P);
  if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, P); }
  m.SetFloat("_Surface", 0); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 1); m.SetOverrideTag("RenderType", "Opaque");
  m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = -1;
  m.SetColor("_BaseColor", new Color(0.10f, 0.14f, 0.18f, 1f)); m.SetFloat("_Metallic", 0.35f); m.SetFloat("_Smoothness", 0.93f);
  m.SetFloat("_EnvironmentReflections", 1f); m.SetFloat("_SpecularHighlights", 1f); m.enableInstancing = true;
  EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
  foreach (var r in rs) { var a = r.sharedMaterials; for (int i = 0; i < a.Length; i++) if (a[i] && a[i].name == "Vidro_vitrine_transp") a[i] = m; r.sharedMaterials = a; EditorUtility.SetDirty(r); }
  var sc = rs[0].gameObject.scene; EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
  return s + "aplicado e cena salva"; } }

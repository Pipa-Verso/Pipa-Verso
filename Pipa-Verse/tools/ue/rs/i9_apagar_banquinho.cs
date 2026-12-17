// 11/11/2026 (item 9, Eduardo: "tirar o banquinho da frente da mesa"): apaga o objeto Banquinho do quarto da criança na cena
// Quarto (só ele: sem filhos, não é prefab) e salva. Fora do Play; não mexe se a cena Quarto já estiver aberta com mudança.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  const string caminho = "Assets/PipaVerse/Cenas/Quarto.unity";
  var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(caminho);
  bool jaAberta = cena.IsValid() && cena.isLoaded;
  if (jaAberta && cena.isDirty) return "Quarto aberta com mudança não salva (não mexi)";
  if (!jaAberta) cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive);
  Transform alvo = null; int achados = 0;
  foreach (var r in cena.GetRootGameObjects())
    foreach (var t in r.GetComponentsInChildren<Transform>(true))
      if (t.name == "Banquinho") { achados++; if (t.parent != null && t.parent.parent != null && t.parent.parent.name == "Interior_prologo_crianca") alvo = t; }
  string s = $"Banquinho achados {achados}";
  if (alvo == null) { if (!jaAberta) EditorSceneManager.CloseScene(cena, true); return s + " | nenhum em Interior_prologo_crianca/cena"; }
  bool prefab = PrefabUtility.IsPartOfPrefabInstance(alvo.gameObject);
  s += $" | apagando {alvo.parent.parent.name}/{alvo.parent.name}/{alvo.name} pos local {alvo.localPosition:F2} filhos {alvo.childCount} prefab {prefab}";
  if (prefab || alvo.childCount > 0) { if (!jaAberta) EditorSceneManager.CloseScene(cena, true); return s + " | NÃO apaguei (prefab ou com filhos)"; }
  Object.DestroyImmediate(alvo.gameObject);
  EditorSceneManager.MarkSceneDirty(cena);
  bool ok = EditorSceneManager.SaveScene(cena);
  if (!jaAberta) EditorSceneManager.CloseScene(cena, true);
  return s + $" | salvo {ok}"; } }

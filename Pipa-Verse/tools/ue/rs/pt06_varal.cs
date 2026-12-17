// pt06 (06/12, CQ): apaga o varal do Cap. 1 (Cap1_PistasVento/Varal_Vento: Varal_Poste_A/B, Varal_Fio e a roupa pendurada nele —
// sem o fio a roupa ficaria no ar) da fonte ReeloCity. Cópia da cena antes em postes_todos/antes/. A pista "varal" do JogoCapitulo1
// já tem plano B sem a peça (olha o ponto do interativo + 1,5 m). Modo em pt06_modo.txt (medir/aplicar). Fora do Play.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.IO; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  const string R = "D:/Pipa Verse/Pipa-Verse/", DIR = R + "tools/pedidos_2026-12-06/postes_todos/", FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  bool aplicar = File.Exists(DIR + "pt06_modo.txt") && File.ReadAllText(DIR + "pt06_modo.txt").Trim() == "aplicar";
  var cena = SceneManager.GetActiveScene();
  if (cena.path != FONTE) { for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena suja"; cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single); }
  if (cena.isDirty) return "RECUSADO: fonte suja";
  var v = GameObject.Find("ReeloCityBairros/Bairro_Vila/Cap1_PistasVento/Varal_Vento");
  if (v == null) return "não achei Varal_Vento";
  var filhos = string.Join(", ", v.GetComponentsInChildren<Transform>(true).Where(t => t != v.transform).Select(t => t.name));
  bool pref = PrefabUtility.IsPartOfPrefabInstance(v), raiz = pref && PrefabUtility.IsOutermostPrefabInstanceRoot(v);
  string info = $"Varal_Vento prefab={pref} raiz={raiz} filhos: {filhos}";
  if (!aplicar) { File.WriteAllText(DIR + "pt06_varal_medir.txt", info + "\n"); return "medir: " + info; }
  var copia = DIR + "antes/ReeloCity_antes_varal_" + System.DateTime.Now.ToString("HHmmss") + ".unity";
  File.Copy(R + "PipaVerse-Unity63/" + FONTE, copia, true);
  if (!pref || raiz) Object.DestroyImmediate(v); else Undo.DestroyObjectImmediate(v);
  if (v != null) return "FALHA: não apagou";
  EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
  File.WriteAllText(DIR + "pt06_varal_aplicar.txt", $"{info}\ncópia {copia}\napagado, cena gravada {ok}\n");
  return $"aplicar: apagado, gravada {ok}, cópia {copia}";
} }

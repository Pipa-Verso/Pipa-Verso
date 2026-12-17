// PP (06/11/2026): no Jogo da cena Quarto, solta o que só a cidade usa e pesava na memória do quarto: os modelos Meshy antigos das
// crianças (jogaveis — no PC o jogador é o avatar próprio), o cachorro, bonés/mochilas antigos (acessorios) e os objetos dos
// moradores (vassoura, lata, celular, cadeira, amarelinha). Ficam: manifesto, ícones do GPS, carretel da mão e as roupas do guarda-roupa.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  var cidade = SceneManager.GetSceneByName("ReeloCity");
  var q = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Quarto.unity", OpenSceneMode.Additive);
  string r = "";
  foreach (var g in q.GetRootGameObjects()) { if (g.name != "Jogo") continue;
    var j = g.GetComponent<PipaVerse.Jogo>(); var so = new SerializedObject(j);
    foreach (var a in new[] { "jogaveis", "acessorios" }) { var p = so.FindProperty(a); r += $"{a} {p.arraySize}->0; "; p.arraySize = 0; }
    foreach (var n in new[] { "prefabVassoura", "prefabLata", "prefabCelular", "prefabCadeira", "amarelinha" }) { var p = so.FindProperty(n); r += n + (p.objectReferenceValue ? " solto; " : " já vazio; "); p.objectReferenceValue = null; }
    var c = so.FindProperty("cachorro"); r += "cachorro: " + c.propertyType + "; ";
    if (c.propertyType == SerializedPropertyType.ObjectReference) c.objectReferenceValue = null; else { var pf = c.FindPropertyRelative("prefab"); if (pf != null) pf.objectReferenceValue = null; var cl = c.FindPropertyRelative("clipes"); if (cl != null && cl.isArray) cl.arraySize = 0; }
    so.ApplyModifiedPropertiesWithoutUndo(); }
  EditorSceneManager.MarkSceneDirty(q); bool ok = EditorSceneManager.SaveScene(q);
  if (cidade.IsValid()) SceneManager.SetActiveScene(cidade);
  EditorSceneManager.CloseScene(q, true);
  var deps = AssetDatabase.GetDependencies("Assets/PipaVerse/Cenas/Quarto.unity", true);
  System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/PP_quarto/quarto_dependencias.txt", deps);
  return r + "salva=" + ok + " deps=" + deps.Length; } }

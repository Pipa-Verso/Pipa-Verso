// 18/10/2026: põe o clipe "tropecar" (digo_tropecar_APROVADA) na lista de clipes do Digo novo na cena e salva a cena (fora do Play).
using System.Linq; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  var p = "Assets/PipaVerse/Personagens/digo_novo/digo_novo.glb";
  var todos = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().ToArray(); var tr = todos.FirstOrDefault(c => c.name == "tropecar");
  if (tr == null) return "sem tropecar no glb";
  var s = "";
  foreach (var pe in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    if (pe.clipes == null || !pe.clipes.Any(c => c != null && AssetDatabase.GetAssetPath(c) == p)) continue;
    // as referências antigas do mesmo glb são trocadas pelas atuais (reimportado), e o tropecar entra
    var nomes = pe.clipes.Where(c => c != null).Select(c => c.name).ToList();
    Undo.RecordObject(pe, "tropecar"); var lista = pe.clipes.Where(c => c != null).ToList();
    if (!nomes.Contains("tropecar")) lista.Add(tr);
    pe.clipes = lista.ToArray(); EditorUtility.SetDirty(pe);
    s += pe.gameObject.name + "(" + pe.gameObject.scene.name + "):" + pe.clipes.Length + " ";
  }
  if (s == "") return "nenhum Personagem com clipes do digo_novo";
  EditorSceneManager.MarkAllScenesDirty(); EditorSceneManager.SaveOpenScenes();
  return s + "| salvo"; } }

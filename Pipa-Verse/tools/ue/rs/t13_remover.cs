// T13 20/10 — remove casas de favela pelo prefixo do nome (ARG = lista separada por ';'), p.ex. as que tocam a pista de skate. Salva.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("ReeloCityBairros")?.transform.Find("CasasNovas/LajeNova_Favela"); if (!raiz) return "sem raiz";
  var alvos = "@ARG@".Split(';'); int n = 0;
  foreach (var t in raiz.Cast<Transform>().ToList()) if (alvos.Any(a => t.name.StartsWith("CasaFavela_LN_" + a))) { Object.DestroyImmediate(t.gameObject); n++; }
  var cena = raiz.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena); bool s = EditorSceneManager.SaveScene(cena);
  return $"removidas {n}, restam {raiz.childCount}, salvo={s}";
} }

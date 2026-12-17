// [07/10/2026] Itens 8/9: a malha "longe" (vertex clustering) embaralha a UV das folhas recortadas -> árvores peladas/pálidas entre
// 140 e 320 m. Malha cheia até 160 m e impostor (foto da árvore de verdade) daí em diante: a faixa "longe" deixa de existir.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var flo = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "FlorestaReelo"); var t = flo.GetType();
  Undo.RecordObject(flo, "dist"); t.GetField("DistanciaPerto").SetValue(flo, 160f); t.GetField("DistanciaImpostor").SetValue(flo, 160f);
  EditorUtility.SetDirty(flo); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(flo.gameObject.scene);
  return "DistanciaPerto 160, DistanciaImpostor 160"; } }

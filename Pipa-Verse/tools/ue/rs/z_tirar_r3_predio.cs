// 05/11/2026 agente Z — apaga o Z_Rodape de 28 vértices (7 quads, rodada 3) do Predio_137: ficou escuro na foto (piorou). Salva.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "em Play";
  var go = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_137_pr_dio_para_sketchfab");
  var alvo = go.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name == "Z_Rodape" && m.sharedMesh && m.sharedMesh.vertexCount == 28).ToArray();
  string s = "achou " + alvo.Length + " de " + go.GetComponentsInChildren<MeshFilter>(true).Count(m => m.name == "Z_Rodape");
  if (alvo.Length != 1) return s + " (nada apagado)";
  var lg = alvo[0].GetComponentInParent<LODGroup>(); var mr = alvo[0].GetComponent<MeshRenderer>();
  if (lg) { var ls = lg.GetLODs(); for (int i = 0; i < ls.Length; i++) ls[i].renderers = ls[i].renderers.Where(r => r != mr).ToArray(); lg.SetLODs(ls); }
  Object.DestroyImmediate(alvo[0].gameObject); var c = go.scene; UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c);
  return s + " apagado " + (UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c) ? "CENA SALVA" : "ERRO");
} }

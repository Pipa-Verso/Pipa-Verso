// [07/10/2026] O ponto de nascimento (Pontos/spawn) e o Jogador estavam em (4, 0, 66) — no meio da avenida da Vila (2+2 faixas
// depois da malha nova): o trânsito parava para o jogador parado na pista. Vai para a calçada sul (lado da Vila e do Digo).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var p = new Vector3(4f, 0f, 56.5f);
  var h = Physics.RaycastAll(p + Vector3.up * 5, Vector3.down, 10f).OrderBy(x => x.distance).First(); p.y = h.point.y;
  var rot = Quaternion.Euler(0, 180, 0); var s = $"chão {h.collider.name} y{p.y:F2}; ";
  var sp = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == "spawn" && t.parent && t.parent.name == "Pontos");
  Undo.RecordObject(sp, "spawn"); sp.SetPositionAndRotation(p, rot); s += "spawn ok; ";
  var j = GameObject.Find("Jogador"); if (j) { Undo.RecordObject(j.transform, "jog"); j.transform.SetPositionAndRotation(p, rot); s += "jogador ok; "; }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sp.gameObject.scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sp.gameObject.scene);
  return s + "salvo";
} }

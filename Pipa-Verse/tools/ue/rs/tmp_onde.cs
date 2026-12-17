using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var j = PipaVerse.Jogador.Atual; var cc = j.GetComponent<CharacterController>();
  string cenas = string.Join(",", Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name));
  bool chao = Physics.Raycast(new Vector3(775f, 50f, 36f), Vector3.down, out var h, 200f, ~0, QueryTriggerInteraction.Ignore);
  return $"jogador {j.transform.position} cc {(cc ? cc.enabled.ToString() : "-")} | cenas {UnityEngine.SceneManagement.SceneManager.sceneCount}: {cenas.Substring(0, Mathf.Min(300, cenas.Length))} | chão na praça {(chao ? h.point.ToString() + " " + h.collider.name : "NÃO")}"; } }

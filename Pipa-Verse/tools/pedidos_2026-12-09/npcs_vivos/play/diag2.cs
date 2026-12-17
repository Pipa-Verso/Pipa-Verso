using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); string s = $"jogaveis={j?.jogaveis?.Length} cenas:"; for (int i = 0; i < SceneManager.sceneCount; i++) s += " " + SceneManager.GetSceneAt(i).name; return s + $" t={Time.time:0}"; } }

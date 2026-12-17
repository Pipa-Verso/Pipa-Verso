using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var a = (PipaVerse.Avatares.AvatarJogador)j.GetType().GetField("avatarJogador", F).GetValue(j);
  var todos = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  return $"jogador: {(a != null && a.AnimatorVisivel != null ? a.AnimatorVisivel.name + " " + a.AnimatorVisivel.transform.position.ToString("F1") : "-")} | pé jogador {PipaVerse.Jogador.Atual.transform.position:F1} | todos: " + string.Join("; ", todos.Select(t => t.gameObject.name + "=" + (t.AnimatorVisivel != null ? t.AnimatorVisivel.transform.position.ToString("F1") : "-"))); } }

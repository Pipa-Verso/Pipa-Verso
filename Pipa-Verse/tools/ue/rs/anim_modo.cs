using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var g = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).GroupBy(a => a.updateMode + "/" + a.cullingMode + "/" + (a.enabled ? "on" : "off")).Select(k => k.Key + " x" + k.Count());
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
  var aj = av?.AnimatorVisivel; return $"todos: {string.Join(", ", g)} | jogador: {aj?.updateMode}/{aj?.enabled}/{aj?.runtimeAnimatorController?.name} | fixedDeltaTime {Time.fixedDeltaTime}"; } }

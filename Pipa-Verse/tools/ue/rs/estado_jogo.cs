using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var ft = jd.GetType().GetField("tela", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
  var g = Object.FindObjectsByType<PipaVerse.GestosNpc>(FindObjectsSortMode.None).Where(x => x.GetComponent<PipaVerse.Avatares.AvatarJogador>() is var a && a != null && a.Pronto && a.alturaAlvo > 1.5f).OrderBy(x => x.name).FirstOrDefault();
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  return $"timeScale {Time.timeScale} tela {ft?.GetValue(jd)} | npc {g?.name} em {g?.transform.position} gesto {g?.Atual} | jogador {j.transform.position} | foco {Application.isFocused}"; } }

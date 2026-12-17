// t18: SÓ LÊ — quem segura o jogador
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { var j = PipaVerse.Jogador.Atual; var s = $"jog={j.name} pai={j.transform.parent?.name} pos={j.transform.position} | ";
  foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { var n = mb.GetType().Name; if ((n.Contains("CorpoAtivo") || n.Contains("Reu") || n.Contains("Perseg") || n.Contains("Afundar") || n.Contains("Mergulho") || n.Contains("Escalada") || n.Contains("Planador")) && mb.enabled) s += n + "@" + mb.name + " "; }
  var todos = Object.FindObjectsByType<PipaVerse.Jogador>(FindObjectsSortMode.None); s += " | jogadores=" + string.Join(",", todos.Select(x => x.name + x.transform.position));
  return s; } }

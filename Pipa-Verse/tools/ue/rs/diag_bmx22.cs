using UnityEngine; using System.Reflection; public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
public static string Run() { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = j.GetComponent<PipaVerse.Pedalar>();
 object G(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o);
 return $"timeScale={Time.timeScale} tela={G(jogo,"tela")} ativo={p.Ativo} fase={G(p,"fase")} v={G(p,"v")} congelado={j.congelado} grounded={j.GetComponent<CharacterController>().isGrounded} pos={j.transform.position}"; } }

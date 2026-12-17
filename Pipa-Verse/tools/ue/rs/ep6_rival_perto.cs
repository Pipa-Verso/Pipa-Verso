// 04/12/2026 (ep. 6, gravação): SÓ NO PLAY. A criança-alvo do piloto (Jogo.AlvoPilotoTeste) segura a linha em no máximo 40 m durante
// 150 s (como quem recolhe linha), para a pipa dela ficar ao alcance da linha do jogador (~33 m) e as linhas se cruzarem. Não grava nada.
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var k = PipaVerse.Jogo.AlvoPilotoTeste; if (k == null) return "sem alvo";
  Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Segurar(k)); return $"alvo com linha {k.lineLength:0} m → máx 40 m"; }
  static IEnumerator Segurar(PipaVerse.Pipa k) { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    PipaVerse.Rival bot = null;   // a criança dona da pipa: esperarCeu falso (a regra de céu livre guardava a pipa dela)
    foreach (var m in Object.FindObjectsByType<PipaVerse.Demo.Missao>(FindObjectsSortMode.None)) { var l = m.GetType().GetField("praca_", F)?.GetValue(m) as IList; if (l == null) continue;
      foreach (var e in l) if (ReferenceEquals(e.GetType().GetField("kite", F).GetValue(e), k)) bot = e.GetType().GetField("bot", F).GetValue(e) as PipaVerse.Rival; }
    for (float t = 0; t < 150f && k != null; t += Time.deltaTime) { if (bot != null) bot.esperarCeu = false; if (k.lineLength > 40f) k.lineLength = Mathf.MoveTowards(k.lineLength, 40f, 6f * Time.deltaTime); yield return null; } } }

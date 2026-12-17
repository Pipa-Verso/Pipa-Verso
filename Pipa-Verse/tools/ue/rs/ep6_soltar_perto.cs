// 04/12/2026 (ep. 6, gravação): SÓ NO PLAY (sem_gravar). As 3 crianças mais perto do jogador (25–90 m) soltam a pipa: durante 180 s
// o esperarCeu delas fica falso (a regra de céu livre guardava todas). Não muda save nem código do jogo.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var pe = ((PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j)).Posicao;
    var bots = new List<(PipaVerse.Rival b, float d, string n)>();
    foreach (var m in Object.FindObjectsByType<PipaVerse.Demo.Missao>(FindObjectsSortMode.None)) {
      var lista = m.GetType().GetField("praca_", F)?.GetValue(m) as IList; if (lista == null) continue;
      foreach (var e in lista) { var b = e.GetType().GetField("bot", F).GetValue(e) as PipaVerse.Rival; var go = e.GetType().GetField("go", F).GetValue(e) as GameObject;
        if (b == null || go == null) continue; float d = Vector3.Distance(go.transform.position, pe); if (d > 25f && d < 90f) bots.Add((b, d, (string)e.GetType().GetField("nome", F).GetValue(e))); } }
    var sel = bots.OrderBy(x => x.d).Take(3).ToList(); if (sel.Count == 0) return "nenhuma criança entre 25 e 90 m";
    j.StartCoroutine(Soltar(sel.Select(x => x.b).ToList()));
    return "soltando: " + string.Join(", ", sel.Select(x => $"{x.n} {x.d:0} m"));
  }
  static IEnumerator Soltar(List<PipaVerse.Rival> bs) { var fi = typeof(PipaVerse.Rival).GetField("esperarCeu", F);
    for (float t = 0; t < 180f; t += 0.25f) { foreach (var b in bs) fi.SetValue(b, false); yield return new WaitForSeconds(0.25f); } }
}

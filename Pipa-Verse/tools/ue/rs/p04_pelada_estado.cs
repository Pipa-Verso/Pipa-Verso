// 26/11/2026 (P04 SOLA DO APOIO): a pelada está de fato sendo JOGADA? "@ARG@" = qualquer coisa. Só lê.
// PeladaPES: Comecar() (PeladaPES.cs:306, jogador na Vila e de dia) -> "entrando" (os 6 vão a pé até o lugar, até 90 s, PeladaPES.cs:272)
// -> jogo (entrando = false). Devolve: PARTIDA=<True se Jogando e não entrando>; ENTRANDO=<bool>; JOGANDO=<n com clipe do PES tocando>;
// PRIMEIRO=<nome de quem toca corrida/chute/passe, senão o primeiro que joga>; <nome>:<pasta/clipe do PES> ...
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    var pel = PipaVerse.FutebolPES.PeladaPES.Instancia; bool jogando = pel != null && pel.Jogando, entrando = false;
    if (pel != null) { var f = pel.GetType().GetField("entrando", B); if (f != null) entrando = (bool)f.GetValue(pel); }
    int jog = 0; string primeiro = "", movendo = "", det = "";
    foreach (var t in Object.FindObjectsByType<PipaVerse.FutebolPES.TocadorPES>(FindObjectsSortMode.None)) {
      if (t == null) continue; var p = t.GetComponent<PipaVerse.Personagem>() ?? t.GetComponentInChildren<PipaVerse.Personagem>(); string nome = p != null ? p.name : t.name;
      bool on = t.isActiveAndEnabled && t.TocandoPES; string clipe = on && t.Atual != null ? (t.Atual.pasta ?? "") + "/" + (t.Atual.nome ?? "") : "parado";
      if (on) { jog++; if (primeiro == "") primeiro = nome; var c = clipe.ToLowerInvariant(); if (movendo == "" && (c.Contains("corr") || c.Contains("chut") || c.Contains("pass") || c.Contains("drib") || c.Contains("cond"))) movendo = nome; }
      det += nome + ":" + clipe + " ";
    }
    return "PARTIDA=" + (jogando && !entrando) + "; ENTRANDO=" + entrando + "; JOGANDO=" + jog + "; PRIMEIRO=" + (movendo != "" ? movendo : primeiro) + "; " + det;
  }
}

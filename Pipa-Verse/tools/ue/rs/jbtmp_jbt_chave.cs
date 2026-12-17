// 26/11/2026 (ANDAR_NPCS): liga/desliga SÓ NESTE PLAY uma chave estática bool do jogo. NavegacaoNpc.FugaComoJogador=1 = "<Tipo>.<Campo>=0|1 [...]"
// (ex.: "NavegacaoNpc.RitmoFugaPelaNatural=0"). O tipo é achado pelo nome no assembly do jogo. Não grava nada.
// Se a chave não existir devolve "SEM A CHAVE <nome>" — o roteiro não conclui nada (teria medido o mesmo estado duas vezes).
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "NavegacaoNpc.FugaComoJogador=1";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string r = "";
    foreach (var par in ARG.Split(' ')) { var kv = par.Split('='); if (kv.Length != 2) continue; var tc = kv[0].Split('.'); if (tc.Length != 2) continue;
      var t = typeof(PipaVerse.Personagem).Assembly.GetTypes().FirstOrDefault(x => x.Name == tc[0]); if (t == null) return "SEM A CHAVE " + kv[0] + " (tipo não achado)";
      var f = t.GetField(tc[1], BindingFlags.Public | BindingFlags.Static); if (f == null || f.FieldType != typeof(bool)) return "SEM A CHAVE " + kv[0];
      f.SetValue(null, kv[1] == "1"); r += (r == "" ? "" : ", ") + kv[0] + "=" + f.GetValue(null); }
    return r == "" ? "uso: Tipo.Campo=0|1 ..." : "chaves: " + r;
  }
}

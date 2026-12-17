using UnityEngine;
// P04_PELE_BRACO (25/11): liga/desliga as cópias de NPC dos clipes/pose de empinar (PipaVerse.ClipesPipaNpc.Ativo) — "0" = originais
// (foto ANTES), "1" = cópias de braço aberto (DEPOIS). Só para a rodada de medida; o padrão do jogo é ligado.
public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.ClipesPipaNpc, Assembly-CSharp"); if (t == null) return "ClipesPipaNpc não existe (aplicar9 não compilou?)";
  var f = t.GetField("Ativo"); f.SetValue(null, "@ARG@" == "1"); return "ClipesPipaNpc.Ativo=" + f.GetValue(null);
} }

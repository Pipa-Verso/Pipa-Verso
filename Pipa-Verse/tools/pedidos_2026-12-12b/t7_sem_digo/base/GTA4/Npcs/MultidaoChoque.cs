using UnityEngine;

namespace PipaVerse.GTA4
{
    // EXE-01 (CDummyTask_Flee / _ShockingEventWatch) + NPC-13 (multidão em camadas): a multidão VAT de 5 mil não tem cabeça nem
    // corrida — a única reação possível sem animação nova é DAR MEIA-VOLTA e se afastar andando de um evento forte.
    // O MultidaoCidade lê MultidaoChoque.Atual(...) a cada quadro e passa para o job Passo (alteração descrita em importar/03_npcs.md).
    public static class MultidaoChoque
    {
        // Só eventos fortes viram meia-volta na multidão (prioridade ≥ briga 44: briga, tiro, explosão, atropelamento grave, fogo perto).
        public static int PrioridadeMinima = 44;

        // Evento mais forte vivo: centro e raio² (0 = nenhum). O raio é o maior entre visão e som, limitado a 60 m.
        public static void Atual(out Vector3 centro, out float raio2)
        {
            centro = Vector3.zero; raio2 = 0f;
            var l = EventosUrbanos.Ativos; int melhor = -1;
            for (int i = 0; i < l.Count; i++)
            {
                var e = l[i];
                if (e.prioridade < PrioridadeMinima && e.tipo != TipoEvento.Fogo && e.tipo != TipoEvento.Rojao) continue;
                if (melhor < 0 || EventosUrbanos.Vence(e, l[melhor])) melhor = i;
            }
            if (melhor < 0) return;
            var m = l[melhor];
            float r = Mathf.Min(60f, Mathf.Max(m.raioVisual, m.raioSom * 0.6f));
            centro = m.posicao; raio2 = r * r;
        }
    }
}

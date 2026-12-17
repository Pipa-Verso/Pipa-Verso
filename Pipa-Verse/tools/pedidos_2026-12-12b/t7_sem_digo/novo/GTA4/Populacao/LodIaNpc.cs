using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// EXE-22: pedestre "dummy" (CDummyPed / CDummyTask_* do GTA IV) — LOD de IA para morador longe.
    /// O LodPersonagens já cuida do VISUAL (rosto, pose, animator). Aqui é a IA:
    ///  • perto (≤ <see cref="perto"/> m): IA completa;
    ///  • dummy (&gt; perto, ou fora da vista &gt; <see cref="foraDaVista"/> m): VidaNpc desligada (a percepção do jogador a cada 0,2 s
    ///    não serve para nada longe), desvio local do NavMeshAgent em qualidade baixa, prioridade de desvio alta (os de perto mandam);
    ///  • muito longe (&gt; <see cref="longe"/> m): desvio local desligado (só segue o caminho).
    /// Ninguém some e nada é apagado; volta tudo como estava ao chegar perto. Só religa o que ESTE componente desligou.
    /// As 8 tarefas do modo dummy do GTA (andar, parar, fugir, morto, ferido, animação, cenário parado, olhar choque) já são o que
    /// os moradores fazem pela NavegacaoNpc/AgendaNpc/OcupanteCenario — o dummy só não percebe o jogador.
    /// </summary>
    public class LodIaNpc : MonoBehaviour
    {
        public enum TarefaDummy { Andar, Parar, Fugir, Morto, Ferido, Animacao, CenarioParado, OlharChoque }
        public float perto = 60f, foraDaVista = 35f, longe = 150f;
        public float intervalo = 0.5f;
        public static int Dummies, MuitoLonge;                    // para teste

        class Item { public VidaNpc vida; public NavMeshAgent ag; public ObstacleAvoidanceType avOriginal; public int prioOriginal; public int nivel; public bool vidaDesligadaPorMim; }
        readonly Dictionary<AgendaNpc, Item> itens = new Dictionary<AgendaNpc, Item>();
        float proximo;

        /// <summary>Tarefa equivalente do modo dummy (para depuração).</summary>
        public static TarefaDummy TarefaDe(AgendaNpc ag)
        {
            if (ag.GetComponent<OcupanteCenario>() != null) return TarefaDummy.CenarioParado;
            var r = ag.GetComponent<ReacaoNpc>(); if (r != null && r.Ativo) return TarefaDummy.OlharChoque;
            var nav = ag.GetComponent<NavegacaoNpc>();
            return nav != null && nav.Velocidade.sqrMagnitude > 0.04f ? TarefaDummy.Andar : ag.Ocupada ? TarefaDummy.Animacao : TarefaDummy.Parar;
        }

        void Update()
        {
            if (Time.time < proximo) return;
            proximo = Time.time + intervalo;
            var olho = VistaCamera.Olho; int dummies = 0, muito = 0;
            foreach (var ag in ControleMorador.Todos())
            {
                if (ag == null) continue;
                if (!itens.TryGetValue(ag, out var it))
                {
                    it = new Item { vida = ag.GetComponent<VidaNpc>(), ag = ag.GetComponent<NavMeshAgent>() };
                    if (it.ag != null) { it.avOriginal = it.ag.obstacleAvoidanceType; it.prioOriginal = it.ag.avoidancePriority; }
                    itens[ag] = it;
                }
                if (it.ag == null) it.ag = ag.GetComponent<NavMeshAgent>();
                if (it.ag != null && it.nivel == 0) { it.avOriginal = it.ag.obstacleAvoidanceType; it.prioOriginal = it.ag.avoidancePriority; }
                float d = (ag.transform.position - olho).magnitude;
                bool escondido = VistaCamera.Escondido(ag.transform.position, foraDaVista);
                int nivel = d > longe ? 2 : (d > perto || (escondido && d > foraDaVista)) ? 1 : 0;
                // recolhido / dentro de casa: quem cuida da VidaNpc é a agenda ou o regulador
                bool foraDaRua = ag.GetComponent<ControleMorador.Recolhido>() != null || (ag.enabled && ag.Escondido);
                Aplicar(ag, it, foraDaRua ? 0 : nivel, foraDaRua);
                if (it.nivel >= 1) dummies++; if (it.nivel == 2) muito++;
            }
            Dummies = dummies; MuitoLonge = muito;
        }

        void Aplicar(AgendaNpc ag, Item it, int nivel, bool foraDaRua)
        {
            // VidaNpc: desliga no dummy, religa só o que eu desliguei
            if (it.vida != null)
            {
                if (nivel >= 1 && it.vida.enabled && !it.vida.Conversando) { it.vida.enabled = false; it.vidaDesligadaPorMim = true; }
                else if (nivel == 0 && it.vidaDesligadaPorMim) { if (!foraDaRua) it.vida.enabled = true; it.vidaDesligadaPorMim = false; }
            }
            if (it.ag != null && it.ag.enabled && nivel != it.nivel)
            {
                it.ag.obstacleAvoidanceType = nivel == 0 ? it.avOriginal : nivel == 1 ? ObstacleAvoidanceType.LowQualityObstacleAvoidance : ObstacleAvoidanceType.NoObstacleAvoidance;
                it.ag.avoidancePriority = nivel == 0 ? it.prioOriginal : 90;
            }
            it.nivel = nivel;
        }
    }
}

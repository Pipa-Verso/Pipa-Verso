using UnityEngine;

namespace PipaVerse.GTA4
{
    // NPC-24 (Ambient.dat SetTiming_Wander(8,0; 0,1; 0,3)): a cada ~8 s de caminhada um "idle" com gesto JÁ APROVADO (celular, gesticular);
    //          10 % param para ele; 30 % são "de adereço" (usam mais o celular). Sem animação nova: só os gestos do GestosNpc.
    // NPC-25 / EXE-05: quem passa perto de um PontoCenario livre (no horário, com vaga) pode ser atraído (Prob).
    // NPC-26: (b) celular andando para quem tem o hábito (phoneuser); (c) discussão entre dois que têm "Discute" (argue).
    // Chuva (WaitForDryWeather 236 / GoToShelterAndWait 959): quando AmbienteNpc.Chovendo = true, vai para o PontoCenario Abrigo mais perto.
    [DefaultExecutionOrder(70)]
    public class AmbienteNpc : MonoBehaviour
    {
        // Gancho do clima: quem tiver chuva no jogo liga isto (não há sistema de chuva hoje).
        public static bool Chovendo;

        CerebroNpc cerebro; float proxIdle, proxAtrator, proxDiscussao; bool comAdereco; bool iniciado;

        void Start() { cerebro = GetComponent<CerebroNpc>(); }

        void Update()
        {
            if (cerebro == null) { cerebro = GetComponent<CerebroNpc>(); if (cerebro == null) return; }
            var c = cerebro.Contexto; if (c == null) return;
            if (!iniciado)
            {
                iniciado = true;
                comAdereco = c.rnd.NextDouble() < c.par.chanceAdereco;                    // 30 % "nascem com adereço"
                proxIdle = Time.time + c.Aleatorio(2f, c.par.intervaloIdle);
                proxAtrator = Time.time + c.Aleatorio(2f, 6f);
                proxDiscussao = Time.time + c.Aleatorio(10f, 30f);
            }
            if (!cerebro.Livre) return;
            bool emGrupo = c.grupo != null && c.grupo.isActiveAndEnabled;
            bool agendaFazendo = c.agenda != null && c.agenda.Ocupada;

            // chuva: abrigo (959)
            if (Chovendo && Time.time >= proxAtrator && !agendaFazendo)
            {
                proxAtrator = Time.time + 4f;
                var ab = PontoCenario.Achar(cerebro, transform.position, true);
                if (ab != null) { cerebro.Tentar(new TUsarCenario(ab, cerebro), 3); return; }
            }

            // atratores (NPC-25)
            if (Time.time >= proxAtrator && !emGrupo && !agendaFazendo && c.PodeAndar)
            {
                proxAtrator = Time.time + c.Aleatorio(3f, 6f);
                var p = PontoCenario.Achar(cerebro, transform.position, false);
                if (p != null && c.rnd.NextDouble() < p.probabilidade * (p.tipo == PontoCenario.Tipo.Grupo ? 0.4f + c.pers.soc * 0.6f : 1f))
                { cerebro.Tentar(new TUsarCenario(p, cerebro), 2); return; }
            }

            // idle andando (NPC-24 / NPC-26b)
            if (Time.time >= proxIdle)
            {
                proxIdle = Time.time + c.par.intervaloIdle * c.Aleatorio(0.75f, 1.25f);
                bool andando = c.nav != null && c.nav.Velocidade.sqrMagnitude > 0.04f;
                if (andando && c.gestos != null && c.gestos.Livre && !Chovendo)   // celular nunca na chuva (Ambient.dat)
                {
                    float chance = c.pers.Tem(Habitos.Celular) ? (comAdereco ? 0.5f : 0.25f) : 0.03f;
                    if (c.rnd.NextDouble() < chance)
                    {
                        if (c.rnd.NextDouble() < c.par.chancePararIdle) cerebro.Tentar(new TGesto(IdTarefa.UsarCelular, Gestos.Celular, c.Aleatorio(6f, 12f)), 1);
                        else Gestos.Tocar(c.gestos, Gestos.Celular, c.Aleatorio(15f, 30f));   // LoopCount 3 ≈ 15–30 s andando
                    }
                }
            }

            // discussão entre dois (NPC-26c, flag argue)
            if (Time.time >= proxDiscussao && c.pers.Tem(Habitos.Discute) && !emGrupo && !agendaFazendo)
            {
                proxDiscussao = Time.time + c.Aleatorio(20f, 40f);
                foreach (var o in CerebroNpc.Todos)
                {
                    if (o == null || o == cerebro || !o.Livre || o.Personalidade == null) continue;
                    if ((o.transform.position - transform.position).sqrMagnitude > 3f * 3f) continue;
                    if (!o.Personalidade.Tem(Habitos.Discute) && o.Personalidade.pav < 0.6f) continue;
                    if (c.rnd.NextDouble() > 0.15) break;
                    float dur = c.Aleatorio(8f, 12f);
                    cerebro.Tentar(new TDiscutir(o.transform, dur, true), 2);
                    o.Tentar(new TDiscutir(transform, dur, false), 2);
                    break;
                }
            }
        }
    }

    // NPC-26c: dois moradores discutindo (balões de reclamar/xingar alternados + Gesticular). Pausa com qualquer evento maior.
    public class TDiscutir : TarefaNpc
    {
        public override IdTarefa Id => IdTarefa.Conversa;
        readonly Transform outro; readonly float dur; float proxFala;
        public TDiscutir(Transform outro, float dur, bool comeca) { this.outro = outro; this.dur = dur; proxFala = comeca ? 0f : 2.2f; }
        public override void Iniciar(ContextoNpc c) { base.Iniciar(c); c.Parar(); proxFala += c.Agora; }
        public override EstadoTarefa Atualizar(ContextoNpc c, float dt)
        {
            if (outro == null) return EstadoTarefa.Concluida;
            var p = outro.position; c.VirarPara(p, dt); c.olharPara = p + Vector3.up * 1.45f;
            if (c.Agora >= proxFala)
            {
                proxFala = c.Agora + 4.4f;
                var f = c.vida?.ficha?.falas;
                string t = Decorrido(c) > dur * 0.5f ? c.Uma(f?.xingar) ?? c.Uma(f?.reclamar) : c.Uma(f?.reclamar);
                if (c.Falar(t, true, 2.4f)) c.Gesto(Gestos.Gesticular, 2.4f);
            }
            return Decorrido(c) >= dur ? EstadoTarefa.Concluida : EstadoTarefa.Rodando;
        }
    }
}

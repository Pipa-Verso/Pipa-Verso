using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Ponte entre a luta GTA IV (LutadorGTA, tabela, IA) e os scripts que já tocam as poses aprovadas
    /// (Golpes.cs do jogador, RevideNpc.cs e ReacaoNpc.cs dos moradores). Todas as chamadas aqui são as que o
    /// arquivo tools/gta4/importar/04_luta_armas.md manda acrescentar nesses scripts. Sem LutadorGTA no objeto,
    /// cada método devolve o comportamento antigo (null / Acertou / 1×), então nada quebra se faltar montagem.
    /// </summary>
    public static class PonteLuta
    {
        /// <summary>LUT-25: hit-stop no atacante (1–2 quadros a 30 q/s).</summary>
        public const float HIT_STOP = 2f / 30f, HIT_STOP_FORTE = 3f / 30f;

        /// <summary>O LutadorGTA do objeto; 'criar' monta LutadorGTA + VidaLuta (+ IALutaNpc se não for o jogador).</summary>
        public static LutadorGTA De(GameObject g, bool criar = true)
        {
            if (g == null) return null;
            var l = g.GetComponent<LutadorGTA>();
            if (l != null || !criar) return l;
            bool jogador = g.GetComponent("Jogador") != null;
            if (!jogador && g.GetComponent<IALutaNpc>() == null) { l = g.AddComponent<LutadorGTA>(); g.AddComponent<IALutaNpc>(); return g.GetComponent<LutadorGTA>(); }
            return g.AddComponent<LutadorGTA>();
        }

        // ------------------------------------------------------------------ jogador (Golpes.cs)
        /// <summary>
        /// LUT-01/02/04/06/15: qual golpe aprovado sai para o botão do jogador (distância, combo pelo recoil, correndo, trava).
        /// null = sem LutadorGTA ou nenhuma ação: o Golpes usa a sequência antiga.
        /// </summary>
        public static string ClipeDoJogador(GameObject jogador, BotaoLuta botao, bool correndo)
        {
            var l = De(jogador, false);
            if (l == null) return null;
            l.Correndo = correndo;
            l.Entrada?.Registrar(botao);
            var r = l.Pedir(botao, null, EstadoBotao.Apertado, -1f, false);
            return r != null && !string.IsNullOrEmpty(r.clipe) && r.tipo != TipoResultado.Bloqueio && r.tipo != TipoResultado.Esquiva ? r.clipe : null;
        }

        /// <summary>A pose do golpe começou (jogador e NPC): sincroniza o tempo do LutadorGTA com a pose.</summary>
        public static void ComecouGolpe(GameObject g, string clipe) => De(g, false)?.Comecou(clipe);

        /// <summary>O golpe atual é só do tronco (LUT-15 soco correndo).</summary>
        public static bool SoTronco(GameObject g) { var l = De(g, false); return l != null && l.Atual != null && l.Atual.somenteTronco; }

        /// <summary>Velocidade para avançar o quadro do golpe (playback × cansaço × grogue × golpe final). 1 sem LutadorGTA.</summary>
        public static float Velocidade(GameObject g) { var l = De(g, false); return l != null && l.Estado == EstadoLuta.Atacando ? l.VelocidadeAtual : 1f; }

        /// <summary>O clipe do golpe chegou ao fim (Golpes/RevideNpc).</summary>
        public static void FimDoGolpe(GameObject g) => De(g, false)?.TerminouClipe();

        /// <summary>A reação (cambalear/cair) terminou.</summary>
        public static void FimDaReacao(GameObject g) => De(g, false)?.FimDaReacao();

        /// <summary>O jogador está segurando a guarda (LUT-11): o Golpes mostra pose_kb_guarda em laço.</summary>
        public static bool Bloqueando(GameObject g) { var l = De(g, false); return l != null && l.Estado == EstadoLuta.Bloqueando; }

        /// <summary>A esquiva do jogador está aberta (o golpe do NPC vai errar).</summary>
        public static bool Esquivando(GameObject g) { var l = De(g, false); return l != null && (l.Estado == EstadoLuta.Esquivando || l.Estado == EstadoLuta.JanelaContra); }

        // ------------------------------------------------------------------ acerto (os dois lados)
        /// <summary>
        /// A ponta do golpe de 'atacante' encostou em 'vitima' (CorpoLuta.Contato já conferiu). Aplica bloqueio/esquiva,
        /// dano, atordoamento, nocaute, tremor, vibração, eventos e o gancho de ragdoll (IReceptorImpacto).
        /// O chamador toca a reação conforme o desfecho: Acertou/Atordoou → cambalear; Nocaute → cair;
        /// Bloqueou → guarda (sem dano); Esquivou → nada (o golpe passa no vazio).
        /// </summary>
        public static DesfechoAcerto Acerto(GameObject atacante, GameObject vitima, string clipe, Vector3 ponto, string regiao)
        {
            var la = De(atacante); var lv = De(vitima);
            if (la == null || lv == null) return DesfechoAcerto.Acertou;
            var r = la.Atual != null && la.Atual.clipe == clipe ? la.Atual : la.ResultadoPorClipe(clipe);
            if (r == null) return DesfechoAcerto.Acertou;
            if (la.AlvoAtual == null) la.AlvoAtual = lv;
            var d = lv.ReceberGolpe(la, r, ponto, regiao, out var info);
            bool jogadorNoLance = la.EhJogador || lv.EhJogador;
            if (d == DesfechoAcerto.Esquivou) return d;
            if (jogadorNoLance) ImpactoLuta.Tocar(r, d == DesfechoAcerto.Bloqueou, la.Arma, lv.EhJogador ? 1f : 0.6f);
            if (d == DesfechoAcerto.Bloqueou) return d;
            // gancho do ragdoll ativo (outra frente: GTA4\Corpo\CorpoAtivo)
            var dir = vitima.transform.position - atacante.transform.position; dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : atacante.transform.forward;
            var forca = dir * r.empurrao * 100f + Vector3.up * (r.forte ? 20f : 0f);
            // 19/11/2026 (T21, Eduardo: "o NPC tá caindo muito rápido no chão, tá sem reação, quando levanta fica flutuando"): na briga o
            // morador reage com as animações APROVADAS (ReacaoNpc: cambaleia no 1º/2º golpe, cai no 3º/nocaute, levanta e revida). O corpo
            // físico daqui derrubava o morador já no 1º jab (medido no Play: 0,78 s até o chão) e, ocupado, impedia a ReacaoNpc.
            if (lv.EhJogador && vitima.GetComponent<PipaVerse.Golpes>() != null && d != DesfechoAcerto.Nocaute) return d;   // jogador: Golpes.Apanhar (cambalear aprovado), sem o corpo físico — ele devolvia "congelado" ao jogador no fim (jogador travado sem bater)
            if (ReacaoAnimada(vitima)) { if (d == DesfechoAcerto.Atordoou || lv.Vida.Atordoado) PipaVerse.ObjetosNaBriga.De(vitima).Apanhou(atacante.transform.position); if (d == DesfechoAcerto.Nocaute) vitima.GetComponent<PipaVerse.ReacaoNpc>()?.Derrubar(atacante.transform.position); return d; }
            foreach (var rec in vitima.GetComponentsInChildren<IReceptorImpacto>())
            {
                rec.ReceberImpacto(ponto, forca, regiao ?? "peito");
                if (d == DesfechoAcerto.Nocaute || info.preferirRagdoll && r.derrubar) rec.Derrubar();
            }
            if (d == DesfechoAcerto.Nocaute) vitima.SendMessage("Derrubar", atacante.transform.position, SendMessageOptions.DontRequireReceiver);   // ReacaoNpc.Derrubar (importação)
            if (d == DesfechoAcerto.Atordoou || lv.Vida.Atordoado) PipaVerse.ObjetosNaBriga.De(vitima).Apanhou(atacante.transform.position);   // LUT-21: larga o que segura
            return d;
        }

        /// <summary>
        /// 19/11/2026 (T21): golpe de briga num MORADOR que tem as reações aprovadas (ReacaoNpc.PodeReagir) — cambalear/cair/levantar
        /// animados, sem o corpo físico (que segue para atropelamento, empurrão de carro, queda alta, explosão). O jogador não entra.
        /// </summary>
        public static bool ReacaoAnimada(GameObject vitima)
        {
            if (vitima == null || vitima.GetComponent("Jogador") != null) return false;
            var m = vitima.GetComponent<PipaVerse.Morador>(); if (m == null) return false;
            var re = vitima.GetComponent<PipaVerse.ReacaoNpc>() ?? vitima.AddComponent<PipaVerse.ReacaoNpc>();
            return re.PodeReagir;
        }

        /// <summary>ARM-04: objeto arremessado acertou alguém.</summary>
        public static void AcertoDeObjeto(GameObject dono, LutadorGTA vitima, ResultadoLuta r, Vector3 ponto)
        {
            var la = De(dono);
            var d = vitima.ReceberGolpe(la, r, ponto, "peito", out _);
            if (d == DesfechoAcerto.Acertou || d == DesfechoAcerto.Atordoou)
            {
                var rn = vitima.GetComponent<PipaVerse.ReacaoNpc>();
                if (rn != null && dono != null) rn.Atingir(dono.transform.position);
            }
            if (la != null && la.EhJogador) ImpactoLuta.Tocar(r, false, TabelaArmas.Padrao.Por("Objeto"), 0.4f);
        }

        /// <summary>LUT-25: quanto o atacante congela no impacto.</summary>
        public static float ParadaNoImpacto(DesfechoAcerto d, GameObject atacante)
        {
            if (d != DesfechoAcerto.Acertou && d != DesfechoAcerto.Atordoou && d != DesfechoAcerto.Nocaute) return 0f;
            var l = De(atacante, false);
            return l != null && l.Atual != null && l.Atual.forte ? HIT_STOP_FORTE : HIT_STOP;
        }

        // ------------------------------------------------------------------ NPC (RevideNpc.cs)
        /// <summary>IA de luta: o que o morador faz agora contra o jogador (LUT-17/18/19/20/26).</summary>
        public static DecisaoLuta DecidirNpc(GameObject npc, GameObject alvo)
        {
            var l = De(npc); var ia = npc.GetComponent<IALutaNpc>();
            var la = De(alvo);
            if (l == null || ia == null || la == null) return new DecisaoLuta { tipo = TipoDecisao.Atacar, velocidade = 1f };
            var dec = ia.Decidir(la);
            if (dec.tipo == TipoDecisao.Empurrar) Empurrao(l, la);
            return dec;
        }

        /// <summary>Pausa em guarda depois do golpe do NPC (LUT-19).</summary>
        public static float PausaNpc(GameObject npc, bool acertou)
        {
            var ia = npc != null ? npc.GetComponent<IALutaNpc>() : null;
            return ia != null ? ia.PausaDepoisDoGolpe(acertou) : (acertou ? 0.8f + Random.value * 0.7f : 0.25f + Random.value * 0.45f) * RitmoLuta.MultPausaIA;
        }

        /// <summary>LUT-17 / LUT-15: empurrão (shove) sem dano, 0,4 de momento; a vítima é afastada.</summary>
        static void Empurrao(LutadorGTA de, LutadorGTA em)
        {
            var dir = em.transform.position - de.transform.position; dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : de.transform.forward;
            em.Empurrar(dir * 0.4f);
            EventosUrbanos.Anunciar(TipoEvento.Empurrado, em.transform.position, de.gameObject, em.gameObject);
        }
    }
}

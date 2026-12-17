using System.Collections;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 — M01 "Relô de cinco" (documento "Tutorial e Missões do Otávio"): o Otávio empinando na Vila chama para um relô.
    /// Aceitou: sessão de duelo isolada, só o jogador e o Otávio (a pipa do jogador sai do combate da molecada; o combate do duelo é
    /// só entre as duas pipas) e o ponto do encontro fica guardado para a volta. Melhor de cinco: corte válido = ponto de quem cortou
    /// e fim da rodada; cada rodada recoloca as pipas e as condições; o placar fica na tela e acaba em 3. Corte simultâneo ou rodada
    /// sem corte válido = a rodada vale de novo, sem ponto. O Otávio joga no perfil Fácil com tudo nível 1 (linha, carretel de 50 m,
    /// pipa): defende, tenta cortar uma linha exposta e deixa brechas perceptíveis (IaDueloPipa). Venceu: fim da sessão, prêmio e a
    /// M02 liberada. Perdeu: volta ao encontro com revanche. Saiu no meio: volta ao encontro e a M01 fica disponível com o placar zerado.
    /// Sem prêmio por tentativa perdida ou abandonada; corte do duelo não cobra linha nem vira pipa caída (RodaSemPerdaDeCorte).
    /// As falas reagem ao que acontece de verdade, variam e não seguram o controle (balão em cima da cabeça); a fala do resultado
    /// tem prioridade sobre a do corte/placar.
    ///
    /// Ambiente de teste (editor ou build de desenvolvimento): F9 abre o seletor dos 5 perfis da IA e começa um duelo de teste com o
    /// Otávio ali mesmo (sem prêmio, sem mexer no progresso); o resumo da IA vai para o Console.
    /// </summary>
    public partial class Jogo
    {
        bool dueloAtivo, dueloTeste;
        CombateLinha combateRoda = new CombateLinha();
        readonly Pipa[] dueloPipas = new Pipa[2];
        bool dueloCortouJogador, dueloCortouOtavio, dueloPorBaixo;
        bool dueloPodiaCortar, dueloPodiaSerCortada;
        int dueloFalaCorte;
        const float RODADA_MAX = 75f, DUELO_AVISO = 50f, DUELO_LONGE = 70f;

        IEnumerator MissaoDuelo() => Duelo(RodaVila.Perfis[RodaVila.PERFIL_FACIL], false);

        IEnumerator Duelo(RodaVila.PerfilIa perfil, bool teste)
        {
            var r = RV;
            if (otavio == null || otavioRival == null) { FimMissaoRoda(); yield break; }
            var encontro = otavio.transform.position;
            if (!teste) { r.pontoDuelo = encontro; r.temPontoDuelo = true; estado.Salvar(); }
            AreaRoda(encontro, 0f);   // a saída do duelo é conferida aqui (aviso e volta ao encontro)
            OtavioEmpinar(true);
            if (!teste) yield return FalarRoda(F(RodaVila.OTAVIO, RodaVila.M01_ACEITE));

            // a sessão: só as duas pipas; o Otávio nível 1 em tudo, no perfil pedido
            dueloAtivo = true; dueloTeste = teste;
            dueloPodiaCortar = pipa.canCutLines; dueloPodiaSerCortada = pipa.canBeCut;
            var k = otavioRival.kite;
            k.nivelLinha = 1; k.maxLine = 50f;
            k.ritmoAutomatico = true; k.frequenciaPuxoes = perfil.puxadas; k.requiresActivePull = false;
            otavioIa = new IaDueloPipa(otavioRival, perfil, encontro.GetHashCode() ^ Time.frameCount);
            otavioAlvo = pipa;
            int voce = 0, ele = 0, rodada = 0;
            bool falouDois = false;
            while (voce < 3 && ele < 3)
            {
                rodada++;
                // recoloca as pipas e as condições da rodada
                combateRoda = new CombateLinha();
                pipa.canCutLines = pipa.canBeCut = false; k.canCutLines = k.canBeCut = false;
                if (pipa.InWorld) { pipa.Sumir(); empinando = false; }
                k.Sumir(); otavioRival.esperarCeu = true;
                otavioIa.NovaRodada();
                hud.Objetivo($"Relô de cinco · {rodada}ª rodada · Você {voce} × {ele} Otávio", true);
                yield return new WaitForSeconds(0.6f);
                otavioRival.esperarCeu = false;   // o Otávio solta a dele
                yield return EsperarSoltarDuelo("Solte a pipa (F) · " + $"Você {voce} × {ele} Otávio");
                // as duas no ar: a rodada vale
                float sobe = 0f;
                while (sobe < 2.5f) { if (pipa.state == EstadoPipa.Voando && k.state == EstadoPipa.Voando) sobe += Time.deltaTime; yield return null; if (!ConferirSaidaDuelo(encontro)) yield break; }
                pipa.canCutLines = pipa.canBeCut = true; k.canCutLines = k.canBeCut = true;
                dueloCortouJogador = dueloCortouOtavio = false;
                hud.Objetivo($"Relô de cinco · Você {voce} × {ele} Otávio", true);
                float t = 0f; bool semCorte = false;
                while (!dueloCortouJogador && !dueloCortouOtavio)
                {
                    t += Time.deltaTime;
                    if (!ConferirSaidaDuelo(encontro)) yield break;
                    // guardou a pipa no meio: espera soltar de novo (não conta ponto)
                    if (!pipa.InWorld) yield return EsperarSoltarDuelo("Solte a pipa de novo (F)");
                    if (otavioIa.quasePegou)
                    {
                        otavioIa.quasePegou = false;
                        if (!BalaoOtavioFalando()) FalaSoltaOtavio(RodaVila.M01_ESCAPA);
                    }
                    if (t > RODADA_MAX) { semCorte = true; break; }
                    yield return null;
                }
                pipa.canCutLines = pipa.canBeCut = false; k.canCutLines = k.canBeCut = false;
                bool simultaneo = dueloCortouJogador && dueloCortouOtavio;
                if (semCorte || simultaneo)
                {
                    hud.Toast(simultaneo ? "Os dois cortaram juntos: a rodada vale de novo, sem ponto." : "Ninguém cortou: a rodada vale de novo, sem ponto.", "neutro", 3f);
                    rodada--;
                    yield return new WaitForSeconds(1.5f);
                    continue;
                }
                if (dueloCortouOtavio)
                {
                    voce++;
                    otavioRival.AoCortar(true);
                    hud.Toast($"Você cortou o Otávio! Você {voce} × {ele} Otávio", "bom", 2.5f);
                    // a fala do resultado tem prioridade: no 3º ponto fica só ela
                    if (voce < 3) FalaSoltaOtavio(dueloPorBaixo ? RodaVila.M01_CORTADO_POR_BAIXO : RodaVila.M01_CORTADO);
                }
                else
                {
                    ele++;
                    otavioRival.AoCortar(false);
                    hud.Toast($"O Otávio cortou a sua! Você {voce} × {ele} Otávio", "ruim", 2.5f);
                    if (ele < 3)
                    {
                        if (ele == 2 && !falouDois) { falouDois = true; FalaSoltaOtavio(RodaVila.M01_OTAVIO_DOIS); }
                        else FalaSoltaOtavio(FalaVariada(RodaVila.M01_OTAVIO_CORTA, ref dueloFalaCorte));
                    }
                }
                hud.Objetivo($"Relô de cinco · Você {voce} × {ele} Otávio", true);
                yield return new WaitForSeconds(2.5f);   // a cortada vai com o vento
            }
            // fim da sessão: as duas pipas recolhidas antes de soltar as regras de sempre
            if (pipa.InWorld) { pipa.Sumir(); empinando = false; }
            k.Sumir();
            bool venceu = voce >= 3;
            if (teste) Debug.Log($"[RodaVila] duelo de teste · perfil {perfil.nome} · você {voce} × {ele} Otávio · ataques {otavioIa.Ataques} defesas {otavioIa.Defesas} viradas {otavioIa.Viradas} brechas {otavioIa.Aberturas} antecipações {otavioIa.Antecipacoes}");
            FimDuelo();
            OtavioEmpinar(true);
            yield return FalarRoda(F(RodaVila.OTAVIO, venceu ? RodaVila.M01_JOGADOR_VENCE : RodaVila.M01_OTAVIO_VENCE));
            if (teste) { FimMissaoRoda(); MoverOtavio(PontoEncontroAtual(), RodaVila.Liberada(RV) == 1); yield break; }
            if (venceu) { yield return ConcluirMissaoRoda(1); yield break; }
            // perdeu: revanche quando quiser (o "!" volta no encontro); nada de prêmio
            r.emAndamento = false; r.objetivo = 0;
            SalvarProgressoRoda(1, true);
            FimMissaoRoda();
        }

        /// <summary>Sem pipa no ar: pede para soltar (conferindo a saída do duelo enquanto espera).</summary>
        IEnumerator EsperarSoltarDuelo(string objetivo)
        {
            hud.Objetivo(objetivo, true);
            while (!pipa.Active)
            {
                if (pipa.state == EstadoPipa.Cortada || pipa.state == EstadoPipa.Perdida) { pipa.Sumir(); empinando = false; }
                yield return null;
            }
        }

        /// <summary>Longe do encontro: avisa; mais longe, a sessão acaba, o jogador volta ao ponto do encontro e a M01 continua lá com
        /// o placar zerado (sem prêmio). Falso = o duelo acabou.</summary>
        bool ConferirSaidaDuelo(Vector3 encontro)
        {
            var d = jogador.Posicao - encontro; d.y = 0f;
            if (d.magnitude > DUELO_AVISO && Time.time >= avisoSaidaDuelo) { avisoSaidaDuelo = Time.time + 6f; hud.Toast("Volte para perto do Otávio, senão o relô acaba.", "neutro", 3f); }
            if (d.magnitude <= DUELO_LONGE && !DentroDeLoja) return true;
            bool teste = dueloTeste;
            if (pipa.InWorld) { pipa.Sumir(); empinando = false; }
            if (otavioRival != null) otavioRival.kite.Sumir();
            if (!DentroDeLoja) jogador.Teleportar(NoNavMesh(encontro + (jogador.Posicao - encontro).normalized * 4f, 4f));
            var r = RV;
            if (!teste) { r.emAndamento = false; r.objetivo = 0; SalvarProgressoRoda(1, true); }
            hud.Toast("Você saiu do relô. Fale com o Otávio para tentar de novo (o placar volta a zero).", "neutro", 4.5f);
            FimMissaoRoda();
            OtavioEmpinar(true);
            rodaCo = null;
            return false;
        }
        float avisoSaidaDuelo;

        /// <summary>Combate só entre a pipa do jogador e a do Otávio (chamado pelo PilotarOtavio a cada quadro do duelo).</summary>
        void PassoCombateDuelo(float dt)
        {
            if (otavioRival == null) return;
            dueloPipas[0] = pipa; dueloPipas[1] = otavioRival.kite;
            foreach (var e in combateRoda.Update(dt, dueloPipas))
            {
                if (!e.corte || e.loser == null) continue;
                Audio.SomPlim.Tocar();
                if (e.loser == pipa) dueloCortouJogador = true;
                else if (e.loser == otavioRival.kite)
                {
                    dueloCortouOtavio = true;
                    // "por baixo": a pipa do jogador estava mais baixa que a dele na hora do corte
                    dueloPorBaixo = e.winner != null && e.winner.position.y < e.loser.position.y - 0.5f;
                }
            }
        }

        /// <summary>Fim do duelo (vitória, derrota, saída, teste): as regras de sempre voltam para a pipa do jogador.</summary>
        void FimDuelo()
        {
            if (!dueloAtivo) return;
            dueloAtivo = false; dueloTeste = false;
            pipa.canCutLines = dueloPodiaCortar; pipa.canBeCut = dueloPodiaSerCortada;
            otavioIa = null; otavioAlvo = null;
            if (otavioRival != null)
            {
                var k = otavioRival.kite;
                k.canCutLines = k.canBeCut = false;
                otavioRival.esperarCeu = false;
                otavioRival.alvoCerebro = null; otavioRival.cacaCerebro = null; otavioRival.firmezaCerebro = -1f; otavioRival.linhaCerebro = 0; otavioRival.bicoNaVelocidade = false;
            }
            hud.Objetivo("", false);
        }

        bool BalaoOtavioFalando() => otavio != null && UI.BalaoCartoon.Falando(otavio.transform);

        /// <summary>Reação que se repete varia: alterna entre as falas da mesma situação.</summary>
        static string FalaVariada(string[] falas, ref int i)
        {
            if (falas == null || falas.Length == 0) return null;
            i = (i + 1) % falas.Length;
            return falas[i];
        }

        // ---------------------------------------------------------------- ambiente de teste: seletor dos 5 perfis (F9)
        void AtualizarSeletorPerfil()
        {
            if (!(Application.isEditor || Debug.isDebugBuild)) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || !kb.f9Key.wasPressedThisFrame) return;
            if (tela != TelaDemo.Jogo || emPrologo || rodaMissao != 0 || dialogo.Ativo || EscolhaUI.AlgumaAtiva || tutorialDigoAtivo) return;
            var nomes = new string[RodaVila.Perfis.Length];
            for (int i = 0; i < nomes.Length; i++) nomes[i] = RodaVila.Perfis[i].nome;
            EscolhaRoda().Perguntar("Teste", "Perfil da IA do Otávio (duelo de teste, sem prêmio)", nomes, k =>
            {
                if (k < 0 || k >= RodaVila.Perfis.Length) return;
                if (otavio == null) CriarOtavio(jogador.Posicao + jogador.transform.forward * 6f, false);
                else MoverOtavio(jogador.Posicao + jogador.transform.right * 6f, false);
                if (otavio == null) return;
                rodaMissao = 1;
                if (missao != null) missao.jogadorForaDoCombate = true;
                rodaCo = StartCoroutine(RodarMissaoRoda(Duelo(RodaVila.Perfis[k], true)));
            });
        }
    }
}

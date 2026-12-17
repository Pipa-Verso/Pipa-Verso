using System.Collections;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 (documento "Tutorial e Missões do Otávio", Tutorial): o tutorial curto do Digo, fora da numeração das missões,
    /// no lugar da antiga introdução (a pergunta do fim do Prólogo que levava ao Capítulo 1):
    ///  1) o jogador fala com o Digo (E) e o Digo leva até um lugar aberto perto (a Pracinha); o treino todo é lá;
    ///  2) soltar com o vento: só avança quando a pipa sobe de verdade;
    ///  3) dar linha (clique direito) e puxar (clique esquerdo): uma dica por vez, com os controles da plataforma (teclado e mouse,
    ///     controle ou toque), e cada uma avança quando a ação faz efeito;
    ///  4) virar o bico e a linha bamba × esticada. Caiu: mostra a ação que serve para o estado dela agora (puxar de volta ou soltar de
    ///     novo) e repete o passo pendente ali mesmo — nunca pede para derrubar a pipa de propósito;
    ///  5) a fala final do Digo e o jogo livre na hora, no mesmo lugar (sem duelo obrigatório). A M01 do Otávio fica liberada.
    /// Save antigo que já tinha o jogo livre: o treino fica com o Digo ("E  treinar a pipa com o Digo"), opcional, sem travar nada.
    /// No treino ninguém corta a pipa do jogador e a molecada fica de fora (Missao.jogadorForaDoCombate).
    /// </summary>
    public partial class Jogo
    {
        bool tutorialDigoAtivo;
        Coroutine tutorialCo;
        Interativo falarDigoTutorial;
        bool tutorialOpcionalAgora, pipaPodiaSerCortada;
        const float TUTORIAL_LONGE = 80f;

        /// <summary>Fim do Prólogo (ou save parado logo depois dele): o Digo espera o jogador falar com ele.</summary>
        void OferecerTutorialDigo()
        {
            var r = RV;
            if (r != null && !r.iniciado) RodaVila.Migrar(estado);
            var d = missao != null ? missao.digo : null;
            if (ModoJogo.Online || d == null)
            {
                // sem o Digo (online, decisão de 01/12/2026): o treino não acontece e o arco começa na M01
                if (r != null) { RodaVila.ConcluirTutorial(r); estado.introConcluida = true; estado.Salvar(); }
                return;
            }
            d.gameObject.SetActive(true);
            d.travaAnim = false;
            d.OlharPara(jogador.Posicao);
            hud.Objetivo("Fale com o Digo", true);
            CriarFalaDigo("falar com o Digo", false);
        }

        void CriarFalaDigo(string rotulo, bool opcional)
        {
            var d = missao != null ? missao.digo : null;
            if (d == null) return;
            if (falarDigoTutorial != null) Destroy(falarDigoTutorial.gameObject);
            falarDigoTutorial = Interativos.Criar("digo_tutorial", d.transform.position + Vector3.up, rotulo, 2.8f, () =>
            {
                if (tutorialDigoAtivo || dialogo.Ativo || EscolhaUI.AlgumaAtiva) return;
                if (falarDigoTutorial != null) falarDigoTutorial.ativo = false;
                tutorialCo = StartCoroutine(TutorialDigo(opcional));
            });
            falarDigoTutorial.transform.SetParent(d.transform, true);
        }

        /// <summary>Save antigo com o jogo livre: o treino opcional com o Digo (só na história, fora das missões).</summary>
        void AtualizarTreinoDigo(bool mundo)
        {
            var r = RV;
            bool oferecer = mundo && !ModoJogo.Online && r != null && r.tutorialOpcional && !r.tutorialFeito && missao != null && missao.digo != null;
            if (!oferecer)
            {
                if (falarDigoTutorial != null && r != null && (r.tutorialFeito || ModoJogo.Online)) { Destroy(falarDigoTutorial.gameObject); falarDigoTutorial = null; }
                return;
            }
            if (falarDigoTutorial == null) CriarFalaDigo("treinar a pipa com o Digo", true);
            if (falarDigoTutorial != null)
                falarDigoTutorial.ativo = !tutorialDigoAtivo && !desafioDigoOcupado && rodaMissao == 0 && !MotorHistoria.EmMissao && !MotorHistoria.EmCena && !DentroDeLoja && !dialogo.Ativo;
        }

        // ---------------------------------------------------------------- textos pela plataforma
        int ModoControle()
        {
            if (entrada == null) return 0;
            if (entrada.touchMode) return 2;
            return entrada.gamepadConnected && UnityEngine.InputSystem.Gamepad.current != null ? 1 : 0;
        }

        string Por(string teclado, string controle, string toque) { int m = ModoControle(); return m == 2 ? toque : m == 1 ? controle : teclado; }

        string DicaSoltar() => Por("Aperte <color=#ed7e2e>F</color> para soltar a pipa. De costas para o vento ela sobe.",
                                   "Aperte <color=#ed7e2e>X</color> para soltar a pipa. De costas para o vento ela sobe.",
                                   "Toque em <color=#ed7e2e>Pipa</color> para soltar a pipa. De costas para o vento ela sobe.");
        string DicaDarLinha() => Por("Segure o <color=#ed7e2e>clique direito</color>: dá linha e a pipa sobe mais.",
                                     "Segure <color=#ed7e2e>LT</color>: dá linha e a pipa sobe mais.",
                                     "Segure <color=#ed7e2e>Dar linha</color>: a pipa sobe mais.");
        string DicaPuxar() => Por("Segure o <color=#ed7e2e>clique esquerdo</color>: puxa a linha e a pipa ganha força.",
                                  "Segure <color=#ed7e2e>RT</color>: puxa a linha e a pipa ganha força.",
                                  "Segure <color=#ed7e2e>Puxar</color>: puxa a linha e a pipa ganha força.");
        string DicaBico() => Por("Mova o <color=#ed7e2e>mouse para os lados</color>: o bico da pipa vira.",
                                 "<color=#ed7e2e>Analógico direito</color> para os lados: o bico da pipa vira.",
                                 "<color=#ed7e2e>Analógico</color> para os lados: o bico da pipa vira.");
        string DicaBamba() => Por("Dê linha (<color=#ed7e2e>clique direito</color>): a linha fica bamba e a pipa perde força. Depois puxe (<color=#ed7e2e>clique esquerdo</color>): ela estica e a pipa responde.",
                                  "Dê linha (<color=#ed7e2e>LT</color>): a linha fica bamba e a pipa perde força. Depois puxe (<color=#ed7e2e>RT</color>): ela estica e a pipa responde.",
                                  "Dê linha (<color=#ed7e2e>Dar linha</color>): a linha fica bamba. Depois puxe (<color=#ed7e2e>Puxar</color>): ela estica e a pipa responde.");
        string DicaCaida() => Por("A pipa caiu: segure o <color=#ed7e2e>clique esquerdo</color> para puxar ela de volta para o ar.",
                                  "A pipa caiu: segure <color=#ed7e2e>RT</color> para puxar ela de volta para o ar.",
                                  "A pipa caiu: segure <color=#ed7e2e>Puxar</color> para puxar ela de volta para o ar.");
        string DicaRelancar() => Por("Aperte <color=#ed7e2e>F</color> para soltar a pipa de novo.",
                                     "Aperte <color=#ed7e2e>X</color> para soltar a pipa de novo.",
                                     "Toque em <color=#ed7e2e>Pipa</color> para soltar a pipa de novo.");

        // ---------------------------------------------------------------- o treino
        IEnumerator TutorialDigo(bool opcional)
        {
            tutorialDigoAtivo = true; tutorialOpcionalAgora = opcional;
            if (missao != null) missao.jogadorForaDoCombate = true;
            pipaPodiaSerCortada = pipa.canBeCut;
            pipa.canBeCut = false;   // no treino ninguém corta a pipa do jogador
            hud.Objetivo("", false);
            var d = missao.digo;
            // 1) o Digo leva até a Pracinha (lugar aberto perto); o treino todo é lá
            var lugar = NoNavMesh(RodaVila.PONTO_TUTORIAL, 8f);
            if (Vector3.Distance(jogador.Posicao, lugar) > 12f)
            {
                bool chegou = false;
                FalaDigo(RodaVila.DIGO_BORA);
                StartCoroutine(SeguirDigo(lugar, "Siga o Digo até a Pracinha", () => chegou = true));
                while (!chegou) yield return null;
            }
            if (d != null) { d.Parar(); d.OlharPara(jogador.Posicao); d.travaAnim = false; }
            var centro = jogador.Posicao;

            // 2) soltar com o vento — 3) dar linha e puxar — 4) virar o bico e linha bamba × esticada
            string[] objetivos = { "Solte a pipa com o vento", "Dê linha", "Puxe a linha", "Vire o bico da pipa", "Sinta a linha bamba e a esticada" };
            int passo = 0;
            float t = 0f, linhaIni = 0f, acc = 0f; bool viuBamba = false;
            bool falouQueda = false, falouRelancar = false;   // o Digo comenta uma vez por queda / por pipa recolhida
            string dicaAtual = null;
            void Dica(string s) { if (s != dicaAtual) { dicaAtual = s; hud.Dica(s); } }
            void NovoPasso(int p)
            {
                passo = p; t = 0f; acc = 0f; viuBamba = false; linhaIni = pipa.lineLength;
                hud.Objetivo($"Treino com o Digo · {objetivos[p]}", true);
                FalaDigo(RodaVila.DIGO_PASSOS[p]);   // 10/12/2026: o Digo explica o passo (a dica na tela fica com os controles)
            }
            NovoPasso(0);
            while (passo < objetivos.Length)
            {
                yield return null;
                float dt = Time.deltaTime; t += dt;
                // longe demais do treino: para e o Digo espera para recomeçar
                var dc = jogador.Posicao - centro; dc.y = 0f;
                if (dc.magnitude > TUTORIAL_LONGE || DentroDeLoja) { PararTutorialDigo(); CriarFalaDigo(opcional ? "treinar a pipa com o Digo" : "falar com o Digo", opcional); hud.Toast("Treino parado. Volte e fale com o Digo para continuar.", "neutro", 4f); yield break; }
                // a pipa fora do ar: a ação que serve para o estado dela agora; o passo pendente continua o mesmo
                if (!pipa.InWorld && !Equip.PodeEmpinar(estado.equip, out var semPipa)) { Dica(semPipa); acc = 0f; continue; }   // sem pipa ou linha equipada
                if (passo > 0 || pipa.InWorld)
                {
                    if (pipa.state == EstadoPipa.Caida)
                    {
                        Dica(DicaCaida()); acc = 0f;
                        if (!falouQueda) { falouQueda = true; FalaDigo(RodaVila.DIGO_CAIU); }
                        continue;
                    }
                    if (pipa.state == EstadoPipa.Cortada || pipa.state == EstadoPipa.Perdida) { pipa.Sumir(); empinando = false; }   // enroscou/perdeu: volta para a mão
                    if (!pipa.Active)
                    {
                        Dica(passo == 0 ? DicaSoltar() : DicaRelancar()); acc = 0f; linhaIni = pipa.lineLength;
                        if (passo > 0 && !falouRelancar) { falouRelancar = true; FalaDigo(RodaVila.DIGO_RELANCAR); }
                        continue;
                    }
                    if (pipa.state == EstadoPipa.Voando) falouQueda = falouRelancar = false;
                }
                switch (passo)
                {
                    case 0:   // soltou e subiu de verdade (alguns metros acima da mão, voando, por um instante)
                        Dica(DicaSoltar());
                        if (pipa.state == EstadoPipa.Voando && pipa.AlturaAcimaDaMao() > 6f) acc += dt; else acc = 0f;
                        if (acc >= 1.2f) NovoPasso(1);
                        break;
                    case 1:   // deu linha: a linha cresceu de verdade
                        Dica(DicaDarLinha());
                        if (pipa.state == EstadoPipa.Voando && pipa.lineLength - linhaIni >= 8f) NovoPasso(2);
                        break;
                    case 2:   // puxou com a pipa no ar (a puxada fez força na linha)
                        Dica(DicaPuxar());
                        if (pipa.state == EstadoPipa.Voando && controles.baixar && pipa.taut > 0.5f) acc += dt;
                        if (acc >= 0.6f) NovoPasso(3);
                        break;
                    case 3:   // virou o bico para um lado por um tempo
                        Dica(DicaBico());
                        if (pipa.state == EstadoPipa.Voando && Mathf.Abs(pipa.direcaoPedida) > 0.3f) acc += dt;
                        if (acc >= 1f) NovoPasso(4);
                        break;
                    default:  // linha bamba (perde força) e depois esticada (responde)
                        Dica(DicaBamba());
                        bool bamba = pipa.slack || pipa.taut < 0.3f, esticada = !pipa.slack && pipa.taut > 0.7f;
                        if (!viuBamba) { if (bamba) acc += dt; else acc = 0f; if (acc >= 0.5f) { viuBamba = true; acc = 0f; } }
                        else { if (esticada) acc += dt; else acc = 0f; if (acc >= 0.5f) passo = objetivos.Length; }
                        break;
                }
            }
            hud.Dica("");
            hud.Objetivo("", false);
            // 5) a fala final e o jogo livre na hora, ali mesmo
            if (d != null) { d.OlharPara(jogador.Posicao); missao.digoP?.Tocar(missao.digoP.Tem("falar") ? "falar" : "idle_peso", 0.2f); }
            yield return FalarRoda(F("Digo", RodaVila.TUTORIAL_FIM));
            var r = RV;
            RodaVila.ConcluirTutorial(r);
            if (r.etapa == 1 && !r.temEncontro) { r.encontro = RodaVila.Encontro(1, r); r.temEncontro = true; }
            estado.introConcluida = true;            // lojas e interiores liberados (como o antigo "explorar sozinho")
            estado.campanha.tutorialBasico = true;
            estado.Salvar();
            if (falarDigoTutorial != null) { Destroy(falarDigoTutorial.gameObject); falarDigoTutorial = null; }
            PararTutorialDigo();
            if (d != null) d.travaAnim = false;
        }

        /// <summary>Fala solta do Digo em cima da cabeça (não segura o controle: o treino continua).</summary>
        void FalaDigo(string texto)
        {
            var d = missao != null ? missao.digo : null;
            if (d == null || string.IsNullOrEmpty(texto)) return;
            UI.BalaoCartoon.Mostrar(d.transform, texto, 4f, "Digo");
        }

        /// <summary>Fim (ou parada) do treino: a pipa volta a poder ser cortada e a molecada volta a valer.</summary>
        void PararTutorialDigo()
        {
            if (tutorialCo != null) { StopCoroutine(tutorialCo); tutorialCo = null; }
            if (!tutorialDigoAtivo) return;
            tutorialDigoAtivo = false;
            pipa.canBeCut = pipaPodiaSerCortada;
            if (missao != null && rodaMissao == 0) missao.jogadorForaDoCombate = false;
            hud.Dica("");
            hud.Objetivo("", false);
            gps?.Limpar();
        }
    }
}

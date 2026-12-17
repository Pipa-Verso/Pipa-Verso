using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 10/12/2026 — Desafio do Digo na Praça do Vento (Eduardo: "reintroduza o NPC do digo, mas ele vai ta na praça do vento, sozinho,
    /// quando eu chegar perto dele ele irá começar a falar os jargões dele [...] ai ele vai me chamar pra um relo, me desafiar, eu vou
    /// poder aceitar o desafio ou recusar [...] se eu não subir a pipa eu perco o desafio e perco reelo coins pra ele, ai se eu ganho o
    /// desafio eu ganho reelo coins e a pipa dele. Ele precisa ser inteligente igual aos NPCs que fizemos inteligentes e empinar a pipa
    /// como se fosse um jogador mesmo, as animações do avatar dele precisam ser as mesmas dos npcs que empinam pipa").
    ///
    /// Fora das missões, das cenas e do tutorial obrigatório, o Digo fica sozinho na borda da Praça do Vento de onde vem o vento (a pipa
    /// dele sobe por cima da praça, como a da molecada). Ele só muda de lugar fora da vista do jogador. Chegando perto: saudação + uma
    /// fala solta (os áudios gravados por ele, Resources/VozDigo, com o balão no texto exato do áudio) e "Ô, vem, fi, tá com medo?".
    /// O cartão diz o que vale: aceitar ou recusar. Recusou: dá para chamá-lo de novo falando com ele (ou saindo e voltando).
    ///
    /// Aceitou: o Digo empina como a molecada da praça — o mesmo Rival + CerebroEmpinador (manobras, ataque decidido, recuo) e o mesmo
    /// corpo das crianças: o Personagem dele passa a animar direto o esqueleto do corpo novo com as animações do jogador
    /// (AnimacoesJogadorGenies, como o AvatarJogador faz nos NPCs) e o EmpinarComoJogador põe a pose calculada e o carretel do jogador.
    /// O combate é só entre as duas pipas (a pipa do jogador sai do combate da molecada enquanto dura).
    /// Regras: DD_SUBIR_S para subir a pipa (senão perde); cortou a do Digo = ganha DESAFIO_DIGO_APOSTA Réelo Coins e a pipa dele;
    /// o Digo cortou a sua, saiu da praça (DD_LONGE) ou ficou DD_RELANCAR_S sem pipa no ar = perde a aposta para ele; DD_DURACAO sem
    /// corte = empate, ninguém paga. Missão/cena que começa no meio cancela sem cobrar nada.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Centro da Praça do Vento (o mesmo de Missao.PRACA_VENTO).</summary>
        static readonly Vector3 DESAFIO_DIGO_PRACA = new Vector3(775f, 0.4f, 36f);
        const int DESAFIO_DIGO_APOSTA = 100;
        const float DD_CHEGAR = 9f, DD_REARMAR = 20f, DD_DESISTIU = 16f, DD_SUBIR_S = 45f, DD_RELANCAR_S = 30f, DD_DURACAO = 240f,
                    DD_AVISO = 50f, DD_LONGE = 70f, DD_PAUSA_MIN = 3f, DD_PAUSA_MAX = 7f, DD_MUDAR_LONGE = 30f;

        bool desafioDigoLigado, desafioDigoOcupado, desafioDigoEmpinando, desafioDigoLutando, desafioDigoArmado = true;
        bool digoNaPraca;
        Vector3? digoAntesPraca, digoPostoPraca;
        Interativo desafiarDigo;
        Rival digoRival; Pipa digoKite; CerebroEmpinador digoCerebro; EmpinarComoJogador digoEmpinar;
        CombateLinha combateDigo = new CombateLinha();
        readonly Pipa[] desafioPipas = new Pipa[2];
        readonly List<Pipa> digoVizinhos = new List<Pipa>();
        bool ddCortouJogador, ddCortouDigo, ddPodiaCortar, ddPodiaSerCortada, ddAtacando;
        float ddProximoAtaque, avisoSaidaDesafio;
        string ddSkinId, ddSkinModelo, ddSkinNome;

        /// <summary>Resultado do último desafio (para o teste): 1 = o jogador venceu, −1 = perdeu, 0 = empate/cancelado.</summary>
        public int DesafioDigoUltimo { get; private set; } = 99;
        public string DesafioDigoMotivo { get; private set; }

        /// <summary>Liga o Digo da Praça do Vento (chamado com os marcadores de missão; o online não tem o Digo).</summary>
        void LigarDesafioDigo()
        {
            if (desafioDigoLigado || ModoJogo.Online) return;
            desafioDigoLigado = true;
            StartCoroutine(LacoDesafioDigo());
            StartCoroutine(PilotarDigo());
        }

        IEnumerator LacoDesafioDigo()
        {
            var espera = new WaitForSeconds(0.25f);
            while (true)
            {
                yield return espera;
                try { AtualizarDesafioDigo(); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>O Digo pode ficar na praça: mundo livre, sem missão/cena, sem tutorial obrigatório pendente, sem relô do Otávio.</summary>
        bool DigoLivreParaPraca()
        {
            var r = RV;
            return tela == TelaDemo.Jogo && !emPrologo && !MotorHistoria.EmMissao && !tutorialDigoAtivo && rodaMissao == 0 && !dueloAtivo
                && r != null && (r.tutorialFeito || r.tutorialOpcional) && missao != null && missao.digo != null && npcDigo != null;
        }

        const string MARCA_TUTORIAL_DIGO = "tutorial_digo", MARCA_RELO_DIGO = "relo_digo";
        string marcasDigoAntes = "";

        /// <summary>
        /// 11/12/2026 (Eduardo: "as missões precisam ficar marcadas no mapa"): o "!" no GPS do tutorial do Digo (quando ele espera o
        /// jogador para o treino) e do relô na Praça do Vento (quando o desafio está disponível). Chamado com o arco do Otávio
        /// (AtualizarRodaVila), que já marca as missões dele.
        /// </summary>
        void AtualizarMarcasDigo(bool mundo)
        {
            if (gps == null) return;
            var d = missao != null ? missao.digo : null;
            bool tutorial = mundo && d != null && falarDigoTutorial != null && falarDigoTutorial.ativo && !tutorialDigoAtivo;
            bool relo = mundo && d != null && !tutorial && !desafioDigoOcupado && DigoLivreParaPraca();
            Vector3 pt = tutorial ? d.transform.position : Vector3.zero;
            Vector3 pr = relo ? (digoNaPraca && digoPostoPraca.HasValue ? digoPostoPraca.Value : DESAFIO_DIGO_PRACA) : Vector3.zero;
            string chave = (tutorial ? $"T{Mathf.RoundToInt(pt.x / 4f)},{Mathf.RoundToInt(pt.z / 4f)}" : "") + "|" + (relo ? $"R{Mathf.RoundToInt(pr.x / 4f)},{Mathf.RoundToInt(pr.z / 4f)}" : "");
            if (chave == marcasDigoAntes) return;
            marcasDigoAntes = chave;
            if (tutorial) gps.MarcadorMissao(MARCA_TUTORIAL_DIGO, "Tutorial · fale com o Digo", "secundaria", pt, "!");
            else gps.RemoverMarcador(MARCA_TUTORIAL_DIGO);
            if (relo) gps.MarcadorMissao(MARCA_RELO_DIGO, $"Relô com o Digo · Praça do Vento · vale {DESAFIO_DIGO_APOSTA} Reelo Coins", "secundaria", pr, "!");
            else gps.RemoverMarcador(MARCA_RELO_DIGO);
        }

        /// <summary>11/12/2026: linhas da lista de missões do mapa (JogoMarcadores) para o tutorial e o relô do Digo.</summary>
        List<string> LinhasDigo()
        {
            var l = new List<string>();
            if (marcasDigoAntes.StartsWith("T")) l.Add("Tutorial · fale com o Digo (!)");
            if (marcasDigoAntes.Contains("|R")) l.Add($"Relô com o Digo · Praça do Vento · vale {DESAFIO_DIGO_APOSTA} Reelo Coins (!)");
            return l;
        }

        void AtualizarDesafioDigo()
        {
            if (desafioDigoOcupado || jogador == null) return;
            var d = missao != null ? missao.digo : null;
            if (d == null) return;
            if (!DigoLivreParaPraca())
            {
                if (desafiarDigo != null) desafiarDigo.ativo = false;
                // a história precisa dele: volta para onde estava antes da praça (sem ninguém ver; quem o levou antes ganha)
                if (digoNaPraca)
                {
                    if (!digoPostoPraca.HasValue || (d.transform.position - digoPostoPraca.Value).sqrMagnitude > 9f) digoNaPraca = false;
                    else if (digoAntesPraca.HasValue && DigoEscondido(d.transform.position) && DigoEscondido(digoAntesPraca.Value))
                    { WarpDigo(d, digoAntesPraca.Value); digoNaPraca = false; }
                }
                return;
            }
            var pj = jogador.Posicao;
            // ainda na praça mas fora do posto (ele dá passos empinando, como a molecada): o posto passa a ser onde ele está
            if (digoNaPraca && digoPostoPraca.HasValue && (d.transform.position - digoPostoPraca.Value).sqrMagnitude > 9f
                && Plano(d.transform.position - DESAFIO_DIGO_PRACA) < 60f)
                digoPostoPraca = d.transform.position;
            // fora da praça: vai para lá quando ninguém vê (nem o lugar de onde sai nem o posto)
            if (!digoNaPraca || !digoPostoPraca.HasValue || (d.transform.position - digoPostoPraca.Value).sqrMagnitude > 9f)
            {
                if (Plano(d.transform.position - pj) < DD_MUDAR_LONGE || !DigoEscondido(d.transform.position)) return;
                var posto = AcharPostoDigoPraca();
                if (!posto.HasValue || !DigoEscondido(posto.Value)) return;
                if (!digoNaPraca) digoAntesPraca = d.transform.position;
                digoPostoPraca = posto;
                d.gameObject.SetActive(true);
                WarpDigo(d, posto.Value);
                d.OlharPara(posto.Value + DirVento() * 10f);
                digoNaPraca = true;
                desafioDigoArmado = true;
                Debug.Log($"[DesafioDigo] Digo na Praça do Vento em {posto.Value}");
                return;
            }
            float dj = Plano(pj - d.transform.position);
            if (dj > DD_REARMAR) desafioDigoArmado = true;
            bool livre = !dialogo.Ativo && !EscolhaUI.AlgumaAtiva && !DentroDeLoja && !(pedalar != null && pedalar.Ativo) && !(skate != null && skate.Ativo);
            bool treinoAberto = falarDigoTutorial != null && falarDigoTutorial.ativo;
            GarantirInterativoDesafio(d);
            desafiarDigo.ativo = livre && !desafioDigoArmado && !treinoAberto;
            if (livre && desafioDigoArmado && dj < DD_CHEGAR)
            {
                desafioDigoArmado = false;
                StartCoroutine(ConversaDesafioDigo(true));
            }
        }

        void GarantirInterativoDesafio(PersonagemMovel d)
        {
            if (desafiarDigo != null) return;
            desafiarDigo = Interativos.Criar("digo_desafio", d.transform.position + Vector3.up, "desafiar o Digo", 2.8f, () =>
            {
                if (desafioDigoOcupado || dialogo.Ativo || EscolhaUI.AlgumaAtiva || !DigoLivreParaPraca()) return;
                desafiarDigo.ativo = false;
                StartCoroutine(ConversaDesafioDigo(false));
            });
            desafiarDigo.transform.SetParent(d.transform, true);
            desafiarDigo.ativo = false;
        }

        static bool DigoEscondido(Vector3 p) => GTA4.VistaCamera.Escondido(p + Vector3.up, 30f);

        static void WarpDigo(PersonagemMovel d, Vector3 pos)
        {
            d.Parar();
            if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(pos); else d.transform.position = pos;
        }

        /// <summary>Posto do Digo: borda da praça de onde vem o vento (a pipa sobe por cima dela), chão de verdade (nunca rua/calçada),
        /// NavMesh, céu aberto para a pipa (EspacoPipas.TemCeu) e a 6 m de qualquer outra pessoa.</summary>
        Vector3? AcharPostoDigoPraca()
        {
            var w = DirVento(); var contra = -w; var lado = Vector3.Cross(Vector3.up, w).normalized;
            var pessoas = FindObjectsByType<Personagem>(FindObjectsSortMode.None);
            float[] fundos = { 10f, 16f, 4f, 22f, 28f };
            float[] lados = { 0f, 8f, -8f, 16f, -16f, 24f, -24f, 32f, -32f };
            foreach (var f in fundos)
                foreach (var l in lados)
                {
                    var c = DESAFIO_DIGO_PRACA + contra * f + lado * l;
                    if (!Physics.Raycast(new Vector3(c.x, c.y + 60f, c.z), Vector3.down, out var chao, 120f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (chao.normal.y < 0.8f || !NavMesh.SamplePosition(chao.point, out var hv, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hv.position.y - chao.point.y) > 0.6f) continue;
                    var nc = chao.collider.name.ToLowerInvariant();
                    if (nc.Contains("asfalto") || nc.Contains("rua") || nc.Contains("calcada") || nc.Contains("calçada") || nc.Contains("guia") || nc.Contains("estrada") || nc.Contains("pista")) continue;
                    var pos = hv.position;
                    if (!EspacoPipas.TemCeu(pos + Vector3.up * 1.3f, w)) continue;
                    bool ocupado = false;
                    foreach (var o in pessoas)
                    {
                        if (o == null || o == npcDigo || !o.isActiveAndEnabled) continue;
                        if (Plano(o.transform.position - pos) < 6f) { ocupado = true; break; }
                    }
                    if (!ocupado) return pos;
                }
            return null;
        }

        // ---------------------------------------------------------------- a conversa
        void BalaoDigo(string texto)
        {
            if (string.IsNullOrEmpty(texto) || missao?.digo == null) return;
            UI.BalaoCartoon.Mostrar(missao.digo.transform, texto, 3.8f, "Digo");
        }

        IEnumerator EsperarVozDigo(VozDigo voz, float max)
        {
            yield return null;
            float t = 0f;
            while (voz != null && voz.Falando && t < max) { t += Time.deltaTime; OlharDigoJogador(); yield return null; }
            yield return new WaitForSeconds(0.25f);
        }

        void OlharDigoJogador()
        {
            var d = missao?.digo; if (d == null || jogador == null) return;
            d.OlharPara(jogador.Posicao);
            if (npcDigo != null) npcDigo.alvoOlhar = jogador.Posicao + Vector3.up * 1.5f;
        }

        bool ConversaSegue()
        {
            var d = missao?.digo;
            return d != null && DigoLivreParaPraca() && Plano(jogador.Posicao - d.transform.position) < DD_DESISTIU;
        }

        /// <summary>Chegou perto (ou pediu): jargões gravados do Digo, o chamado e o cartão de aceitar/recusar.</summary>
        IEnumerator ConversaDesafioDigo(bool chegando)
        {
            desafioDigoOcupado = true;
            var d = missao.digo;
            var voz = VozDigo.Em(d.gameObject);
            d.Parar();
            OlharDigoJogador();
            if (chegando)
            {
                int s = voz.Saudacao();
                BalaoDigo(VozDigo.TextoSaudacao[s]);
                yield return EsperarVozDigo(voz, 4f);
                if (!ConversaSegue()) { desafioDigoOcupado = false; yield break; }
                int a = VozDigo.FalaSoltaConfirmada();
                if (voz.FalaSolta(a)) { BalaoDigo(VozDigo.TextoAleatorias[a]); yield return EsperarVozDigo(voz, 5f); }
                if (!ConversaSegue()) { desafioDigoOcupado = false; yield break; }
            }
            voz.ChamarTutorial();
            BalaoDigo(VozDigo.TextoChamando);
            yield return EsperarVozDigo(voz, 4f);
            if (!ConversaSegue()) { desafioDigoOcupado = false; yield break; }

            int aposta = Mathf.Min(DESAFIO_DIGO_APOSTA, estado != null ? estado.reeloCoins : 0);
            EscolherPremioDigo();
            string premio = ddSkinNome != null ? $"+{DESAFIO_DIGO_APOSTA} Réelo Coins e a pipa dele ({ddSkinNome})" : $"+{DESAFIO_DIGO_APOSTA} Réelo Coins";
            string cartao = "O Digo te chamou pra um relô: suba a sua pipa e corte a dele.\n"
                          + $"Ganhou: {premio}.\nPerdeu, não subiu a pipa ou saiu da praça: −{aposta} Réelo Coins pra ele.";
            int escolha = -1;
            EscolhaRoda().Perguntar("Digo", cartao, new[] { "Aceitar", "Recusar" }, k => escolha = k);
            yield return null;
            while (escolha < 0 && EscolhaUI.AlgumaAtiva) { OlharDigoJogador(); yield return null; }
            if (escolha != 0 || !ConversaSegue())
            {
                if (EscolhaUI.AlgumaAtiva) EscolhaRoda().Cancelar();
                hud.Toast("Você recusou o relô do Digo. Quando quiser, é só falar com ele.", "neutro", 3.5f);
                DesafioDigoUltimo = 0; DesafioDigoMotivo = "recusou";
                desafioDigoOcupado = false;
                yield break;
            }
            yield return DesafioDigo(aposta);
        }

        // ---------------------------------------------------------------- o relô
        IEnumerator DesafioDigo(int aposta)
        {
            var d = missao.digo;
            var voz = VozDigo.Em(d.gameObject);
            if (!PrepararDigoEmpinar())
            {
                hud.Toast("O Digo não conseguiu pegar a pipa agora.", "neutro", 3f);
                desafioDigoOcupado = false;
                yield break;
            }
            var encontro = d.transform.position;
            if (missao != null) missao.jogadorForaDoCombate = true;
            ddPodiaCortar = pipa.canCutLines; ddPodiaSerCortada = pipa.canBeCut;
            combateDigo = new CombateLinha();
            ddCortouJogador = ddCortouDigo = false; ddAtacando = false;
            ddProximoAtaque = Time.time + Random.Range(DD_PAUSA_MIN, DD_PAUSA_MAX);
            d.Parar(); d.travaAnim = true;
            digoRival.esperarCeu = false;   // ele solta a dele
            desafioDigoEmpinando = true;
            int resultado = 0; string motivo = null;

            // 1) subir a pipa: DD_SUBIR_S para ela estar voando (2 s seguidos no ar)
            float t = 0f, noAr = 0f;
            while (true)
            {
                if (!DesafioSegue(encontro, ref motivo)) { resultado = motivo == null ? 0 : -1; goto Fim; }
                float dt = Time.deltaTime;
                t += dt;
                noAr = pipa.state == EstadoPipa.Voando ? noAr + dt : 0f;
                if (noAr >= 2f) break;
                if (t > DD_SUBIR_S) { resultado = -1; motivo = "Você não subiu a pipa a tempo."; goto Fim; }
                hud.Objetivo($"Relô com o Digo · Suba a sua pipa (F) · {Mathf.CeilToInt(DD_SUBIR_S - t)} s", true);
                yield return null;
            }

            // 2) o relô: as duas pipas cortam e podem ser cortadas (só entre elas)
            pipa.canCutLines = pipa.canBeCut = true;
            digoKite.canCutLines = digoKite.canBeCut = true;
            desafioDigoLutando = true;
            Audio.SomPlim.Tocar();
            t = 0f; float semPipa = 0f;
            float minimo = AjustesCorteLinha.Atual.linhaMinCorte;
            while (!ddCortouJogador && !ddCortouDigo)
            {
                if (!DesafioSegue(encontro, ref motivo)) { resultado = motivo == null ? 0 : -1; goto Fim; }
                float dt = Time.deltaTime;
                t += dt;
                if (t > DD_DURACAO) { resultado = 0; motivo = "Ninguém cortou ninguém: empate, ninguém paga."; goto Fim; }
                bool voando = pipa.state == EstadoPipa.Voando;
                semPipa = voando ? 0f : semPipa + dt;
                if (semPipa > DD_RELANCAR_S) { resultado = -1; motivo = "Sua pipa ficou fora do ar tempo demais."; goto Fim; }
                PassoAtaqueDigo();
                int resta = Mathf.CeilToInt(DD_DURACAO - t);
                if (!voando) hud.Objetivo($"Relô com o Digo · Suba a pipa de novo (F) · {Mathf.CeilToInt(DD_RELANCAR_S - semPipa)} s", true);
                else if (!CombateLinha.LinhaAcima(pipa)) hud.Objetivo($"Relô com o Digo · Dê linha: com {minimo:0} m ou mais a linha corta · {resta / 60}:{resta % 60:00}", true);
                else hud.Objetivo($"Relô com o Digo · Corte a pipa dele · {resta / 60}:{resta % 60:00}", true);
                yield return null;
            }
            resultado = ddCortouDigo && !ddCortouJogador ? 1 : ddCortouJogador && !ddCortouDigo ? -1 : 0;
            motivo = resultado == 1 ? "Você cortou a pipa do Digo!" : resultado == -1 ? "O Digo cortou a sua pipa." : "Os dois cortaram juntos: empate, ninguém paga.";

        Fim:
            desafioDigoLutando = false;
            pipa.canCutLines = ddPodiaCortar; pipa.canBeCut = ddPodiaSerCortada;
            if (digoKite != null) digoKite.canCutLines = digoKite.canBeCut = false;
            if (resultado == 1)
            {
                digoRival.AoCortar(true);
                voz.PipaCortada();
                BalaoDigo(VozDigo.TextoPipaCortada);
                PagarDesafioDigo(DESAFIO_DIGO_APOSTA);
                string ganhou = $"{motivo} +{DESAFIO_DIGO_APOSTA} Réelo Coins";
                if (ddSkinId != null && estado != null && !estado.itens.Contains(ddSkinId))
                {
                    estado.itens.Add(ddSkinId); estado.Salvar();
                    ganhou += $" e a pipa {ddSkinNome} (já está no seu inventário)";
                }
                hud.Toast(ganhou + ".", "bom", 5f);
            }
            else if (resultado == -1)
            {
                if (ddCortouJogador) { digoRival.AoCortar(false); voz.CortouPipa(); }
                int pago = PagarDesafioDigo(-aposta);
                hud.Toast($"{motivo} −{pago} Réelo Coins pro Digo.", "ruim", 5f);
            }
            else if (motivo != null) hud.Toast(motivo, "neutro", 4f);
            DesafioDigoUltimo = resultado; DesafioDigoMotivo = motivo ?? "cancelado";
            Debug.Log($"[DesafioDigo] fim: resultado {resultado} · {DesafioDigoMotivo} · coins {estado?.reeloCoins}");
            hud.Objetivo("", false);
            if (missao != null && rodaMissao == 0 && !tutorialDigoAtivo) missao.jogadorForaDoCombate = false;
            // a cortada vai com o vento; depois o Digo recolhe tudo e volta ao corpo de sempre
            float fim = 0f;
            while (fim < 3f && DigoLivreParaPraca()) { fim += Time.deltaTime; yield return null; }
            if (digoKite != null) digoKite.Sumir();
            if (digoRival != null) digoRival.esperarCeu = true;
            yield return new WaitForSeconds(0.4f);   // a pose some (EmpinarComoJogador: saída 0,15 s)
            DesligarDigoEmpinar();
            desafioDigoArmado = false;   // chama de novo depois que o jogador sair e voltar (ou falando com ele)
            desafioDigoOcupado = false;
        }

        /// <summary>O relô continua? Falso com motivo = o jogador perdeu (saiu da praça); falso sem motivo = cancelado (missão, cena, menu).</summary>
        bool DesafioSegue(Vector3 encontro, ref string motivo)
        {
            if (!DigoLivreParaPraca()) { motivo = null; return false; }
            float dist = Plano(jogador.Posicao - encontro);
            if (dist > DD_AVISO && Time.time >= avisoSaidaDesafio) { avisoSaidaDesafio = Time.time + 6f; hud.Toast("Volte para perto do Digo, senão você perde o relô.", "neutro", 3f); }
            if (dist > DD_LONGE || DentroDeLoja) { motivo = "Você saiu do relô."; return false; }
            return true;
        }

        /// <summary>O Digo vai para cima da pipa do jogador como a molecada faz (CerebroEmpinador.Atacar): com as duas linhas acima do
        /// mínimo do corte; acabou o ataque (corte, fuga, ATAQUE_MAX), respira DD_PAUSA_MIN–MAX s e volta.</summary>
        void PassoAtaqueDigo()
        {
            if (digoCerebro == null) return;
            bool atacando = digoCerebro.modo == CerebroEmpinador.Modo.Atacando;
            if (ddAtacando && !atacando) ddProximoAtaque = Time.time + Random.Range(DD_PAUSA_MIN, DD_PAUSA_MAX);
            ddAtacando = atacando;
            if (atacando || Time.time < ddProximoAtaque) return;
            if (pipa.state != EstadoPipa.Voando || digoKite.state != EstadoPipa.Voando) return;
            if (!CombateLinha.LinhaAcima(pipa) || !CombateLinha.LinhaAcima(digoKite) || digoRival.Desenroscando) return;
            digoCerebro.Atacar(pipa, true);
            ddAtacando = true;
        }

        /// <summary>Movimento de Réelo Coins do desafio (uma vez, id único). Débito limitado ao saldo. Devolve o valor movido.</summary>
        int PagarDesafioDigo(int coins)
        {
            if (estado == null || coins == 0) return 0;
            if (coins < 0) coins = -Mathf.Min(-coins, estado.reeloCoins);
            if (coins == 0) return 0;
            if (!Carteira.Aplicar(estado, "desafio_digo_" + System.DateTime.UtcNow.Ticks, coins, 0)) return 0;
            hud.Moedas(estado.reeloCoins, estado.reeloRubis);
            Audio.SonsCidade.Moedas();
            return Mathf.Abs(coins);
        }

        /// <summary>A pipa do Digo (e o prêmio): a pipa-modelo mais cara do catálogo que o jogador ainda não tem e que NPC pode usar.</summary>
        void EscolherPremioDigo()
        {
            ddSkinId = ddSkinModelo = ddSkinNome = null;
            if (estado == null) return;
            var excl = PipasModelos.Distribuicao.excluirNpc;
            PipasModelos.Info melhor = null;
            foreach (var p in PipasModelos.Todas)
            {
                if (p == null || p.lote == 2 || string.IsNullOrEmpty(p.modelo) || string.IsNullOrEmpty(p.id) || System.Array.IndexOf(excl, p.modelo) >= 0) continue;
                if (estado.itens.Contains(p.id) || !Catalogo.Itens.Exists(i => i.id == p.id)) continue;
                if (melhor == null || p.preco > melhor.preco) melhor = p;
            }
            if (melhor != null) { ddSkinId = melhor.id; ddSkinModelo = melhor.modelo; ddSkinNome = melhor.nome; }
        }

        // ---------------------------------------------------------------- o corpo e a pipa do Digo
        /// <summary>O Digo vira empinador igual às crianças: corpo animado direto com as animações do jogador, Rival + cérebro, carretel
        /// do jogador e a pose calculada (EmpinarComoJogador com a raiz do corpo visível).</summary>
        bool PrepararDigoEmpinar()
        {
            var d = missao.digo; var p = npcDigo;
            var vis = d.GetComponent<Avatares.DigoNovoVisual>();
            if (vis == null || vis.Visual == null) { Debug.LogError("[DesafioDigo] o corpo novo do Digo não está montado"); return false; }
            if (!vis.AnimarComoNpc(p)) { Debug.LogError("[DesafioDigo] o corpo novo do Digo não aceitou as animações do jogador"); return false; }
            var ajc = AjustesCorteLinha.Atual;
            if (digoKite == null)
            {
                digoKite = new Pipa(vento, new Color(0.95f, 0.55f, 0.1f)) { owner = "Digo", tail = true, leve = true };
                digoKite.maxLine = EspacoPipas.LINHA_NPC;
                digoKite.NivelERitmoDoNome("Digo", ajc.nivelCriancaMin, ajc.nivelCriancaMax, ajc.puxadaCriancaMin, ajc.puxadaCriancaMax);
            }
            digoKite.cerol = ajc.cerolCrianca;
            AplicarPipaDoDigo();
            digoKite.canCutLines = digoKite.canBeCut = false;
            var mao = d.transform.position + Vector3.up * 1.3f;
            if (digoRival == null)
                digoRival = new Rival(p, digoKite, vento) { aggression = 0f, assist = 9f, alcance = 22f, altura = 18f, desvio = 0f,
                    firmeza = EspacoPipas.FIRMEZA, sobraLinha = EspacoPipas.SOBRA_LINHA, relogioUnico = true, vivo = true };
            digoKite.owner = "Digo";
            digoRival.ancoraCeu = mao;
            digoRival.esperarCeu = true;
            if (digoCerebro == null) digoCerebro = new CerebroEmpinador("Digo", 0, digoKite);
            if (p.carretel == null) Objetos.Carretel(d.transform, CarreteisQuebrada.Criar(1, true));
            else p.carretel.enabled = true;
            if (digoEmpinar == null) digoEmpinar = d.gameObject.AddComponent<EmpinarComoJogador>();
            digoEmpinar.enabled = true;
            digoEmpinar.Configurar(digoRival, vis.Visual);
            return true;
        }

        void AplicarPipaDoDigo()
        {
            var amarelo = new Color(0.98f, 0.82f, 0.1f); var branco = new Color(0.98f, 0.97f, 0.94f);
            if (ddSkinModelo != null)
                PipasModelos.AplicarNpc(digoKite, new PipasModelos.EscolhaNpc { modelo = ddSkinModelo, tingir = false, rabiolaA = amarelo, rabiolaB = branco });
            else
            {
                var laranja = new Color(0.95f, 0.55f, 0.1f);
                PipasModelos.AplicarNpc(digoKite, new PipasModelos.EscolhaNpc { modelo = PipasModelos.Distribuicao.quadradaHistoria, tingir = true,
                    cor = laranja, rabiolaA = laranja, rabiolaB = branco });
            }
        }

        /// <summary>Fim do relô: pipa guardada, pose e carretel desligados e o Digo volta ao corpo de sempre (motor + espelho).</summary>
        void DesligarDigoEmpinar()
        {
            desafioDigoEmpinando = false;
            var d = missao != null ? missao.digo : null;
            if (digoKite != null) digoKite.Sumir();
            if (digoEmpinar != null) digoEmpinar.enabled = false;
            var p = npcDigo;
            if (p != null && p.carretel != null) { p.carretel.Visivel(false); p.carretel.enabled = false; }
            var vis = d != null ? d.GetComponent<Avatares.DigoNovoVisual>() : null;
            if (vis != null)
            {
                if (vis.Visual != null) { var pose = vis.Visual.GetComponent<PoseCalculadaGenies>(); if (pose != null) pose.enabled = false; }
                vis.VoltarAoMotor(p);
            }
            if (d != null) d.travaAnim = false;
        }

        /// <summary>A pipa do Digo a cada quadro (o mesmo passo da molecada: cérebro → Rival → pipa, em pedaços de EspacoPipas.PASSO_MAX)
        /// e o combate só entre a pipa dele e a do jogador.</summary>
        IEnumerator PilotarDigo()
        {
            while (true)
            {
                yield return null;
                if (!desafioDigoEmpinando || digoRival == null || digoKite == null) continue;
                try
                {
                    float resto = Mathf.Min(Time.deltaTime, EspacoPipas.ACUMULADO_MAX);
                    digoRival.contact = desafioDigoLutando && combateDigo.EmContato(digoKite);
                    while (resto > 1e-5f)
                    {
                        float h = Mathf.Min(resto, EspacoPipas.PASSO_MAX);
                        resto -= h;
                        digoVizinhos.Clear();
                        digoCerebro?.Passo(h, digoRival, vento, digoVizinhos);
                        digoRival.Update(h, null);
                        digoKite.Update(h, digoRival.hand, digoRival.controls);
                    }
                    if (desafioDigoLutando) PassoCombateDesafio(Time.deltaTime);
                    else if (digoKite.Active) OlharDigoJogadorSeParado();
                }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        void OlharDigoJogadorSeParado() { if (npcDigo != null && jogador != null) npcDigo.alvoOlhar = digoKite.position; }

        void PassoCombateDesafio(float dt)
        {
            desafioPipas[0] = pipa; desafioPipas[1] = digoKite;
            foreach (var e in combateDigo.Update(dt, desafioPipas))
            {
                if (!e.corte || e.loser == null) continue;
                Audio.SomPlim.Tocar();
                if (e.loser == pipa) ddCortouJogador = true;
                else if (e.loser == digoKite) ddCortouDigo = true;
            }
        }
    }
}

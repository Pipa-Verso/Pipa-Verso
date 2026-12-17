using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// CAPÍTULO 1 · O VENTO JÁ VIROU (Bíblia Mestra P1, 15/10/2026). O roteiro (falas, ordem, escolhas) está em
    /// Resources/Historia/capitulos/cap01.json; aqui ficam as jogadas próprias que o motor chama como "evento":
    /// Digo guiando, o mandado cortado caindo pelo telhado até atrás do portão, o cachorro que foge com ele, o Marreco que
    /// chega primeiro, a leitura do vento com as pistas da Pracinha, a ida ao Hall e a resenha na calçada.
    /// </summary>
    public partial class Jogo
    {
        PersonagemMovel marreco;
        Cachorro cachorroMandado;
        GameObject pipaMandado;
        readonly List<Interativo> interativosCap = new List<Interativo>();

        Vector3 P(string nome) => PontoHistoria(nome) ?? jogador.Posicao;

        static Vector3 NoNavMesh(Vector3 p, float raio = 6f) => NavMesh.SamplePosition(p, out var h, raio, NavMesh.AllAreas) ? h.position : p;

        void LimparInterativosCap()
        {
            foreach (var i in interativosCap) if (i != null) Destroy(i.gameObject);
            interativosCap.Clear();
        }

        /// <summary>Chamado depois de criar o MotorHistoria (JogoDemo.IniciarDemo).</summary>
        void RegistrarEventosCapitulo1()
        {
            var ev = historia.eventos;
            ev["digo_perto"] = (p, ok) => { DigoPerto(); ok(); };
            ev["digo_no"] = (p, ok) =>
            {
                var d = missao.digo; if (d == null) { ok(); return; }
                d.gameObject.SetActive(true); d.Configurar();
                var alvo = NoNavMesh(P((string)p["ponto"]), 4f);
                if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(alvo); else d.transform.position = alvo;
                d.travaAnim = false;
                ok();
            };
            ev["olhar_para"] = (p, ok) =>
            {
                // jogador e câmera viram para o ponto (ex.: a parede dos campeões quando o Digo fala do espaço vazio)
                var alvo = P((string)p["ponto"]); var dir = alvo - jogador.Posicao; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    jogador.transform.rotation = Quaternion.LookRotation(dir);
                    rig.yaw = Mathf.Atan2(dir.x, -dir.z); rig.pitch = 0.12f;
                }
                if (missao.digo != null) missao.digo.OlharPara(alvo);
                ok();
            };
            ev["seguir_digo"] = (p, ok) => StartCoroutine(SeguirDigo(P((string)p["ponto"]), (string)p["objetivo"], ok));
            ev["falar_com_crianca"] = (p, ok) => StartCoroutine(FalarComCrianca((string)p["objetivo"], ok));
            ev["mandado"] = (p, ok) => StartCoroutine(Mandado(ok));
            ev["marreco_sai"] = (p, ok) => { MarrecoSai(); ok(); };
            ev["tutorial_concluido"] = (p, ok) =>
            {
                // Bíblia: tutorial único e opcional; quem passou pelas missões 1.1 e 1.2 aprendeu andar, conversar, interagir e
                // recuperar pipa — lojas e pipa ficam liberadas (como no fim do tutorial antigo)
                estado.campanha.tutorialBasico = true;
                estado.introConcluida = true;
                estado.Salvar();
                hud.Toast("Lojas e pipa liberadas", "bom", 2.5f);
                ok();
            };
            ev["ler_vento"] = (p, ok) => LerVento((string)p["objetivo"], ok);
            ev["sentar_calcada"] = (p, ok) => { SentarCalcada(true); ok(); };
            ev["levantar"] = (p, ok) => { SentarCalcada(false); ok(); };
            ev["apontar_quintal"] = (p, ok) =>
            {
                if (missao.digo != null) missao.digo.OlharPara(P("quintal_digo"));
                hud.Toast("O Digo aponta para a oficina improvisada no quintal dele.", "neutro", 3f);
                ok();
            };
            historia.AoConcluirCapitulo += cap =>
            {
                if (cap == "cap01") { hud.Toast("Capítulo 1 concluído · O vento já virou", "bom", 4f); hud.Objetivo(""); }
            };
            StartCoroutine(AvisoPipaNaMissao());   // 20/10/2026: empinando o jogador não anda — a missão do Cap. 1 avisa (F recolhe)
            RegistrarEventosCapitulo2();   // 17/10/2026: Capítulo 2 (JogoCapitulo2.cs)
        }

        // ---------------------------------------------------------------- Digo
        /// <summary>Digo ativo e com o agente pronto (retomar a campanha no meio de um capítulo não passa pela demo).</summary>
        PersonagemMovel DigoPronto()
        {
            var d = missao.digo; if (d == null) return null;
            if (!d.gameObject.activeSelf) d.gameObject.SetActive(true);
            if (d.agente == null || !d.agente.isOnNavMesh) d.Configurar();
            return d;
        }

        /// <summary>28/11/2026 (BUG1 b18): ponto do NavMesh perto do jogador para o Digo aparecer, a pelo menos 1,3 m dele no
        /// plano (o NavMesh da Vila foi reassado em 26/11 e o ponto mais próximo de "2 m à frente" podia cair dentro da cápsula do
        /// jogador: o CharacterController o expulsava para cima e o Planador disparava). Tenta à frente, aos lados e atrás.</summary>
        Vector3 PontoDigoLivre()
        {
            var pj = jogador.Posicao; var f = jogador.transform.forward; f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward; f.Normalize();
            float[] angulos = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };
            foreach (var a in angulos)
            {
                var dir = Quaternion.Euler(0f, a, 0f) * f;
                var c = pj + dir * 2.2f;
                if (!NavMesh.SamplePosition(c, out var h, 1.5f, NavMesh.AllAreas)) continue;
                var dl = h.position - pj; dl.y = 0f;
                if (dl.magnitude >= 1.3f && Mathf.Abs(h.position.y - pj.y) < 1.5f) return h.position;
            }
            return pj + f * 2.2f;   // sem NavMesh livre: 2,2 m à frente, nunca no jogador
        }

        void DigoPerto()
        {
            var d = missao.digo; if (d == null) return;
            d.gameObject.SetActive(true); d.Configurar(); d.travaAnim = false;
            if (Vector3.Distance(d.transform.position, jogador.Posicao) > 5f)
            {
                var alvo = PontoDigoLivre();   // 28/11/2026 (BUG1 b18): nunca em cima do jogador (cápsula do Digo dentro da dele lançava o jogador)
                if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(alvo); else d.transform.position = alvo;
            }
            d.OlharPara(jogador.Posicao);
        }

        /// <summary>
        /// O Digo vai na frente até o ponto; se o jogador fica para trás (mais de 14 m), ele para e espera.
        /// 20/10/2026 (bug "depois de pegar a pipa do cachorro o Digo volta pros NPCs e não acontece mais nada"): empinando o
        /// jogador não anda (Jogo.cs: intent.dir só sem "empinando"), então o Digo ia sozinho até a Pracinha, parava e a missão
        /// ficava esperando o jogador chegar a 6 m — sem objetivo na tela (some em 5 s) e sem aviso. Agora: com a pipa no ar o
        /// Digo NÃO sai de perto (espera virado para o jogador, objetivo de novo na tela, F recolhe — AvisoPipaNaMissao); ficou
        /// para trás a pé, o objetivo volta na tela e o Digo chama uma vez com a fala da Bíblia ("Cola aí").
        /// </summary>
        IEnumerator SeguirDigo(Vector3 destino, string objetivo, System.Action ok)
        {
            int minha = ++seguirDigoGeracao;   // 20/10/2026: missão reiniciada no meio — o laço antigo sai e não puxa o Digo junto
            var d = missao.digo;
            if (!string.IsNullOrEmpty(objetivo)) ObjetivoDeNovo(objetivo);
            if (d == null) { ok(); yield break; }
            d.gameObject.SetActive(true); d.Configurar(); d.travaAnim = false;
            destino = NoNavMesh(destino);
            seguirDigoDestino = destino;   // 21/10/2026: porta do Hall (JogoHall) — o Digo que entra junto segue para cá
            gps.waypoints.Clear(); gps.AlternarMundo(destino.x, destino.z);
            bool esperando = false, esperandoPipa = false, chamou = false;
            if (JogadorComPipaFora()) { esperando = esperandoPipa = true; d.Parar(); d.OlharPara(jogador.Posicao); }
            else d.Ir(destino, 3.0f);
            while (true)
            {
                if (minha != seguirDigoGeracao) yield break;
                float dj = Vector3.Distance(d.transform.position, jogador.Posicao);
                bool chegou = Vector3.Distance(d.transform.position, destino) < 1.6f;
                // 20/10/2026: pipa no ar — o Digo espera onde está (não vai embora sozinho); o aviso do F é do AvisoPipaNaMissao
                if (JogadorComPipaFora())
                {
                    if (!esperandoPipa)
                    {
                        esperandoPipa = true;
                        if (!chegou) { esperando = true; d.Parar(); }
                        if (!string.IsNullOrEmpty(objetivo)) ObjetivoDeNovo(objetivo);
                    }
                    d.OlharPara(jogador.Posicao);
                    yield return new WaitForSeconds(0.2f);
                    continue;
                }
                if (esperandoPipa)
                {
                    // recolheu: segue viagem se o Digo estiver à vista (até 14 m); mais longe, ele espera o jogador chegar
                    esperandoPipa = false;
                    if (!chegou && dj <= 14f) { esperando = false; d.Ir(destino, 3.0f); }
                }
                if (chegou && dj < 6f) break;
                if (!chegou && dj > 14f && !esperando)
                {
                    esperando = true; d.Parar(); d.OlharPara(jogador.Posicao);
                    // 20/10/2026: ficou para trás — objetivo de novo na tela e o Digo chama (uma vez; fala da Bíblia, Prólogo cena 3)
                    if (!string.IsNullOrEmpty(objetivo)) ObjetivoDeNovo(objetivo);
                    if (!chamou && !dialogo.Ativo) { chamou = true; dialogo.Falar(null, Dialogo.F("Digo", "Vai ficar aí parado? O vento já virou. Cola aí.")); }
                }
                else if (esperando && dj < 6f) { esperando = false; d.Ir(destino, 3.0f); }
                else if (chegou) d.OlharPara(jogador.Posicao);
                // perdeu o caminho (fora do NavMesh): chega por teleporte para não travar a missão
                if (!chegou && d.agente != null && !d.agente.isOnNavMesh && dj < 8f) { d.transform.position = destino; }
                yield return new WaitForSeconds(0.2f);
            }
            d.Parar(); d.OlharPara(jogador.Posicao);
            gps.Limpar();
            seguirDigoDestino = null;
            ok();
        }

        // ---------------------------------------------------------------- 20/10/2026: pipa no ar durante a missão
        /// <summary>Sobe a cada SeguirDigo/LerVento novo: o laço de antes (missão reiniciada) sai sozinho.</summary>
        int seguirDigoGeracao, lerVentoGeracao;
        /// <summary>Lendo o vento com a pista "pipas" ainda aberta: empinar na Pracinha conta para ela (sem aviso de recolher).</summary>
        bool lerVentoPipasAberta;
        bool dicaPipaMissao;

        /// <summary>Empinando o jogador não anda (Jogo.cs, intent.dir só sem "empinando"): F recolhe a pipa.</summary>
        bool JogadorComPipaFora() => empinando;

        /// <summary>Mostra o objetivo de novo por 5 s (HudUI.Objetivo só reaparece quando o texto muda).</summary>
        void ObjetivoDeNovo(string texto)
        {
            hud.Objetivo("");
            hud.Objetivo(texto);
        }

        /// <summary>
        /// 20/10/2026: no Capítulo 1 nenhum passo espera a pipa no ar (Bíblia: eles estão "sem pipa"; a missão da demo que ensinava a
        /// empinar foi apagada em 19/10). Com a pipa no ar e uma missão do Cap. 1 esperando o jogador andar, a dica embaixo avisa que
        /// o F recolhe a pipa — senão o jogador fica parado empinando e "não acontece mais nada".
        /// </summary>
        IEnumerator AvisoPipaNaMissao()
        {
            var espera = new WaitForSeconds(0.5f);
            while (true)
            {
                bool mostrar = historia != null && historia.TemMissao && estado?.campanha != null && estado.campanha.capitulo == "cap01"
                               && JogadorComPipaFora() && !lerVentoPipasAberta && !dialogo.Ativo;
                if (mostrar != dicaPipaMissao)
                {
                    dicaPipaMissao = mostrar;
                    hud.Dica(mostrar ? "Segure Espaço para recolher a pipa — a missão continua com a pipa guardada" : "");
                }
                yield return espera;
            }
        }

        // ---------------------------------------------------------------- 1.1: conversar com a molecada
        // 11/11/2026 (item 6, Eduardo: "a missão do cachorro começa logo depois de falar com a Luna, antes estava certo"): desde
        // 04/11 (43470f020, Missao.MontarMundo) a molecada nasce AOS POUCOS depois do Continuar. Retomando o save no passo
        // "Converse com a molecada", este evento rodava no mesmo quadro, não achava nenhum Empinador_ perto da Pracinha e
        // concluía a 1.1 na hora (log: "começa cap01/1.1 no passo 8" / "missão 1.1 concluída" / "começa cap01/1.2" seguidos,
        // antes de "[Missao] … empinadores") — o mandado e o cachorro começavam sem a conversa. Agora espera a molecada nascer.
        int falarCriancaGeracao;
        const float CRIANCA_ESPERA_MAX = 120f;   // s: segurança; a molecada inteira nasce em poucos segundos

        Personagem CriancaDaPracinha()
        {
            Personagem crianca = null; float md = 40f;
            foreach (var p in FindObjectsByType<Personagem>(FindObjectsSortMode.None))
            {
                if (!p.name.StartsWith("Empinador_")) continue;
                float d = Vector3.Distance(p.transform.position, P("pracinha"));
                if (d < md) { md = d; crianca = p; }
            }
            return crianca;
        }

        IEnumerator FalarComCrianca(string objetivo, System.Action ok)
        {
            int minha = ++falarCriancaGeracao;
            if (!string.IsNullOrEmpty(objetivo)) hud.Objetivo(objetivo);
            Personagem crianca = CriancaDaPracinha();
            float esperou = 0f;
            while (crianca == null && missao.MontandoMundo && esperou < CRIANCA_ESPERA_MAX)
            {
                yield return new WaitForSeconds(0.25f);
                esperou += 0.25f;
                if (minha != falarCriancaGeracao) yield break;
                crianca = CriancaDaPracinha();
            }
            if (minha != falarCriancaGeracao) yield break;
            if (esperou > 0f) Debug.Log($"[Cap1] molecada da Pracinha: esperou {esperou:F1} s a criação ({(crianca != null ? crianca.name : "nenhuma")})");
            if (crianca == null) { Debug.LogWarning("[Cap1] nenhuma criança a 40 m da Pracinha: a conversa da 1.1 foi pulada"); ok(); yield break; }
            string nome = crianca.name.Substring("Empinador_".Length);
            Interativo i = null;
            i = Interativos.Criar("cap1_crianca", crianca.transform.position, $"conversar com {nome}", 2.4f, () =>
            {
                if (i != null) Destroy(i.gameObject);
                hud.Objetivo("");
                dialogo.Falar(ok, Dialogo.F(nome, "E aí! Achei que tu tinha sumido, faz tempo que não aparece aqui."),
                    Dialogo.F(nome, "O vento hoje tá virando toda hora. Fica esperto."));   // (proposta)
            });
            interativosCap.Add(i);
        }

        // ---------------------------------------------------------------- 1.2: Caiu!
        // 20/10/2026 (Eduardo: "o cachorro demora pra aparecer e fica esperando o jogador chegar perto pra correr"):
        // o cão nasce no começo do evento (escondido atrás da casa, já com modelo e NavMeshAgent prontos), sai correndo a tempo
        // de chegar logo depois que a pipa toca o chão, abocanha e foge NA HORA para longe (Cachorro.Fugir: pontos do NavMesh a
        // 60–120 m, muda de direção, cansa, para para provocar, volta a fugir com o jogador a ~8 m). O jogador alcança e
        // aperta E (ou encosta a 1,5 m) para pegar o mandado de volta; daí segue igual (Marreco chega primeiro).
        const float CAO_VEL_VEM = 5.5f;        // m/s, correndo até a pipa caída
        const float CAO_RAIO_FUGA = 170f;      // m em volta do portão: não foge para outro bairro
        const float CAO_ALCANCE_E = 2.4f;      // m, prompt "pegar o mandado" (E)
        const float CAO_ALCANCE_AUTO = 1.5f;   // m, encostou = pegou

        // 21/10/2026 (Eduardo, no build: "o cachorro não está pegando a pipa; a pipa desaparece e fica só o sinal de luz indo pra
        // longe, em lugares que o cachorro jamais conseguiria ir"). Causas: (1) os pontos do mandado têm altura fixa (y = 6,0) e
        // NoNavMesh (SamplePosition 6 m) pegava o ponto andável mais perto em 3D — o NavMesh é assado com todos os colisores, então
        // laje/telhado contam — e a pipa pousava/o cão nascia em cima das casas; (2) o cão tinha só 3 s para chegar e depois era
        // TELEPORTADO ao portão; (3) a pipa ia para um ponto fixo da raiz do cão (não a boca); (4) a fuga escolhia qualquer ponto do
        // NavMesh (telhados inclusive) e (5) o feixe usava AlturaChao (o PRIMEIRO colisor de cima: telhado) — o feixe ia sozinho
        // pelos telhados. Agora: pipa, cão e fuga só em chão alcançável a pé (ChaoAlcancavel), o cão chega correndo de verdade e
        // abocanha (PipaNaBoca, osso Jaw), e o feixe fica exatamente na pipa/no cão (GpsMapa.MarcarMundo).
        const float CAO_PEGA_DIST = 1.3f;      // m (raiz do cão até a pipa) para abocanhar
        const float CAO_BOCA = 0.45f;          // m antes da pipa onde a raiz do cão para (a boca fica em cima da pipa)
        const float CAO_ESPERA_MAX = 20f;      // s esperando o cão chegar correndo (antes 3 s e teleporte)

        IEnumerator Mandado(System.Action ok)
        {
            // a pipa cortada: do céu da Pracinha, passa por cima do telhado da casa G67 e desce atrás do portão da viela
            var ceu = P("mandado_ceu"); var telhado = P("mandado_telhado");
            // 21/10/2026: pousa num chão de verdade com caminho a pé desde o jogador (nunca laje/telhado/água/fora do mapa)
            var portao = ChaoAlcancavel.PontoAPe(P("mandado_portao"), jogador.Posicao);
            PrepararCachorroMandado(portao);   // 20/10/2026: antes da queda (não espera nada para aparecer)
            pipaMandado = Pipa.ConstruirMalha(new Color(0.95f, 0.45f, 0.15f));
            pipaMandado.name = "Mandado";
            pipaMandado.transform.localScale = Vector3.one * 0.7f;
            pipaMandado.transform.position = ceu;
            var rotulo = Interativos.Criar("cap1_mandado_rotulo", ceu, "", 0.01f, null);   // só marca (GPS segue o mandado)
            rotulo.ativo = false; interativosCap.Add(rotulo);
            hud.Toast("Caiu! Uma pipa foi cortada!", "neutro", 2.5f);
            dialogo.Falar(null, Dialogo.F("Digo", "Caiu! Corre, corre!"));   // (proposta)
            hud.Objetivo("Corra atrás do mandado!");
            var d = DigoPronto();
            if (d != null && d.agente != null && d.agente.isOnNavMesh) d.Ir(ChaoAlcancavel.PontoAPe(portao + Vector3.right * 3f, portao, 6f), 5.0f);   // 21/10/2026: nunca na laje
            var caminho = new[] { ceu, telhado + Vector3.up * 1.2f, telhado, new Vector3(portao.x, Mathf.Max(telhado.y - 2f, portao.y + 3f), portao.z + 1.5f), portao + Vector3.up * 0.15f };
            float[] tempos = { 3.2f, 1.2f, 1.5f, 1.3f };
            // 20/10/2026: o cão larga do esconderijo quando o tempo que falta da queda = tempo dele até o portão (+0,4 s:
            // chega logo depois da pipa tocar o chão, o jogador vê a pipa caída e o cão abocanhando)
            float quedaTotal = 0f; foreach (var tq in tempos) quedaTotal += tq;
            var bocaNoChao = PontoDaBoca(portao);
            float caoDist = cachorroMandado != null ? ComprimentoCaminho(cachorroMandado.transform.position, bocaNoChao) : 0f;
            float decorrido = 0f; bool caoSaiu = false;
            for (int k = 0; k < tempos.Length; k++)
            {
                for (float t = 0; t < 1f; t += Time.deltaTime / tempos[k])
                {
                    var p = Vector3.Lerp(caminho[k], caminho[k + 1], Mathf.SmoothStep(0, 1, t));
                    p += new Vector3(Mathf.Sin(Time.time * 3.1f) * 0.6f, 0, Mathf.Cos(Time.time * 2.3f) * 0.4f) * (k == 0 ? 1f : 0.2f);
                    pipaMandado.transform.position = p;
                    pipaMandado.transform.rotation = Quaternion.Euler(30f * Mathf.Sin(Time.time * 4f), Time.time * 140f, 20f * Mathf.Cos(Time.time * 3f));
                    gps.MarcarMundo(ChaoAlcancavel.Embaixo(p));   // 21/10/2026: o feixe logo embaixo da pipa que cai
                    decorrido += Time.deltaTime;
                    if (!caoSaiu && cachorroMandado != null && quedaTotal - decorrido <= caoDist / CAO_VEL_VEM - 0.4f)
                    { caoSaiu = true; cachorroMandado.IrPara(bocaNoChao, CAO_VEL_VEM); }
                    yield return null;
                }
            }
            pipaMandado.transform.position = portao + Vector3.up * 0.15f;
            pipaMandado.transform.rotation = Quaternion.Euler(80f, 20f, 0f);
            gps.MarcarMundo(portao);   // a pipa está no chão: o feixe nela
            var chao = portao;
            if (cachorroMandado != null)
            {
                // o cachorro de rua pega o mandado e foge
                var gc = cachorroMandado.gameObject;
                if (!caoSaiu) cachorroMandado.IrPara(bocaNoChao, CAO_VEL_VEM);
                hud.Objetivo("O cachorro tá indo pegar o mandado!");
                // 21/10/2026: espera o cão CHEGAR correndo (antes: 3 s e teleporte ao portão — o jogador nunca via o cão pegar).
                // O caminho dele até a pipa já foi conferido (PrepararCachorroMandado); se ele parar no meio, é mandado de novo.
                float esperou = 0f, parado = 0f, reenvio = 0f;
                while (gc != null && DistXZ(gc.transform.position, portao) > CAO_PEGA_DIST && esperou < CAO_ESPERA_MAX)
                {
                    esperou += Time.deltaTime; reenvio -= Time.deltaTime;
                    var ag = cachorroMandado.Agente;
                    float vel = ag != null && ag.isOnNavMesh ? ag.velocity.magnitude : 1f;
                    parado = vel < 0.2f ? parado + Time.deltaTime : 0f;
                    if (parado > 0.8f && reenvio <= 0f) { reenvio = 1f; cachorroMandado.IrPara(bocaNoChao, CAO_VEL_VEM); }
                    yield return null;
                }
                if (gc != null && DistXZ(gc.transform.position, portao) > CAO_PEGA_DIST)
                {
                    // caminho quebrado no Play (obstáculo móvel, carro parado): último recurso, e só fora da vista da câmera
                    float extra = 10f;
                    while (extra > 0f && !(PipaVerse.GTA4.VistaCamera.Escondido(gc.transform.position, 12f) && PipaVerse.GTA4.VistaCamera.Escondido(portao, 12f)))
                    { extra -= Time.deltaTime; yield return null; }
                    Debug.LogWarning($"[Mandado] cão não chegou à pipa em {CAO_ESPERA_MAX:F0} s (dist {DistXZ(gc.transform.position, portao):F1} m): reposicionado");
                    var ag = cachorroMandado.Agente;
                    if (ag != null && ag.isOnNavMesh) ag.Warp(bocaNoChao); else gc.transform.position = bocaNoChao;
                }
                // abocanha: para olhando a pipa um instante, a pipa vai para a BOCA (osso Jaw) e ele dispara
                cachorroMandado.PararOlhando(pipaMandado.transform.position);
                yield return new WaitForSeconds(0.3f);
                pipaMandado.AddComponent<PipaNaBoca>().Prender(gc.transform);
                // 21/10/2026: a fuga só escolhe chão de verdade (nada de telhado/laje/água); o caminho completo já é exigido no Cachorro
                cachorroMandado.filtroDestino = ChaoAlcancavel.EhChao;
                cachorroMandado.Fugir(() => jogador.Posicao, portao, CAO_RAIO_FUGA);
                dialogo.Falar(null, Dialogo.F("Digo", "O cachorro pegou o mandado! Vai atrás dele!"));   // (proposta)
                hud.Objetivo("Alcance o cachorro e pegue o mandado de volta");
                yield return CachorroFogeComMandado();
                // o cachorro larga o mandado no chão (chão de verdade, a pé) e volta a passear
                chao = ChaoAlcancavel.PontoAPe(gc.transform.position + gc.transform.forward * 0.6f, jogador.Posicao, 12f);
                var naBoca = pipaMandado.GetComponent<PipaNaBoca>(); if (naBoca != null) naBoca.Soltar();
                cachorroMandado.Seguir(null);
            }
            LimparInterativosCap();
            gps.Limpar();
            pipaMandado.transform.SetParent(null, true);
            pipaMandado.transform.position = chao + Vector3.up * 0.05f;
            pipaMandado.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            hud.Objetivo("");
            // o Marreco chega primeiro e pega
            var mg = CriarMarreco(ChaoAlcancavel.PontoAPe(chao + (P("marreco_vem") - chao).normalized * 14f, chao, 10f));   // 21/10/2026: nunca na laje
            marreco = mg.GetComponent<PersonagemMovel>();
            bool chegou = false;
            marreco.Ir(chao, 5.6f, () => chegou = true);
            float t2 = 10f;
            while (!chegou && t2 > 0f) { t2 -= Time.deltaTime; yield return null; }
            if (!chegou) marreco.transform.position = chao + Vector3.right * 0.6f;
            marreco.Parar();
            pipaMandado.transform.SetParent(mg.transform, true);
            pipaMandado.transform.localPosition = new Vector3(0.25f, 1.0f, 0.3f);
            pipaMandado.transform.localRotation = Quaternion.Euler(0f, 0f, 15f);
            marreco.OlharPara(jogador.Posicao);
            var d2 = DigoPronto(); if (d2 != null && d2.agente != null && d2.agente.isOnNavMesh) d2.Ir(ChaoAlcancavel.PontoAPe(chao + Vector3.left * 2f, chao, 4f), 4f);
            yield return new WaitForSeconds(0.6f);
            ok();
        }

        /// <summary>21/10/2026: onde a RAIZ do cão para para a boca ficar em cima da pipa (CAO_BOCA antes dela, do lado de onde ele vem).</summary>
        Vector3 PontoDaBoca(Vector3 pipaNoChao)
        {
            if (cachorroMandado == null) return pipaNoChao;
            var de = cachorroMandado.transform.position - pipaNoChao; de.y = 0f;
            if (de.sqrMagnitude < 0.01f) return pipaNoChao;
            var p = pipaNoChao + de.normalized * CAO_BOCA;
            return NavMesh.SamplePosition(p, out var h, 0.6f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - pipaNoChao.y) < 0.5f ? h.position : pipaNoChao;
        }

        /// <summary>20/10/2026: cão do mandado criado já no começo do evento, escondido em "cachorro_vem" (atrás da casa), parado
        /// olhando para o portão até a hora de correr. Sem modelo de cachorro: null (a missão segue sem o cão).
        /// 21/10/2026: o ponto de partida é chão de verdade COM caminho completo a pé até a pipa (ChaoAlcancavel.PontoAPe com o
        /// portão como referência) — antes era o NavMesh mais perto de um ponto a 6 m de altura (podia ser laje/telhado/ilha) e o
        /// cão nunca chegava.</summary>
        void PrepararCachorroMandado(Vector3 portao)
        {
            var velhoCao = GameObject.Find("Cachorro_Mandado"); if (velhoCao != null) Destroy(velhoCao);
            cachorroMandado = null;
            if (missao.modeloCachorro == null || missao.modeloCachorro.prefab == null) return;
            var gc = new GameObject("Cachorro_Mandado");
            var inicio = ChaoAlcancavel.PontoAPe(P("cachorro_vem"), portao, 30f);
            gc.transform.position = inicio;
            cachorroMandado = gc.AddComponent<Cachorro>();
            cachorroMandado.Configurar(missao.modeloCachorro);
            cachorroMandado.PararOlhando(portao);
        }

        /// <summary>20/10/2026: comprimento do caminho no NavMesh (linha reta se não houver caminho).</summary>
        static float ComprimentoCaminho(Vector3 de, Vector3 ate)
        {
            var c = new NavMeshPath();
            if (!NavMesh.CalculatePath(NoNavMesh(de, 2f), NoNavMesh(ate, 2f), NavMesh.AllAreas, c) || c.corners.Length < 2) return Vector3.Distance(de, ate);
            float s = 0f; for (int i = 1; i < c.corners.Length; i++) s += Vector3.Distance(c.corners[i - 1], c.corners[i]);
            return s;
        }

        static float DistXZ(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>20/10/2026: a perseguição. Termina quando o jogador aperta E perto do cão (CAO_ALCANCE_E) ou encosta
        /// nele (CAO_ALCANCE_AUTO). 21/10/2026: o feixe fica exatamente no cão (com a pipa na boca), não no telhado acima dele.</summary>
        IEnumerator CachorroFogeComMandado()
        {
            var gc = cachorroMandado.gameObject;
            bool pegou = false;
            Interativo pegar = Interativos.Criar("cap1_pegar_mandado", gc.transform.position, "pegar o mandado", CAO_ALCANCE_E, () => pegou = true);
            interativosCap.Add(pegar);
            while (!pegou)
            {
                if (gc == null) { gps.PararDeSeguir(); yield break; }
                pegar.transform.position = gc.transform.position;
                if (DistXZ(jogador.Posicao, gc.transform.position) <= CAO_ALCANCE_AUTO && Mathf.Abs(jogador.Posicao.y - gc.transform.position.y) < 1.5f) pegou = true;
                // item 4 (29/10/2026): o cão marcado no minimapa/mapa (ícone que anda com ele) e a rota/feixe "Cachorro" nele
                gps.Seguir("Cachorro", "cachorro", gc.transform.position);
                yield return null;
            }
            gps.PararDeSeguir();   // item 4 (29/10/2026): pegou o mandado = o marcador do cão some
            interativosCap.Remove(pegar); if (pegar != null) Destroy(pegar.gameObject);
        }

        /// <summary>Marreco (Bíblia: corredor, conhece caidouros e atalhos). Nome "Empinador_Marreco" para o Genies montar o
        /// avatar como nas outras crianças; o balão acha ele pelo nome "Marreco" (Dialogo.Orador).</summary>
        GameObject CriarMarreco(Vector3 pos)
        {
            var velho = GameObject.Find("Empinador_Marreco"); if (velho != null) Destroy(velho);
            var mj = missao.criancas != null && missao.criancas.Length > 1 ? missao.criancas[1] : missao.criancas[0];
            var raiz = new GameObject("Empinador_Marreco") { layer = Tri.CamadaMoradores };
            raiz.transform.position = pos;
            var inst = Instantiate(mj.prefab, raiz.transform);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            raiz.AddComponent<Personagem>().Reconfigurar(mj.clipes, mj.meta, "idle_peso");
#if GENIES_SDK
            Avatares.NpcsGenies.RemoverMeshy(raiz);
#endif
            raiz.AddComponent<PersonagemMovel>().Configurar();
            return raiz;
        }

        void MarrecoSai()
        {
            if (marreco == null) return;
            var m = marreco;
            m.Ir(NoNavMesh(P("cachorro_foge_2")), 4.5f, () => { if (m != null) Destroy(m.gameObject); });
            if (pipaMandado != null) { Destroy(pipaMandado, 6f); }
        }

        // ---------------------------------------------------------------- 1.3: leitura do vento
        /// <summary>
        /// 20/10/2026: as quatro pistas ganharam GPS (a mais perto ainda não lida) e contagem no objetivo — antes o objetivo sumia
        /// em 5 s e as pistas (até 17 m da Pracinha) não tinham marcador nenhum. Empinar a própria pipa na Pracinha conta como a
        /// pista das pipas (a fala dela já fala da linha deitando pro lado do vento).
        /// </summary>
        void LerVento(string objetivo, System.Action ok)
        {
            int minha = ++lerVentoGeracao;
            if (string.IsNullOrEmpty(objetivo)) objetivo = "Leia o vento";
            ObjetivoDeNovo(objetivo);
            var pistas = new (string ponto, string rotulo, string fala)[]
            {
                ("pracinha_sacola", "olhar a sacola no fio", "Olha a sacola lá em cima, no fio: ela estufa pro lado que o vento vai."),
                ("pracinha_folhas", "olhar as folhas no chão", "As folhas no chão correm junto com o vento. Repara pra onde elas vão."),
                ("pracinha_varal", "olhar a roupa no varal", "Roupa no varal não mente: incha pro lado que o vento sopra."),
                ("pracinha_pipas", "olhar as pipas da molecada", "E as pipas dos outros: a linha deita pro lado do vento."),
            };   // falas: proposta
            const int PIPAS = 3;   // índice da pista das pipas
            int total = pistas.Length, faltam = total;
            var marcas = new Interativo[total];
            void Concluir(int k)
            {
                if (minha != lerVentoGeracao || marcas[k] == null) return;   // já lida, ou missão reiniciada
                var pontoPista = marcas[k].transform.position;
                interativosCap.Remove(marcas[k]); Destroy(marcas[k].gameObject); marcas[k] = null;
                // T3 (20/10/2026): o avatar vira e OBSERVA a pista enquanto o Digo fala (animações aprovadas no Blender);
                // empinando (pista das pipas pela própria pipa no ar) ele continua segurando a linha
                if (!JogadorComPipaFora()) StartCoroutine(ObservarPista(minha, k, AlvoDaPista(k, pontoPista)));
                if (k == PIPAS) lerVentoPipasAberta = false;
                faltam--;
                dialogo.Falar(() =>
                {
                    if (minha != lerVentoGeracao) return;
                    if (faltam == 0) { lerVentoPipasAberta = false; gps.Limpar(); PerguntarVento(ok); }
                    else ObjetivoDeNovo($"{objetivo} ({total - faltam}/{total})");
                }, Dialogo.F("Digo", pistas[k].fala));
            }
            for (int k = 0; k < total; k++)
            {
                int kk = k;
                marcas[k] = Interativos.Criar("cap1_" + pistas[k].ponto, P(pistas[k].ponto), pistas[k].rotulo, 3.0f, () => Concluir(kk));
                interativosCap.Add(marcas[k]);
            }
            lerVentoPipasAberta = true;
            StartCoroutine(AcompanharLerVento(minha, marcas, PIPAS, Concluir));
        }

        /// <summary>20/10/2026: GPS na pista mais perto ainda não lida; pipa no ar perto da Pracinha conclui a pista das pipas.</summary>
        IEnumerator AcompanharLerVento(int minha, Interativo[] marcas, int pipas, System.Action<int> concluir)
        {
            var espera = new WaitForSeconds(0.25f);
            int alvoGps = -1;
            while (minha == lerVentoGeracao)
            {
                // todas destruídas sem terminar = missão reiniciada (LimparInterativosCap); terminou = PerguntarVento
                bool alguma = false;
                foreach (var m in marcas) if (m != null) { alguma = true; break; }
                if (!alguma) break;
                if (!dialogo.Ativo)
                {
                    var pr = P("pracinha");
                    if (marcas[pipas] != null && JogadorComPipaFora() && pipa.state == EstadoPipa.Voando
                        && new Vector2(jogador.Posicao.x - pr.x, jogador.Posicao.z - pr.z).magnitude < 45f)
                    {
                        concluir(pipas);
                        yield return espera;
                        continue;
                    }
                    int mais = -1; float md = float.MaxValue;
                    for (int k = 0; k < marcas.Length; k++)
                    {
                        if (marcas[k] == null) continue;
                        var q = marcas[k].transform.position;
                        float dd = new Vector2(q.x - jogador.Posicao.x, q.z - jogador.Posicao.z).sqrMagnitude;
                        if (dd < md) { md = dd; mais = k; }
                    }
                    if (mais >= 0 && (mais != alvoGps || gps.waypoints.Count == 0))
                    {
                        alvoGps = mais;
                        var q = marcas[mais].transform.position;
                        gps.waypoints.Clear(); gps.AlternarMundo(q.x, q.z);
                    }
                }
                yield return espera;
            }
            if (minha == lerVentoGeracao) lerVentoPipasAberta = false;
        }

        // ---------------------------------------------------------------- T3 (20/10/2026): o avatar observa cada pista
        /// <summary>Animação de observar de cada pista, na ordem das pistas do LerVento (sacola, folhas, varal, pipas).
        /// Feitas no Blender sobre o esqueleto do jogador (tools/agentes_20-10/T3): entrada → laço de observação → saída.</summary>
        static readonly string[] CLIPE_PISTA = { "pose_ler_vento_sacola", "pose_ler_vento_folhas", "pose_ler_vento_varal", "pose_ler_vento_pipas" };
        [System.Serializable] class LacoPista { public int quadros; public int[] laco; }
        static readonly Dictionary<string, LacoPista> lacoPista = new Dictionary<string, LacoPista>();
        static LacoPista LacoDe(string clipe)
        {
            if (lacoPista.TryGetValue(clipe, out var l)) return l;
            var ta = Resources.Load<TextAsset>(clipe);
            l = ta != null ? JsonUtility.FromJson<LacoPista>(ta.text) : null;
            if (l != null && (l.laco == null || l.laco.Length < 2 || l.laco[1] <= l.laco[0] || l.laco[1] >= l.quadros)) l = null;
            lacoPista[clipe] = l;
            return l;
        }

        /// <summary>Para onde olhar em cada pista: a peça real da cena (Cap1_PistasVento) ou, nas pipas, o céu a favor do vento
        /// (pipa empinada voa a favor do vento, a ~45°). Sem a peça, o ponto do interativo.</summary>
        Vector3 AlvoDaPista(int k, Vector3 ponto)
        {
            if (k == 3)
            {
                var para = Quaternion.Euler(0, vento.direcao, 0) * Vector3.back;
                return jogador.Posicao + para * 25f + Vector3.up * 25f;
            }
            string[] nomes = { "Sacola_Fio", "Folhas_Secas", "Varal_Vento" };
            var raiz = GameObject.Find("Cap1_PistasVento");
            var peca = raiz != null ? raiz.transform.Find(nomes[k]) : null;
            if (peca == null) return ponto + Vector3.up * (k == 0 ? 9.8f : k == 2 ? 1.5f : 0f);
            bool tem = false; var b = new Bounds(peca.position, Vector3.zero);
            foreach (var r in peca.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
            }
            if (!tem) return peca.position;
            if (k == 2) return new Vector3(b.center.x, b.min.y + 0.75f * b.size.y, b.center.z);   // a roupa, abaixo do fio
            return b.center;
        }

        /// <summary>
        /// Vira o jogador para a pista (0,45 s) e toca a observação: entrada, o laço enquanto o Digo fala (no mínimo 1,5 s) e a
        /// saída, que começa saindo do quadro do laço em que estava (mistura de 0,35 s) para não esperar o laço acabar.
        /// Entra e sai da pose com o peso da cena (0,3 s), sem corte. Missão reiniciada = solta na hora.
        /// </summary>
        IEnumerator ObservarPista(int minha, int k, Vector3 alvo)
        {
            if (k < 0 || k >= CLIPE_PISTA.Length) yield break;
            string clipe = CLIPE_PISTA[k];
            var lp = LacoDe(clipe);
            int nq = PoseCalculadaGenies.Quadros(clipe);
            if (lp == null || nq < 2 || !GeniesComPose || jogador.PoseCenaAtiva || jogador.congelado) yield break;
            int LA = lp.laco[0], LB = lp.laco[1];
            jogador.congelado = true;
            var dir = alvo - jogador.Posicao; dir.y = 0f;
            float y0 = jogador.facing, yAlvo = dir.sqrMagnitude > 0.01f ? Tri.YawDe(dir.normalized) : y0;
            float dy = Mathf.DeltaAngle(y0 * Mathf.Rad2Deg, yAlvo * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            const float VIRA = 0.45f, ENTRA = 0.3f, MISTURA = 0.35f, MIN_LACO = 1.5f;
            for (float t = 0f; t < VIRA && Mathf.Abs(dy) > 0.05f; t += Time.deltaTime)
            {
                if (minha != lerVentoGeracao) { jogador.congelado = false; yield break; }
                jogador.Virar(y0 + dy * Mathf.SmoothStep(0f, 1f, t / VIRA));
                yield return null;
            }
            jogador.Virar(yAlvo);
            var o = jogador.Posicao; var rot = Tri.Rot(yAlvo);
            float q = 0f, tLaco = 0f, tEntrada = 0f;
            while (minha == lerVentoGeracao)
            {
                float dt = Time.deltaTime;
                tEntrada += dt;
                jogador.PesoCena = Mathf.SmoothStep(0f, 1f, tEntrada / ENTRA);
                q += dt * 30f;
                if (q >= LA) tLaco += dt;
                if (q >= LB) q = LA + Mathf.Repeat(q - LA, LB - LA);          // LA e LB são a mesma pose (emenda do Blender)
                jogador.PoseCena(clipe, q, o, rot);
                if (q >= LA && tLaco >= MIN_LACO && !dialogo.Ativo) break;
                yield return null;
            }
            // saída: do quadro do laço em que estava para a saída gravada (LB → fim)
            float qLaco = q;
            for (float t = 0f; minha == lerVentoGeracao; t += Time.deltaTime)
            {
                float qs = LB + t * 30f;
                if (qs >= nq - 1) break;
                float resta = (nq - 1 - qs) / 30f;
                jogador.PesoCena = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, resta / ENTRA));
                float pesoLaco = 1f - Mathf.SmoothStep(0f, 1f, t / MISTURA);
                jogador.PoseCenaTransicao(clipe, qs, o, rot, clipe, qLaco, pesoLaco);
                yield return null;
            }
            jogador.FimPoseCena(); jogador.PesoCena = 1f;
            jogador.congelado = false;
        }

        /// <summary>Pergunta com a resposta certa calculada do vento real do jogo (Vento.direcao: 0 = sopra para −Z).</summary>
        void PerguntarVento(System.Action ok)
        {
            hud.Objetivo("");
            var para = Quaternion.Euler(0, vento.direcao, 0) * Vector3.back;
            // lados da Vila: −Z sobe o morro (Pracinha), +Z desce para a avenida, +X vai para o campinho
            var lados = new (string texto, Vector3 dir)[]
            {
                ("Pro alto do morro", Vector3.back), ("Pra avenida", Vector3.forward),
                ("Pro lado do campinho", Vector3.right), ("Pro lado das lajes do fundo", Vector3.left),
            };
            int certo = 0; float melhor = -2f;
            for (int k = 0; k < lados.Length; k++) { float d = Vector3.Dot(para, lados[k].dir); if (d > melhor) { melhor = d; certo = k; } }
            var esc = GetComponent<EscolhaUI>();
            var textos = new string[lados.Length];
            for (int k = 0; k < lados.Length; k++) textos[k] = lados[k].texto;
            esc.Perguntar("Digo", "E aí, pra onde o vento tá soprando?", textos, k =>
            {
                estado.campanha.Gravar("cap1_vento_acertou", k == certo ? "sim" : "nao");
                estado.Salvar();
                if (k == certo) dialogo.Falar(ok, Dialogo.F("Digo", "Isso! Tá vendo? Tu não esqueceu tudo, não."));
                else dialogo.Falar(ok, Dialogo.F("Digo", $"Nada, olha a sacola de novo... É {lados[certo].texto.ToLowerInvariant()}. Mas tá valendo."));
            });
        }

        // ---------------------------------------------------------------- resenha
        void SentarCalcada(bool sentar)
        {
            jogador.poseFixa = sentar ? "sentado" : null;
            jogador.congelado = sentar;
            var dp = missao.digoP;
            if (dp != null) { missao.digo.travaAnim = sentar; dp.Tocar(sentar ? (dp.Tem("sentado") ? "sentado" : "idle_peso") : "idle_peso", 0.4f); }
            if (sentar && missao.digo != null) missao.digo.OlharPara(jogador.Posicao);
        }
    }
}

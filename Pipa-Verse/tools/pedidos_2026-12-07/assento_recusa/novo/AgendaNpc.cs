using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Agenda do morador pedestre (08/10/2026, design/gdd/npcs-reelo-city.md §3.2–3.3; Eduardo: "cada rota, cada objeto, cada
    /// animação precisa ser mapeada e aparecer no tempo certo"). Em vez de dar voltas sem fim, ele vai de um lugar a outro e faz o que
    /// aquele lugar pede, escolhido pela ficha (VidaNpc) e pela idade:
    ///  • sentar no banco (mais quem tem pouca energia; idoso fica mais) — chega pela frente, vira de costas para o encosto, "sentar",
    ///    "sentado" e "levantar" (animações aprovadas do jogador);
    ///  • olhar vitrine (curiosos) / comprar na barraca (sociáveis) — de frente, olhando o objeto;
    ///  • entrar em casa (porta de térreo) — entra e some; volta a sair minutos depois;
    ///  • brincar no campinho (crianças) — corre entre pontos do campinho;
    ///  • passear — um trecho da volta de quarteirão pela calçada.
    /// Duas pessoas paradas no mesmo lugar (sociáveis) conversam entre si (balões alternados).
    /// Briga, fuga e conversa com o jogador (VidaNpc) têm prioridade: a agenda espera e retoma.
    /// </summary>
    [RequireComponent(typeof(NavegacaoNpc))]
    public class AgendaNpc : MonoBehaviour
    {
        enum Fase { Escolher, Indo, Fazendo, Saindo }
        enum Atividade { Passear, Sentar, Vitrine, Barraca, Casa, Brincar }

        NavegacaoNpc nav; VidaNpc vida; Personagem p; Morador m; Avatares.AvatarJogador av;
        /// <summary>07/12/2026: assentos onde a perna DESTE morador não alcança o chão (sola > PE_NO_AR_MAX depois da conta): ele não volta a eles.</summary>
        readonly System.Collections.Generic.HashSet<LugaresCidade.Lugar> recusadosPorMim = new System.Collections.Generic.HashSet<LugaresCidade.Lugar>();
        /// <summary>m: sola acima do chão real a partir da qual o assento não serve para este corpo (contato na malha ≤ 8 mm).</summary>
        public static float PE_NO_AR_MAX = 0.008f;
        LugaresCidade.Lugar EscolherServe(LugaresCidade.Tipo t, Vector3 de, float r, System.Random rr)
        {
            for (int i = 0; i < 4; i++) { var l = LugaresCidade.Instancia.Escolher(t, de, r, rr); if (l == null || !recusadosPorMim.Contains(l)) return l; }
            return null;
        }
        LugaresCidade.Lugar lugar; Fase fase; Atividade atv; float tFim, tFase, proximaChecagem, proximaFalaPar;
        bool crianca, idoso; AgendaNpc par;
        GestosNpc gestos; GestosNpc.Gesto gestoLugar; float proximoGole;
        Vector3 levDe, levPara, raiz0; float levYaw;   // 22/11/2026 (T29): levantar do banco — do assento até a chegada, à frente do banco
        Vector3 trocaDe, levEmPe; float tSaidaMist = -1f;   // 04/12/2026 (ep. 6): troca com mistura (sentar: trocaDe→raiz0; levantar: levDe→levEmPe)
        readonly System.Random rnd = new System.Random();

        public bool Ocupada => fase == Fase.Fazendo;
        /// <summary>Dentro de casa (GrupoNpc: o amigo entra junto).</summary>
        public bool Escondido => fase == Fase.Fazendo && atv == Atividade.Casa;
        /// <summary>Sentado no banco ou levantando dele (22/11/2026, T29: levantando ninguém o tira dali no meio).</summary>
        public bool Sentado => (fase == Fase.Fazendo || fase == Fase.Saindo) && atv == Atividade.Sentar;
        public Vector3? PosicaoLugar => lugar != null ? lugar.chegada : (Vector3?)null;
        /// <summary>Pode virar acompanhante agora (não está sentado/dentro de casa).</summary>
        public bool PodeAgrupar => !(fase == Fase.Fazendo && (atv == Atividade.Sentar || atv == Atividade.Casa)) && !(fase == Fase.Indo && atv == Atividade.Casa) && fase != Fase.Saindo;

        /// <summary>Vira acompanhante de um grupo: solta o lugar reservado e para a própria agenda (o GrupoNpc conduz).</summary>
        public void SoltarParaGrupo()
        {
            Liberar(); gestos?.Parar();
            if (nav != null) { nav.AgendaAnima = false; nav.IrPara(null); }
            if (vida != null) vida.olharPadrao = null;
            enabled = false;
        }
        public string Descricao => $"{atv} {fase}{(lugar != null ? " " + lugar.nome : "")}";

        void Start()
        {
            nav = GetComponent<NavegacaoNpc>(); vida = GetComponent<VidaNpc>(); p = GetComponent<Personagem>(); m = GetComponent<Morador>();
            av = GetComponent<Avatares.AvatarJogador>(); gestos = GetComponent<GestosNpc>();
            crianca = av != null && av.alturaAlvo > 0.5f && av.alturaAlvo < 1.5f;
            idoso = vida != null && vida.ficha != null && vida.ficha.ene <= 0.3f;
            fase = Fase.Escolher; tFim = Time.time + (float)rnd.NextDouble() * 20f;   // cada um começa num momento
        }

        float proxNoite;
        bool EmBriga => (GetComponent<ReacaoNpc>() is ReacaoNpc r && r.Ativo) || (GetComponent<RevideNpc>() is RevideNpc v && v.Ativo);
        bool Interrompido => vida != null && (vida.Conversando || vida.Irritacao >= 0.6f) || (GetComponent<ReacaoNpc>() is ReacaoNpc r && r.Ativo) || (GetComponent<RevideNpc>() is RevideNpc v && v.Ativo);

        void Update()
        {
            // 22/11/2026 (T29, Eduardo: "ficaram dentro do banco quando se levantaram"): levantando do banco a navegação está
            // suspensa (Suspender) e a fase é Saindo — esta linha saía antes de contar o tempo e o morador ficava PARA SEMPRE de pé
            // no lugar do assento, com as pernas atravessando o banco. Saindo também passa.
            if (nav == null || !nav.Ativa && fase != Fase.Fazendo && fase != Fase.Saindo && !aproximando) return;   // 04/12/2026 (ep. 6): na aproximação a navegação está suspensa
            if (LugaresCidade.Instancia == null || !LugaresCidade.Instancia.Pronto) return;
            if (Interrompido)
            {
                if (aproximando && EmBriga) { Desistir(); return; }   // 04/12/2026 (ep. 6): briga na aproximação a pé larga o banco (Liberar religa a navegação)
                // sentado/escondido não interrompe (ninguém conversa com quem está dentro de casa); andando, a VidaNpc manda
                if (aproximando) { }                                  // 04/12/2026 (ep. 6): conversa/irritação a ≤ 0,6 m do banco: segue andando e senta
                else if (fase == Fase.Fazendo && (atv == Atividade.Sentar || atv == Atividade.Casa)) { }
                else if (fase == Fase.Saindo && !EmBriga) { }                // T29: conversa/irritação não deixa ninguém de pé dentro do banco
                else if (fase == Fase.Saindo) { Terminar(); return; }       // briga: a reação assume o corpo; a navegação volta depois dela
                else return;
            }
            tFase += Time.deltaTime;
            // anoiteceu: larga o que está fazendo e vai para casa (quem está sentado levanta primeiro)
            if (CicloDiaNoite.Noite > 0.6f && atv != Atividade.Casa && fase != Fase.Escolher && Time.time >= proxNoite)
            {
                proxNoite = Time.time + 3f + (float)rnd.NextDouble() * 10f;
                if (fase == Fase.Indo) { Desistir(); return; }
                if (fase == Fase.Fazendo) { if (atv == Atividade.Sentar) tFim = Mathf.Min(tFim, Time.time); else { Terminar(); return; } }
            }
            switch (fase)
            {
                case Fase.Escolher: if (Time.time >= tFim) Escolher(); break;
                case Fase.Indo:
                    if (aproximando) Aproximar();                                   // 04/12/2026 (ep. 6): o resto até o banco a pé
                    else if (nav.Chegou) { if (!ComecarAproximar()) Chegar(); }
                    else if (nav.SemCaminho || tFase > 90f) Desistir();
                    break;
                case Fase.Fazendo: Fazer(); break;
                case Fase.Saindo: Levantar(); break;
            }
        }

        // ---------------------------------------------------------------- escolher
        void Escolher()
        {
            var f = vida != null ? vida.ficha : null;
            float soc = f?.soc ?? 0.5f, cur = f?.cur ?? 0.5f, ene = f?.ene ?? 0.5f;
            // pesos pela ficha e idade (design §3.2)
            float wBanco = (1f - ene) * 1.2f + (idoso ? 2f : 0f);
            float wVitrine = cur * 1.1f * (crianca ? 0.4f : 1f);
            float wBarraca = soc * 0.9f;
            float wCasa = 0.5f;
            float wBrincar = crianca ? 2.2f : 0f;
            float wPassear = 0.35f + ene * 0.3f;
            // à noite quase todo mundo vai para casa (09/10: "quando escurecer, a rua quase vazia")
            float noite = CicloDiaNoite.Noite;
            if (noite > 0f)
            {
                float k = 1f - 0.92f * noite;
                wBanco *= k; wVitrine *= k; wBarraca *= k; wBrincar *= k * k; wPassear *= k;
                wCasa += 14f * noite;
            }
            float tot = wBanco + wVitrine + wBarraca + wCasa + wBrincar + wPassear, x = (float)rnd.NextDouble() * tot;
            Atividade a = Atividade.Passear;
            if ((x -= wBanco) < 0) a = Atividade.Sentar; else if ((x -= wVitrine) < 0) a = Atividade.Vitrine;
            else if ((x -= wBarraca) < 0) a = Atividade.Barraca; else if ((x -= wCasa) < 0) a = Atividade.Casa;
            else if ((x -= wBrincar) < 0) a = Atividade.Brincar;
            LugaresCidade.Tipo? tipo = a switch
            {
                Atividade.Sentar => LugaresCidade.Tipo.Banco, Atividade.Vitrine => LugaresCidade.Tipo.Vitrine, Atividade.Barraca => LugaresCidade.Tipo.Barraca,
                Atividade.Casa => LugaresCidade.Tipo.Porta, Atividade.Brincar => LugaresCidade.Tipo.Campinho, _ => (LugaresCidade.Tipo?)null
            };
            lugar = null;
            if (tipo.HasValue) lugar = EscolherServe(tipo.Value, transform.position, a == Atividade.Brincar ? 300f : 160f, rnd);
            // sem lugar livre desse tipo por perto: tenta outro tipo antes de só passear
            if (tipo.HasValue && lugar == null)
                foreach (var alt in new[] { LugaresCidade.Tipo.Banco, LugaresCidade.Tipo.Barraca, LugaresCidade.Tipo.Vitrine, LugaresCidade.Tipo.Porta })
                {
                    // 10/11/2026 (Eduardo: Centro vazio): quem queria banco/vitrine/barraca e não achou não vai para casa (sumia da rua
                    // de dia — no Centro, 24 de 77 "em casa" às 9h40); passeia. Casa só quando foi a escolha
                    if (alt == LugaresCidade.Tipo.Porta && a != Atividade.Casa) continue;
                    lugar = EscolherServe(alt, transform.position, 160f, rnd);
                    if (lugar != null) { a = alt == LugaresCidade.Tipo.Banco ? Atividade.Sentar : alt == LugaresCidade.Tipo.Barraca ? Atividade.Barraca : alt == LugaresCidade.Tipo.Vitrine ? Atividade.Vitrine : Atividade.Casa; break; }
                }
            if (tipo.HasValue && lugar == null) a = Atividade.Passear;
            atv = a;
            if (lugar != null)
            {
                lugar.ocupado++;
                // v3: para sentar no banco pelos clipes de cadeira, o caminho termina EXATAMENTE onde o clipe cadeira_sentar começa em pé (para a 2 cm)
                if (lugar.tipo == LugaresCidade.Tipo.Banco && AssentoNpc.Clipes(p)) nav.IrParaExato(AssentoNpc.Chegada(lugar, p), AssentoNpc.PARAR_NO_BANCO);
                else nav.IrPara(lugar.chegada);
            }
            else nav.IrPara(null);                                   // passear: volta de quarteirão por um tempo
            fase = Fase.Indo; tFase = 0f;
            if (atv == Atividade.Passear)
            {
                fase = Fase.Fazendo; tFim = Time.time + 25f + (float)rnd.NextDouble() * 50f;
                // às vezes anda mexendo no celular (só braços/cabeça; as pernas seguem andando)
                if (gestos != null && rnd.NextDouble() < PCelular() * 0.35f) gestos.Tocar(GestosNpc.Gesto.Celular, (float)(tFim - Time.time) * (0.4f + 0.5f * (float)rnd.NextDouble()));
            }
        }

        void Desistir() { Liberar(); gestos?.Parar(); fase = Fase.Escolher; tFim = Time.time + 1f; }

        // chance de pegar o celular / beber algo, pela idade e pela ficha
        float PCelular() => idoso ? 0.08f : crianca ? 0.15f : 0.30f + 0.25f * (vida != null && vida.ficha != null ? 1f - vida.ficha.soc : 0.5f);
        float PBeber() => crianca ? 0.15f : 0.35f;

        GestosNpc.Gesto SortearGestoLugar(bool podeBeber)
        {
            double x = rnd.NextDouble(); float pc = PCelular(), pb = podeBeber ? PBeber() : 0f;
            if (x < pc) return GestosNpc.Gesto.Celular;
            if (x < pc + pb) return GestosNpc.Gesto.Beber;
            return GestosNpc.Gesto.Nenhum;
        }

        /// <summary>Gesto do lugar (celular em laço; golinhos de tempos em tempos), quando não está conversando.</summary>
        void GestoDoLugar(bool conversando)
        {
            if (gestos == null || conversando) return;
            if (gestoLugar == GestosNpc.Gesto.Celular && gestos.Livre) gestos.Tocar(GestosNpc.Gesto.Celular, 8f + (float)rnd.NextDouble() * 20f);
            else if (gestoLugar == GestosNpc.Gesto.Beber && gestos.Livre && Time.time >= proximoGole)
            {
                gestos.Tocar(GestosNpc.Gesto.Beber, 5.9f);                     // um ciclo: leva à boca, 2 goles, baixa
                proximoGole = Time.time + 12f + (float)rnd.NextDouble() * 18f;
            }
        }

        void Liberar()
        {
            if (aproximando) { aproximando = false; nav.AgendaAnima = false; nav.Suspender(false); }   // 04/12/2026 (ep. 6): religa a navegação
            AssentoNpc.Sentar(gameObject, null, 0f); if (lugar != null) { lugar.ocupado = Mathf.Max(0, lugar.ocupado - 1); lugar = null; } if (par != null) { par.par = null; par = null; }
        }

        // ---------------------------------------------------------------- chegar e fazer
        void Chegar()
        {
            fase = Fase.Fazendo; tFase = 0f;
            float dur;
            switch (atv)
            {
                case Atividade.Sentar:
                    dur = idoso ? 90f + (float)rnd.NextDouble() * 120f : 30f + (float)rnd.NextDouble() * 70f;
                    nav.AgendaAnima = true; nav.Suspender(true);
                    // 26/11/2026 (P04 SENTAR v3): com os clipes de cadeira a raiz vai de uma vez para o referencial do banco e o passo é do clipe
                    // (sem teleporte: a raiz começa onde o clipe começa em pé = onde o NPC está; o que faltar até o referencial do banco entra em MISTURA_RAIZ s)
                    // 04/12/2026 (ep. 6, Morador 94: pé 61 cm num quadro): cadeira_sentar com mistura MISTURA_TROCA; a raiz vai daqui até a do clipe (pelos pés)
                    // com o peso do mixer (Fazer) e depois ao assento no MISTURA_RAIZ
                    if (AssentoNpc.Clipes(p)) { float yo = Tri.YawDe(lugar.olhar); trocaDe = transform.position; raiz0 = AssentoNpc.RaizPelosPes(p, "cadeira_sentar", yo, transform.position.y, AssentoNpc.RaizDe(transform.position, yo, p)); m.Reposicionar(trocaDe, yo); p.Tocar("cadeira_sentar", AssentoNpc.MISTURA_TROCA); }
                    else p?.Tocar("sentar", 0.25f);
                    break;
                case Atividade.Casa:
                    dur = 40f + (float)rnd.NextDouble() * 120f;
                    if (CicloDiaNoite.Noite > 0.5f) dur = 150f + (float)rnd.NextDouble() * 300f;   // de noite fica em casa (sai de novo de manhã)
                    nav.Suspender(true); Mostrar(false);
                    break;
                case Atividade.Vitrine: dur = 6f + (float)rnd.NextDouble() * 14f; nav.AgendaAnima = true; break;
                case Atividade.Barraca: dur = 15f + (float)rnd.NextDouble() * 30f; nav.AgendaAnima = true; break;
                case Atividade.Brincar: dur = 30f + (float)rnd.NextDouble() * 60f; break;
                default: dur = 20f; break;
            }
            tFim = Time.time + dur;
            gestoLugar = atv == Atividade.Sentar ? SortearGestoLugar(true) : atv == Atividade.Barraca ? SortearGestoLugar(true)
                       : atv == Atividade.Vitrine ? (rnd.NextDouble() < PCelular() * 0.6f ? GestosNpc.Gesto.Celular : GestosNpc.Gesto.Nenhum) : GestosNpc.Gesto.Nenhum;
            proximoGole = Time.time + 3f + (float)rnd.NextDouble() * 6f;
            if (atv == Atividade.Casa) gestos?.Parar();
        }

        void Fazer()
        {
            switch (atv)
            {
                case Atividade.Passear:
                    if (Time.time >= tFim) { fase = Fase.Escolher; tFim = Time.time + 0.5f; }
                    return;
                case Atividade.Sentar:
                    {
                        // desliza do ponto de chegada para o assento virado para a frente do banco. 22/11/2026 (T29): junto com o
                        // "sentar" (mesma curva do Morador/RecolherNoite), e não mais em 0,6 s: antes o corpo chegava ao assento ainda
                        // quase em pé e as canelas passavam por dentro do banco
                        float u = Tri.Smooth(Mathf.Clamp01(tFase / (DurSentar * 0.8f)));
                        var alvo = new Vector3(lugar.pos.x, lugar.chegada.y, lugar.pos.z);
                        // 04/12/2026 (ep. 6): nos primeiros MISTURA_TROCA s (pelo tempo da fase, nunca por PesoMistura < 1: o Tocar(sentado, 0,3) adiante é outra troca)
                        // a raiz vai de trocaDe a raiz0 com o peso do mixer; depois raiz0 → assento no MISTURA_RAIZ, como antes
                        bool naTroca = AssentoNpc.Clipes(p) && tFase < AssentoNpc.MISTURA_TROCA; if (naTroca) p.RaizNaMistura();
                        var pos = !AssentoNpc.Clipes(p) ? Vector3.Lerp(lugar.chegada, alvo, u)
                                : naTroca ? Vector3.Lerp(trocaDe, raiz0, p.PesoMistura)
                                : Vector3.Lerp(raiz0, AssentoNpc.Raiz(lugar, p), Mathf.Clamp01((tFase - AssentoNpc.MISTURA_TROCA) / AssentoNpc.MISTURA_RAIZ));
                        m.Reposicionar(pos, Tri.YawDe(lugar.olhar));
                        AssentoNpc.Sentar(gameObject, lugar, u);   // 23/11/2026 (P04): corpo no assento medido na malha, pés no chão
                        // 25/11/2026 (P04 patch 12): lugar sem solução na malha nem com a coxa alta: RECUSADO — levanta e o lugar sai da lista
                        { var asn = GetComponent<AssentoNpc>(); if (asn != null && asn.Recusado && lugar != null) { lugar.cap = 0; Debug.Log($"[Assento] {name}: {lugar.nome} recusado (sem solução na malha)"); p?.Tocar(AssentoNpc.Nome(p, "levantar"), 0.2f); gestos?.Parar(); ComecarLevantar(); return; } }
                        // 07/12/2026 (sessão 0f182f76, Morador 93: sola 84 mm no ar no Banco_passeio_005 — perna curta para o tampo de 50 cm): resolvida a conta
                        // dos pés (1 s depois de sentado), se a sola ficou acima de PE_NO_AR_MAX este assento não serve para ESTE corpo: levanta e não volta a ele.
                        if (m != null && lugar != null && tFase > (p != null ? p.Duracao(AssentoNpc.Nome(p, "sentar")) : 1.5f) + 1.0f && Mathf.Max(m.ResiduoPeE, m.ResiduoPeD) > PE_NO_AR_MAX)
                        { recusadosPorMim.Add(lugar); Debug.Log($"[Assento] {name}: {lugar.nome} não serve para este corpo (sola {Mathf.Max(m.ResiduoPeE, m.ResiduoPeD) * 1000f:F0} mm no ar) — levanta"); p?.Tocar(AssentoNpc.Nome(p, "levantar"), 0.2f); gestos?.Parar(); ComecarLevantar(); return; }
                        if (tFase > (p != null ? p.Duracao(AssentoNpc.Nome(p, "sentar")) : 1.5f)) p?.Tocar(AssentoNpc.Nome(p, "sentado"), 0.3f);
                        if (vida != null) vida.olharPadrao = null;
                        if (tFase > (p != null ? p.Duracao(AssentoNpc.Nome(p, "sentar")) : 1.5f) + 0.5f) GestoDoLugar(false);
                        if (Time.time >= tFim) { p?.Tocar(AssentoNpc.Nome(p, "levantar"), 0.2f); gestos?.Parar(); ComecarLevantar(); }
                        return;
                    }
                case Atividade.Casa:
                    if (Time.time >= tFim) { Mostrar(true); nav.Suspender(false); fase = Fase.Escolher; tFim = Time.time + 2f; Liberar(); }
                    return;
                case Atividade.Vitrine:
                case Atividade.Barraca:
                    {
                        // de frente para o objeto, olhando para ele; conversa com outro morador parado ali
                        var y = Mathf.LerpAngle(m.Yaw * Mathf.Rad2Deg, Tri.YawDe(par != null ? par.transform.position - transform.position : lugar.olhar) * Mathf.Rad2Deg, 0.1f) * Mathf.Deg2Rad;
                        m.Reposicionar(transform.position, y);
                        if (vida != null) vida.olharPadrao = par != null ? par.transform.position + Vector3.up * 1.45f : lugar.pos + lugar.olhar * 1.2f + Vector3.up * 1.2f;
                        p?.Tocar("idle_peso", 0.4f);
                        Conversar();
                        GestoDoLugar(par != null);
                        if (Time.time >= tFim) Terminar();
                        return;
                    }
                case Atividade.Brincar:
                    {
                        // corre entre pontos do campinho
                        if (nav.Chegou || tFase > 12f)
                        {
                            var outro = LugaresCidade.Instancia.Escolher(LugaresCidade.Tipo.Campinho, transform.position, 40f, rnd);
                            if (outro != null) nav.IrPara(outro.chegada);
                            tFase = 0f;
                        }
                        if (Time.time >= tFim) Terminar();
                        return;
                    }
            }
        }

        /// <summary>Dois moradores sociáveis parados no mesmo lugar conversam (falas alternadas, de frente um para o outro).</summary>
        void Conversar()
        {
            if (vida == null || vida.ficha == null || vida.ficha.soc < 0.45f) return;
            if (par == null && Time.time > proximaChecagem)
            {
                proximaChecagem = Time.time + 2f;
                foreach (var o in FindObjectsByType<AgendaNpc>(FindObjectsSortMode.None))
                {
                    if (o == this || o.par != null || !o.Ocupada || o.vida == null || o.vida.ficha == null || o.vida.ficha.soc < 0.45f) continue;
                    if ((o.atv != Atividade.Vitrine && o.atv != Atividade.Barraca) || (o.transform.position - transform.position).sqrMagnitude > 3.5f * 3.5f) continue;
                    par = o; o.par = this; proximaFalaPar = Time.time + 1f; o.proximaFalaPar = Time.time + 3.5f;
                    break;
                }
            }
            if (par != null && Time.time >= proximaFalaPar)
            {
                var l = vida.ficha.falas.conversa;
                if (l != null && l.Length > 0 && vida.Falar(l[rnd.Next(l.Length)], true, 3f))
                {
                    proximaFalaPar = Time.time + 7f + (float)rnd.NextDouble() * 3f;
                    if (gestos != null && rnd.NextDouble() < 0.4f + vida.ficha.soc * 0.5f) gestos.Tocar(GestosNpc.Gesto.Gesticular, 3.2f);   // fala com as mãos
                }
            }
        }

        float DurSentar => p != null ? Mathf.Max(0.5f, p.Duracao(AssentoNpc.Nome(p, "sentar"))) : 1.5f;
        float DurLevantar => p != null ? Mathf.Max(0.5f, p.Duracao(AssentoNpc.Nome(p, "levantar"))) : 1.4f;

        /// <summary>04/12/2026 (ep. 6, ninguém desliza — Morador 96): o ponto em pé ideal do banco é puxado para o NavMesh (até 0,4 m; o banco recorta a
        /// malha) e o resto ia no MISTURA_RAIZ (0,25 s) com os dois pés no chão. Agora o que falta (APROX_MIN…APROX_MAX m) é ANDADO fora do NavMesh,
        /// com o andar no ritmo da velocidade, freado por cos² Δ (sem andar de lado) e girando parado no máximo NavegacaoNpc.GIRO_PARADO_GRAUS/s.</summary>
        public static float APROX_VEL = 0.6f, APROX_MIN = 0.03f, APROX_MAX = 0.6f;
        bool aproximando; Vector3 aproxAlvo;
        bool ComecarAproximar()
        {
            if (atv != Atividade.Sentar || lugar == null || !AssentoNpc.Clipes(p)) return false;
            var e = AssentoNpc.EmPe(AssentoNpc.Raiz(lugar, p), Tri.YawDe(lugar.olhar), p); e.y = transform.position.y;
            var d = e - transform.position; d.y = 0f;
            if (d.magnitude <= APROX_MIN || d.magnitude > APROX_MAX) return false;
            // nada no caminho (perna de banco, lixeira, outra pessoa): esfera de 0,15 m a 0,3 m do chão, parando 0,15 m antes do ponto
            var o = transform.position + Vector3.up * 0.3f;
            if (Physics.SphereCast(o, 0.15f, d.normalized, out _, Mathf.Max(0f, d.magnitude - 0.15f), Tri.MascaraCenario | (1 << Tri.CamadaMoradores), QueryTriggerInteraction.Ignore)) return false;
            nav.AgendaAnima = true; nav.Suspender(true);
            aproximando = true; aproxAlvo = e; return true;
        }
        void Aproximar()
        {
            float dt = Time.deltaTime; var pos = transform.position; var d = aproxAlvo - pos; d.y = 0f;
            float yawGraus = m.Yaw * Mathf.Rad2Deg;
            float dYaw = Mathf.DeltaAngle(yawGraus, Tri.YawDe(d) * Mathf.Rad2Deg);
            float c = Mathf.Max(0f, Mathf.Cos(dYaw * Mathf.Deg2Rad)), vAprox = APROX_VEL * c * c;   // cos² (mesmo freio do NavegacaoNpc)
            float passo = vAprox * dt;
            float giro = Mathf.DeltaAngle(yawGraus, Mathf.LerpAngle(yawGraus, yawGraus + dYaw, 1f - Mathf.Exp(-dt * 8f)));
            if (vAprox < 0.15f) giro = Mathf.Clamp(giro, -NavegacaoNpc.GIRO_PARADO_GRAUS * dt, NavegacaoNpc.GIRO_PARADO_GRAUS * dt);   // parado: pé ≤ 0,25 m/s
            if (d.magnitude <= passo) { pos = new Vector3(aproxAlvo.x, pos.y, aproxAlvo.z); aproximando = false; }
            else pos += d * (passo / Mathf.Max(1e-4f, d.magnitude));
            m.Reposicionar(pos, (yawGraus + giro) * Mathf.Deg2Rad);
            if (!aproximando) { Chegar(); return; }
            string a = m.info != null && !string.IsNullOrEmpty(m.info.andar) ? m.info.andar : "andar";
            if (vAprox < 0.08f) p.Tocar("idle_peso", 0.2f); else p.TocarLocomocao(vAprox, 0f, a, "correr", 99f, 0.2f, 0.2f);
        }

        /// <summary>22/11/2026 (T29): começa a levantar — o corpo vai do assento até a chegada (à frente do banco, no NavMesh).</summary>
        void ComecarLevantar()
        {
            levDe = transform.position; levYaw = m.Yaw;
            levPara = lugar != null ? lugar.chegada : levDe + Tri.Frente(levYaw) * 0.7f;
            fase = Fase.Saindo; tFase = 0f; tSaidaMist = -1f;   // 04/12/2026 (ep. 6)
        }

        /// <summary>
        /// 22/11/2026 (T29, Eduardo: "os NPCs que estavam sentados ficaram dentro do banco quando se levantaram"): o "levantar" é
        /// no lugar (clipe do jogador); sem andar para a frente, o corpo terminava de pé no meio do assento. Agora ele sai do
        /// assento para a chegada (0,45 m à frente do banco) junto com o clipe — mesma curva do Morador (STAND) e do RecolherNoite —
        /// e só então volta ao NavMesh, já fora do recorte do banco.
        /// </summary>
        void Levantar()
        {
            float d = DurLevantar;
            float kLev = Tri.Smooth(Mathf.Clamp01(tFase / (d * 0.8f)));
            // 04/12/2026 (ep. 6, Morador 36: pé 83 cm num quadro, depois 15–25 cm por pé): no fim do levantar, idle_peso com mistura MISTURA_TROCA e a raiz
            // levada de levDe até onde o idle põe o centro dos pés onde o levantar os deixou; só depois devolve à navegação
            if (tSaidaMist >= 0f)
            {
                tSaidaMist += Time.deltaTime;
                p.RaizNaMistura();
                m.Reposicionar(Vector3.Lerp(levDe, levEmPe, p.PesoMistura), levYaw);
                if (tSaidaMist >= AssentoNpc.MISTURA_TROCA) { m.Reposicionar(levEmPe, levYaw); tSaidaMist = -1f; Terminar(); }
                return;
            }
            m.Reposicionar(AssentoNpc.Clipes(p) ? levDe : Vector3.Lerp(levDe, levPara, kLev), levYaw);   // v3: a raiz fica; o passo é do clipe
            AssentoNpc.Sentar(gameObject, lugar, 1f - kLev);   // 23/11/2026 (P04): o ajuste do assento sai junto com o levantar
            if (vida != null) vida.olharPadrao = null;
            if (tFase >= d)
            {
                if (AssentoNpc.Clipes(p)) { levEmPe = AssentoNpc.RaizPelosPes(p, "idle_peso", levYaw, levDe.y, AssentoNpc.EmPe(levDe, levYaw, p)); p.Tocar("idle_peso", AssentoNpc.MISTURA_TROCA); tSaidaMist = 0f; return; }
                else { p.Tocar("idle_peso", 0f); m.Reposicionar(levPara, levYaw); }   // 04/12/2026 (ep. 6): sem os clipes de cadeira também volta ao idle
                Terminar();
            }
        }

        void Terminar()
        {
            nav.AgendaAnima = false;
            if (atv == Atividade.Sentar) nav.Suspender(false);
            if (vida != null) vida.olharPadrao = null;
            if (gestos != null && gestos.Atual != GestosNpc.Gesto.Cruzar) gestos.Parar();
            Liberar();
            fase = Fase.Escolher; tFim = Time.time + 0.5f + (float)rnd.NextDouble() * 2f;
        }

        void Mostrar(bool v)
        {
            if (av != null && av.Raiz != null) foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = v;
            foreach (var c in GetComponents<Collider>()) c.enabled = v;
            if (vida != null) vida.enabled = v;
        }
    }
}

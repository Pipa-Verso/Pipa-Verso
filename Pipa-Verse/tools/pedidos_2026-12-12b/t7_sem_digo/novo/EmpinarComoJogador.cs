using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 20/10/2026 (Eduardo: "Os NPCs não estão segurando a linha quando empinam as pipas, eles precisam ter as mesmas animações
    /// do jogador. Tem que ser idêntico."): quem empina por IA (<see cref="Rival"/>: a molecada da Missao e as crianças da Vila
    /// no Cap. 2) usa EXATAMENTE o conjunto do jogador (Jogo.PosePipa / Jogador.Animar / CarretelNaMao):
    ///  • clipe por baixo, o mesmo mapa do Jogador.Animar: recolhendo → "recolher", puxando (Rival.controls.pull) → "puxar_linha",
    ///    senão → "pipa_parado" (AnimacoesJogadorGenies, os mesmos .anim do jogador);
    ///  • pose calculada por cima (PoseCalculadaGenies, como o jogador no chão): pipa no ar → pose_empinar_lados no ponto da
    ///    varredura da mão da linha (quadro 15 − 15·mão; a mão segue Rival.controls.steer como a do jogador segue o mouse) com os
    ///    toques do empinar_parado_APROVADA enquanto puxa; recolhendo → pose_recolher_pipa em laço a 30 q/s; troca entre as duas
    ///    em 0,3 s; entrada em 0,25 s, saída em 0,15 s (os mesmos tempos do jogador);
    ///  • o MESMO CarretelNaMao do jogador (carretel de manivela na frente do umbigo, IK dos ombros, toque de 6 cm, trecho
    ///    tambor → punho) e a linha da pipa saindo do punho: CarretelNaMao.PontoLinha → Personagem.PosicaoMaoDireita →
    ///    Rival.hand → kite.Update(h, bot.hand, …), como Jogador.PosicaoMao → pipa.Update.
    /// Desempenho (~114 empinadores): a pose cara só perto (até 40 m da câmera; 28 m em PC fraco; sai a 46 m) e na tela; longe,
    /// ou antes do corpo Genies montar, fica só o clipe simples com o carretel na mão.
    /// Briga/reação (ReacaoNpc/RevideNpc) e gestos (GestosNpc) têm prioridade sobre a pose; correndo atrás da pipa, nada.
    /// 03/11/2026 (Eduardo: "os NPCs precisam andar enquanto empinam"): andando com a pipa no ar (Missao.PassearEmpinadores) as
    /// pernas e o quadril fazem a caminhada do PersonagemMovel e o tronco/braços ficam na pose de empinar (IFontePosePernas, o
    /// mesmo "só tronco" do soco andando e do jogador). A mão da linha vai para o lado da pipa (varredura aprovada, como o jogador).
    /// </summary>
    [DefaultExecutionOrder(19990)]   // antes do PoseCalculadaGenies (20000) e do CarretelNaMao (21000), que leem esta fonte
    public class EmpinarComoJogador : MonoBehaviour, IFontePose, IFontePosePernas
    {
        // os mesmos tempos do jogador (Jogo.PosePipa: TROCA_POSE 0,3 s, entrada 0,25 s; Jogador.Animar: saída 0,15 s)
        const float TROCA_POSE = 0.3f, ENTRADA = 0.25f, SAIDA = 0.15f;
        /// <summary>Distância (m, da câmera) em que a pose calculada liga e desliga (histerese).</summary>
        const float DIST_POSE = 40f, DIST_SAIR = 46f;
        /// <summary>Coxa 0,35829 + canela 0,30954 do esqueleto Genies do Blender.</summary>
        const float PERNA_BLENDER = 0.66783f;
        /// <summary>03/11/2026: mistura das pernas ao começar/parar de andar (s) e graus entre o corpo e a pipa que levam a mão
        /// da linha ao fim da varredura (os mesmos do jogador: Jogador.misturaPernasPipa / arcoVarreduraPipa).</summary>
        public float misturaPernas = 0.2f, arcoVarredura = 60f;
        float pernas = 1f;
        Vector3 posAnt;   // P04 FIX9
        /// <summary>Fração da pose nas pernas: 1 parado; 0 andando (as pernas seguem a caminhada).</summary>
        public float PosePesoPernas => pernas;

        Rival bot; Personagem p; Demo.PersonagemMovel movel; Transform raizFixa;
        Avatares.AvatarJogador av; GestosNpc gestos; ReacaoNpc reacao; RevideNpc revide;
        CarretelNaMao carretel;
        PoseCalculadaGenies pose; Transform raizPose; bool souFonte;
        // a fonte de verdade do PoseCalculadaGenies (um gesto ou a briga pode ter pegado a vez)
        static readonly System.Reflection.FieldInfo fiFonte = typeof(PoseCalculadaGenies).GetField("jogador", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        bool FonteMinha => pose != null && pose.enabled && (fiFonte == null || ReferenceEquals(fiFonte.GetValue(pose), this));
        Camera cam; float fatorDist = 1f, proximaBusca; bool perto;
        string clipe, trocaDe; float quadro, trocaDeQ, poseT, poseTrocaT = 99f, maoVista, peso, escala = -1f;
        // 02/12/2026 (lote 29/11, item 14): as mesmas animações das mãos do jogador (CarretelNaMao.Clipe*, 24 q/s), pelo estado da
        // pipa do NPC: Guardada → Voando = lançamento; Recolhendo → Guardada = chegada (uma vez); Recolhendo = recolher; no ar:
        // baixar = puxada, pull = girar, senão pinça (em laço). Substituem a varredura empinar_lados, o recolher de manivela e o toque
        // de 6 cm (APAGADOS).
        string unica; float unicaT; EstadoPipa estAnt = EstadoPipa.Guardada;
        Animator anMedido;

        /// <param name="rival">IA que empina (a pipa, os controles e o Personagem dela).</param>
        /// <param name="raizVisivel">Raiz do corpo Genies, quando ele já é o próprio objeto (crianças do Cap. 2). null = espera o
        /// AvatarJogador do NpcsGenies montar (molecada da Missao).</param>
        public void Configurar(Rival rival, Transform raizVisivel)
        {
            bot = rival; raizFixa = raizVisivel;
            p = rival != null ? rival.model : null;
            if (p != null) p.empinaPipa = true;            // os clipes de pipa do jogador passam pela classificação de NPC
            movel = GetComponent<Demo.PersonagemMovel>();
            fatorDist = Demo.MenuInicial.MaquinaFraca ? 0.7f : 1f;
        }

        // ---------------------------------------------------------------- IFontePose (lido pelo PoseCalculadaGenies e pelo carretel)
        public bool PoseAtiva => clipe != null && peso > 0.001f && souFonte && !Prioridade;
        public string PoseClipe => clipe;
        public float PosePeso => peso;
        public float PoseQuadro => quadro;
        /// <summary>Como o jogador: pés do personagem e a guinada dele (o Rival o vira para a pipa).</summary>
        public Vector3 PoseOrigem => transform.position;
        public Quaternion PoseRot => Tri.Rot(Tri.YawDe(transform));
        float Mistura => trocaDe != null && poseTrocaT < TROCA_POSE ? 1f - Mathf.SmoothStep(0f, 1f, poseTrocaT / TROCA_POSE) : 0f;
        bool Transicao => Mistura > 0.001f;
        public string PoseClipe2 => Transicao ? trocaDe : null;
        public float PoseMistura => Transicao ? Mistura : 0f;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => Transicao;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => trocaDeQ;
        public Vector3 PoseOrigem2 => PoseOrigem;
        public Quaternion PoseRot2 => PoseRot;
        /// <summary>Corpo da criança em relação ao do Blender (o jogador é 1): quadril, tambor e toque na mesma proporção.</summary>
        public float PoseEscala => escala > 0f ? escala : 1f;

        bool Prioridade => (reacao != null && reacao.Ativo) || (revide != null && revide.Ativo);

        void Update()
        {
            if (bot == null || p == null) return;
            float dt = Time.deltaTime;
            var k = bot.kite;
            // componentes que chegam depois (corpo Genies, gestos, briga): procurados no máximo 1 vez por segundo
            if (Time.time >= proximaBusca)
            {
                proximaBusca = Time.time + 1f;
                if (av == null) av = GetComponent<Avatares.AvatarJogador>();
                if (gestos == null) gestos = GetComponent<GestosNpc>();
                if (reacao == null) reacao = GetComponent<ReacaoNpc>();
                if (revide == null) revide = GetComponent<RevideNpc>();
            }
            bool prioridade = Prioridade;
            bool andando = movel != null && movel.Andando;
            // pernas andando de verdade (o agente saiu do lugar): só aí a caminhada entra por baixo do tronco
            var posAgora = transform.position; var dpos = posAgora - posAnt; dpos.y = 0f; posAnt = posAgora;   // P04 FIX9: velocidade REAL do corpo
            float vReal = dt > 1e-4f ? dpos.magnitude / dt : 0f;
            // 01/12/2026 (bug 7): com PersonagemMovel vale a velocidade real dele (filtrada: um Warp de 1 quadro não vira passo)
            if (movel != null && movel.isActiveAndEnabled) vReal = movel.VelocidadeReal;
            float vAnda = Demo.PersonagemMovel.VEL_ANDA;   // 25/11/2026 (ordem do dono): o mesmo limiar do PersonagemMovel (0,15 m/s; era 0,3 e 0,2)
            // 01/12/2026 (bug 7, molecada deslizando na pose da pipa): o corpo saindo do lugar põe as pernas na caminhada MESMO sem caminho do
            // roteiro (empurrado/carregado parado; o PersonagemMovel toca o andar por baixo — PernasAndando): braços na pose de empinar, pernas
            // andando. Antes exigia "andando" e a pose de corpo inteiro (pernas com peso 1) ficava por cima do corpo escorregando.
            // 04/12/2026 (guarda anti-deslize do Personagem): sem PersonagemMovel (ou com ele fora da malha) quem põe o andar por baixo é a
            // guarda do Personagem (p.PernasNaGuarda). A pose só sai das pernas quando há MESMO um andar por baixo: antes, sem movel, valia
            // "vReal > 0,15" (cru, 1 quadro) enquanto a guarda só entrava a 0,3 — na faixa do meio as pernas saíam da pose e mostravam o
            // pipa_parado (pernas paradas) com o corpo andando.
            bool guardaAnda = p.PernasNaGuarda;
            bool andarPorBaixo = andando || guardaAnda || (movel != null && movel.PernasAndando);
            // 07/12/2026 (npcs_passos): pelo deslocamento real (vReal do PersonagemMovel), não pela velocidade do agente — travado no passeio o agente
            // dizia 0,8 m/s com o corpo parado (Empinador_Léo) e as pernas saíam da pose para a "caminhada" (que agora é a espera parada)
            // 07/12/2026 (npcs4, medido no Play: Pedro 0,17 m/s, Lara 0,10 m/s "sem troca de pé", pé arrastado 16–20 cm): as pernas saíam da pose só com
            // vReal > 0,15 neste quadro, sem histerese — mas o PersonagemMovel segue tocando o andar por baixo abaixo disso (ritmo pelo deslocamento,
            // PARA_S). Entre 0,05 e 0,15 m/s o andar tocava e a pose (pernas paradas, em pé) ia a 1 por cima dele em 0,2 s: pés parados num corpo
            // que anda. Agora as pernas são do clipe de baixo sempre que ele é de andar/correr (é ele que acompanha o corpo); parado, a pose.
            string clipeBaixo = p.ClipeReal;
            bool andarTocando = clipeBaixo != null && (clipeBaixo.StartsWith("andar") || clipeBaixo.StartsWith("correr"));
            bool pernasAndam = andarTocando && ((andando && movel.agente != null && movel.agente.enabled) || guardaAnda || andarPorBaixo
                                                || (movel != null && movel.PernasAndando) || (vReal > vAnda && vReal < 15f));
            bool andandoPeloCorpo = !andando && ((movel != null && movel.PernasAndando) || guardaAnda);   // 01/12: o clipe de andar está por baixo (não troca pelo da pipa); 04/12: ou o da guarda
            // 24/11 (P07, medido no Play): puxando a pipa do fio usa a pose de EMPINAR com as puxadas (a mesma de quem empina: roupa
            // manga×tronco 0,0 mm); a de recolher pôs a manga do moletom 35 mm dentro do tronco do moletom
            bool noAr = k.state == EstadoPipa.Voando || k.state == EstadoPipa.Caida || bot.PuxandoDoFio;

            // 1) clipe por baixo, perto e longe: o mesmo mapa do Jogador.Animar (AcaoPipa)
            if (k.Active && !prioridade && !andando && !andandoPeloCorpo && !p.Ocupado)
            {
                string a = k.state == EstadoPipa.Recolhendo ? "recolher" : bot.controls.pull ? "puxar_linha" : "pipa_parado";
                if (p.Animacao != a) p.Tocar(a, 0.3f);
            }

            // 2) carretel: o mesmo do jogador, lendo a pose desta fonte; aparece só com a pipa no ar (como o do jogador)
            if (carretel == null) carretel = p.carretel;
            if (carretel != null)
            {
                carretel.fontePose = this;
                carretel.animadorPose = p.Animator;
                carretel.linhaPipa = k.Linha;
                // 12/11/2026 (o12b): sem o corpo (ainda não montou, ou desmontado longe) o carretel não fica boiando no ar; a linha
                // continua saindo do mesmo ponto (o carretel segue a mão do motor escondido)
                carretel.Visivel((k.Active || bot.PuxandoDoFio) && (raizFixa != null || (av != null && av.Raiz != null)));   // 23/11 (P07): puxando a pipa do fio
            }

            // 3) mão da linha (Jogo.MaoDaLinha): segue o comando de virar a pipa, sem tranco; fora do ar volta ao centro
            maoVista = Mathf.MoveTowards(maoVista, noAr ? Mathf.Clamp(bot.controls.steer, -1f, 1f) : 0f, dt * (noAr ? 4f : 3f));

            // 4) pose calculada (Jogo.PosePipa), só perto e na tela, com o corpo Genies montado
            var raiz = RaizVisivel();
            // 12/11/2026 (o12b): o corpo Genies foi desmontado longe (NpcsGenies) — a pose dele foi junto; a fonte fica livre na hora
            // (sem a saída de 0,15 s mexendo no motor invisível) e o próximo corpo, na remontagem, é pego de novo pelo AssumirFonte
            if (raizFixa == null && raizPose != null && (av == null || av.Raiz == null))
            { pose = null; raizPose = null; souFonte = false; clipe = null; trocaDe = null; peso = 0f; }
            // 03/11/2026: andando com a pipa no ar a pose continua (só tronco); recolhendo, só parado (como o jogador)
            bool quer = raiz != null && !prioridade && (!andando || noAr) && (gestos == null || gestos.Livre) && Perto();
            string alvo = null; float q = 0f;
            if (estAnt == EstadoPipa.Guardada && k.state == EstadoPipa.Voando) { unica = CarretelNaMao.ClipeLancamento; unicaT = 0f; }
            else if (estAnt == EstadoPipa.Recolhendo && k.state == EstadoPipa.Guardada) { unica = CarretelNaMao.ClipeChegada; unicaT = 0f; }
            estAnt = k.state;
            if (unica != null)
            {
                unicaT += dt;
                float qq = unicaT * CarretelNaMao.QPS_I14;
                if (!quer || qq > PoseCalculadaGenies.Quadros(unica) - 1) unica = null;
                else { alvo = unica; q = qq; }
            }
            if (alvo == null && quer && !andando && k.state == EstadoPipa.Recolhendo) alvo = CarretelNaMao.ClipeRecolher;
            else if (alvo == null && quer && noAr)
                alvo = bot.controls.baixar ? CarretelNaMao.ClipePuxada : bot.controls.pull ? CarretelNaMao.ClipeGirar : CarretelNaMao.ClipeEmpinar;
            if (alvo != null && alvo != unica)
            {
                if (PoseCalculadaGenies.Quadros(alvo) < 2) alvo = null;
                else
                {
                    if (clipe != alvo) poseT = 0f;
                    poseT += dt;
                    q = Mathf.Repeat(poseT * CarretelNaMao.QPS_I14, PoseCalculadaGenies.Quadros(alvo) - 1);
                }
            }
            // 01/12/2026 (bug 7, b20, de volta em 02/12 junto com o item 14): empurrado/carregado (andandoPeloCorpo), as pernas andam mesmo sem pose
            pernas = Mathf.MoveTowards(pernas, (alvo != null || andandoPeloCorpo) && pernasAndam ? 0f : 1f, dt / Mathf.Max(0.01f, misturaPernas));
            if (alvo != null && !AssumirFonte(raiz)) alvo = null;

            if (alvo != null)
            {
                // troca de pose: a anterior fica no último quadro e some em 0,3 s
                if (clipe != null && clipe != alvo && peso > 0.001f) { trocaDe = clipe; trocaDeQ = quadro; poseTrocaT = 0f; }
                else if (clipe == null) { trocaDe = null; poseTrocaT = 99f; }
                poseTrocaT += dt;
                if (Mistura <= 0f) trocaDe = null;
                clipe = alvo; quadro = q;
                if (escala < 0f || anMedido != p.Animator) MedirEscala();
                peso = Mathf.MoveTowards(peso, 1f, dt / ENTRADA);          // a pose cresce sobre o clipe normal
            }
            else if (clipe != null)
            {
                // saindo (longe, fora da tela, pipa caiu/cortada, briga): a pose some sobre o clipe normal e a fonte fica livre
                poseTrocaT += dt;
                if (Mistura <= 0f) trocaDe = null;
                peso = Mathf.MoveTowards(peso, 0f, dt / SAIDA);
                if (peso <= 0.001f) { clipe = null; trocaDe = null; peso = 0f; }
            }
        }

        /// <summary>Raiz do corpo Genies visível (null enquanto ele não montou: aí não há pose calculada).</summary>
        Transform RaizVisivel()
        {
            if (raizFixa != null) return p.Animator != null && p.Animator.isHuman ? raizFixa : null;
            if (av == null || !av.Pronto || av.Raiz == null) return null;
            return av.Raiz;
        }

        /// <summary>Perto da câmera e na tela (a pose cara só onde se vê).</summary>
        bool Perto()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) { perto = false; return false; }
            var c = transform.position + Vector3.up;
            float lim = (perto ? DIST_SAIR : DIST_POSE) * fatorDist;
            if ((c - cam.transform.position).sqrMagnitude > lim * lim) { perto = false; return false; }
            var vp = cam.WorldToViewportPoint(c);
            float m = perto ? 0.25f : 0.1f;
            perto = vp.z > 0f && vp.x > -m && vp.x < 1f + m && vp.y > -m && vp.y < 1f + m;
            return perto;
        }

        /// <summary>Passa a ser a fonte do PoseCalculadaGenies do corpo visível (se um gesto/briga pegou e largou, retoma).</summary>
        bool AssumirFonte(Transform raiz)
        {
            if (pose == null || raizPose != raiz)
            {
                pose = raiz.GetComponent<PoseCalculadaGenies>();
                if (pose == null) pose = raiz.gameObject.AddComponent<PoseCalculadaGenies>();
                raizPose = raiz; souFonte = false;
            }
            if (souFonte && !FonteMinha) souFonte = false;
            if (!souFonte)
            {
                pose.enabled = true;
                pose.Configurar(this, raiz);
                souFonte = true;
            }
            return true;
        }

        /// <summary>Escala do corpo: perna do avatar visível ÷ perna do esqueleto do Blender.</summary>
        void MedirEscala()
        {
            var an = p.Animator; anMedido = an;
            if (an == null || !an.isHuman) return;
            var a = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var b = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var c = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (a == null || b == null || c == null) return;
            float perna = Vector3.Distance(a.position, b.position) + Vector3.Distance(b.position, c.position);
            escala = Mathf.Clamp(perna / PERNA_BLENDER, 0.5f, 1.8f);
        }
    }
}

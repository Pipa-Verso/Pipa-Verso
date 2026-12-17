using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse
{
    /// <summary>
    /// Luta (07/10/2026), golpes APROVADOS no Blender pelo Eduardo (golpes_genies.blend, kb_*_APROVADA; exportados por
    /// tools/animacao/kb/exportar_kb_unity.py com dedos e torção do antebraço):
    /// clique ESQUERDO = socos em sequência: jab (mão da frente) → direto → gancho → uppercut;
    /// clique DIREITO = chutes em sequência: chute circular → teep → joelhada.
    /// Clicar durante um golpe guarda o próximo da sequência; parando de clicar por mais de <see cref="JANELA_COMBO"/> s,
    /// a sequência recomeça. Todo golpe começa e termina na guarda; entre os golpes o lutador fica em guarda viva
    /// (pose_kb_guarda em laço) por <see cref="GUARDA_S"/> s ou até andar. A entrada e a saída da pose são misturadas
    /// com a animação normal em <see cref="MISTURA_S"/> s (sem pulo de pose).
    /// 08/10/2026 (Eduardo: "o Avatar possa bater andando, ele ta dando os golpes parado"): SOCO e guarda andando = só da
    /// cintura para cima (Jogador.PesoPernas → 0: quadril e pernas seguem a caminhada/corrida, o tronco e os braços fazem o
    /// golpe aprovado virados para onde o jogador olha). Parado, o soco continua com o corpo inteiro (passo e giro do pé).
    /// Começou a andar no meio do soco: as pernas passam para a caminhada em <see cref="MISTURA_S"/> s. CHUTE precisa das
    /// pernas: para o jogador (corpo inteiro), como antes.
    /// 03/11/2026 (Eduardo: "não consigo chutar andando nem correndo"): chute começado andando/correndo NÃO para mais o jogador —
    /// o corpo inteiro faz o chute (pernas do golpe), mas o referencial segue o jogador, que continua com a velocidade dele
    /// (correndo, o LutadorGTA ainda pode devolver o chute de corrida). Desliga com <see cref="CHUTE_ANDANDO"/> = false.
    /// </summary>
    public class Golpes : MonoBehaviour
    {
        static readonly string[] SOCOS = { "pose_kb_jab", "pose_kb_direto", "pose_kb_gancho", "pose_kb_uppercut" };
        static readonly string[] CHUTES = { "pose_kb_circular", "pose_kb_teep", "pose_kb_joelhada", CHUTE_CHAO, PISAO_CHAO };
        /// <summary>22/11/2026 (T23): a sequência do botão de chute contra quem está DE PÉ (os golpes no chão saem só com alguém
        /// deitado à frente; antes o 4º clique da sequência caía no chute no chão).</summary>
        static readonly string[] CHUTES_PE = { "pose_kb_circular", "pose_kb_teep", "pose_kb_joelhada" };
        /// <summary>19/11/2026 (T21, Eduardo: "não tem como chutar o cara no chão, tem que mudar a animação quando o cara chutar no
        /// chão"): chute de bico na costela de quem está deitado (perna de trás, pé a ~0,2 m do chão). Só entra quando o clipe existe
        /// (Resources/pose_kb_chute_chao.json, depois de aprovado no Blender) e há morador deitado à frente.</summary>
        public const string CHUTE_CHAO = "pose_kb_chute_chao";
        /// <summary>22/11/2026 (T23, Eduardo: "Pisão aprovado, leva os dois pro Unity"): pisão com a perna de trás em cima do tronco de
        /// quem está deitado (pose_kb_pisao_chao, APROVADO 22/11). Com alguém deitado à frente os golpes de chute ALTERNAM
        /// chute de bico → pisão → chute de bico…</summary>
        public const string PISAO_CHAO = "pose_kb_pisao_chao";
        /// <summary>22/11/2026 (T23): golpe no chão (chute de bico ou pisão).</summary>
        public static bool NoChao(string c) => c == CHUTE_CHAO || c == PISAO_CHAO;
        Morador alvoChao; int idxChao; float fimChao = -10f;   // T23: alternância chute/pisão (recomeça no chute com outro deitado ou após 2,5 s)
        const string GUARDA = "pose_kb_guarda";
        const float JANELA_COMBO = 0.6f;   // s depois do fim de um golpe em que o próximo clique continua a sequência
        static float GUARDA_S => PipaVerse.GTA4.RitmoLuta.GuardaDepois;   // 03/11 RitmoLuta (antes 1,5 s)       // s de guarda viva depois do último golpe
        static float MISTURA_S => PipaVerse.GTA4.RitmoLuta.MisturaPoseLuta;   // 03/11 RitmoLuta (antes 0,12 s)     // s de mistura na entrada e na saída da pose de luta
        /// <summary>Chute andando/correndo sem parar o jogador (03/11/2026). false = o chute para o jogador, como antes.</summary>
        public static bool CHUTE_ANDANDO = true;

        // quadro do impacto de cada golpe (Blender, 30 q/s) e alcance a partir do centro do jogador (m)
        static float Impacto(string c) => c switch
        {
            "pose_kb_jab" => 6f, "pose_kb_direto" => 6f, "pose_kb_gancho" => 6f, "pose_kb_uppercut" => 7f,
            "pose_kb_circular" => 10f, "pose_kb_teep" => 9f, "pose_kb_joelhada" => 9f, CHUTE_CHAO => 9f, PISAO_CHAO => 9f, _ => 6f
        };
        static float Alcance(string c) => c switch
        {
            "pose_kb_circular" => 1.25f, "pose_kb_teep" => 1.25f, "pose_kb_joelhada" => 0.9f, CHUTE_CHAO => 1.0f, PISAO_CHAO => 0.9f, _ => 1.1f   // socos: braço + passo de avanço (jab 32 cm)
        };

        Jogador j;
        Quaternion rot; Vector3 origem;
        string clipe; float t; bool ativo, acertou, emGuarda, entrando;
        bool soTronco;          // golpe/guarda da cintura para cima, andando
        bool chuteAndando;      // 03/11/2026: chute de corpo inteiro com o jogador andando/correndo (referencial segue o jogador)
        float pesoPernas = 1f;
        float tGuarda, fimGolpe = -10f, peso;
        int idxSoco, idxChute; string filaClipe;
        bool filaBotaoSoco = true; PipaVerse.GTA4.BotaoLuta? botaoForcado; float paradaImpacto;   // GTA4 Luta
        public bool Ativo => ativo || apanhando;
        /// <summary>Levando um golpe de morador (cambaleando).</summary>
        public bool Apanhando => apanhando;

        // apanhando de morador (RevideNpc): reacao_cambalear aprovada no esqueleto Genies, corpo inteiro
        const string APANHOU = "pose_reacao_cambalear";
        bool apanhando; float tApanha; Vector3 apOrigem; Quaternion apRot;

        // contato de verdade (09/10/2026, CorpoLuta): alvo travado no começo do golpe, passo até a ponta chegar ao corpo dele
        bool centroDeitado;   // 19/11/2026 (T21): chute no chão: o corpo de referência é o tronco deitado
        /// <summary>22/11/2026 (T23): folga mínima (m) pé × topo do corpo deitado. Chute de bico 3 mm (a 0 a ponta entrou 3,5 mm no quadro
        /// misturado, r12); pisão 1,2 mm (a sola fica parada em cima do alvo q9–q12; com 3 mm ficou a 9,3 mm, r13).</summary>
        public static float MARGEM_CHUTE = 0.003f, MARGEM_PISAO = 0.0012f;
        bool passoMalha, contatoMalha; Vector3 passoChao; float folgaMalha;   // 22/11/2026 (T23): passo do golpe no chão pela malha
        /// <summary>22/11/2026 (T23): folga (m) entre a malha do pé e o topo da malha do deitado no passo escolhido do último golpe no chão.</summary>
        public float FolgaMalha => folgaMalha;
        Morador alvo; Animator animAlvo; Transform ossoPonta; Vector3 pontaLocal, origem0, passoFeito; bool temPonta, passoOk;
        // 23/11/2026 (T23 novo4): o golpe no chão pela malha só COMEÇA com o mapa do deitado pronto (CorpoLuta.MapaValido) — o golpe nunca
        // monta o mapa. Se o mapa ainda não está pronto (acabou de cair), o clique fica guardado até ESPERA_MAPA_S e o golpe sai quando
        // ficar; passou disso, o clique é descartado. Do começo do golpe até o impacto o morador é segurado no chão (SEGURA_S por quadro).
        public static float ESPERA_MAPA_S = 1.2f, SEGURA_S = 0.25f;
        string pendenteClipe; float pendenteAte; Morador pendenteAlvo; ReacaoNpc seguraR; PipaVerse.GTA4.CorpoAtivo seguraC;
        /// <summary>O golpe no chão em 'm' iria pela malha (ele está deitado de verdade) e o mapa dele ainda não está pronto.</summary>
        bool EsperaMapa(Morador m)
        {
            var a = CorpoLuta.Anim(m);
            if (a == null || !CorpoLuta.Deitado(a) || CorpoLuta.MapaValido(a)) return false;
            var an = CorpoLuta.Anim(j); if (an == null || an.GetComponentInParent<PoseCalculadaGenies>() == null) return false;   // sem malha do pé: não vai pela malha
            CorpoLuta.Querer(a); return true;
        }

        void Awake() { j = GetComponent<Jogador>(); }

        /// <summary>
        /// Trava no morador mais perto à frente (até 2,4 m, cone de 75°), vira o jogador para ele e mede, no esqueleto do jogador,
        /// onde a ponta deste golpe chega no quadro do impacto.
        /// </summary>
        void EscolherAlvo(string c)
        {
            alvo = null; animAlvo = null; ossoPonta = null; temPonta = false; passoOk = false; passoFeito = Vector3.zero;
            var frente = Tri.Frente(j.facing); var p = transform.position; float melhor = 2.4f;
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                var d = m.transform.position - p; d.y = 0f;
                if (Mathf.Abs(m.transform.position.y - p.y) > 1.0f) continue;
                float dist = d.magnitude;
                if (dist > melhor || dist < 0.05f || Vector3.Angle(frente, d) > 75f) continue;
                melhor = dist; alvo = m;
            }
            if (NoChao(c) && DeitadoAFrente(2.4f) is Morador md && md != null) alvo = md;   // 19/11 (T21): o deitado
            else if (GetComponent<PipaVerse.GTA4.TravaAlvo>() is PipaVerse.GTA4.TravaAlvo tv && tv != null && tv.Travado
                && tv.Alvo.GetComponent<Morador>() is Morador mt && mt != null && Vector3.Distance(mt.transform.position, p) <= 4f) alvo = mt;   // GTA4 LUT-03
            if (alvo == null) return;
            animAlvo = CorpoLuta.Anim(alvo);
            var dd = alvo.transform.position - p; dd.y = 0f;
            // 19/11/2026 (T21): chute no chão — vira para a costela de quem está deitado (não para os pés, onde ficou a raiz dele)
            centroDeitado = NoChao(c) && Deitado(alvo) && CorpoLuta.Deitado(animAlvo);   // 23/11 (T23 novo4): só em quem conta como deitado (não levantando)
            if (centroDeitado) { dd = CorpoLuta.CentroDeitado(animAlvo, p, out _) - p; dd.y = 0f; }
            if (dd.sqrMagnitude > 1e-4f) { j.facing = Tri.YawDe(dd); rot = Tri.Rot(j.facing); }
            var an = CorpoLuta.Anim(j); var pc = an != null ? an.GetComponentInParent<PoseCalculadaGenies>() : null;
            if (pc != null && animAlvo != null && pc.PontaDoGolpe(c, Impacto(c), 1f, out pontaLocal, out var nome)) { ossoPonta = pc.Osso(nome); temPonta = ossoPonta != null; }
            // 22/11/2026 (T23): golpe no chão — o passo vem da MALHA: o pé (sapato) dos quadros do contato encosta no topo da malha de quem
            // está deitado, sem entrar (antes a mira fixa a 11 cm do meio do tronco punha a ponta do sapato 5–6 cm dentro do corpo)
            passoMalha = false; contatoMalha = false; seguraR = null; seguraC = null;
            if (centroDeitado && temPonta && pc != null)
            {
                int qi = Mathf.RoundToInt(Impacto(c));
                var pes = new System.Collections.Generic.List<Vector3>[4];
                for (int k = 0; k < pes.Length; k++) pes[k] = pc.MalhaPeNoQuadro(c, qi - 1 + k);
                if (pes[1] != null && pes[1].Count > 0) { contatoMalha = CorpoLuta.PassoNoChao(animAlvo, transform.position, rot, pes, c == PISAO_CHAO ? MARGEM_PISAO : MARGEM_CHUTE, out passoChao, out folgaMalha); passoMalha = true;
                    seguraR = alvo.GetComponent<ReacaoNpc>(); seguraC = alvo.GetComponent<PipaVerse.GTA4.CorpoAtivo>();   // fica no chão até o impacto
                    if (seguraR != null) seguraR.SegurarNoChao(SEGURA_S); if (seguraC != null) seguraC.SegurarNoChao(SEGURA_S); }
            }
        }

        /// <summary>19/11/2026 (T21): o morador está no chão (reação de queda animada ou corpo físico caído).</summary>
        public static bool Deitado(Morador m)
        {
            if (m == null) return false;
            if (m.GetComponent<ReacaoNpc>() is ReacaoNpc r && r != null && r.Caido) return !r.Levantando;   // 23/11 (T23 novo4): levantando não é mais alvo de golpe no chão
            return m.GetComponent<PipaVerse.GTA4.CorpoAtivo>() is PipaVerse.GTA4.CorpoAtivo c && c != null && c.NoChao;
        }

        /// <summary>19/11/2026 (T21): morador deitado mais perto à frente do jogador (cone de 75°), até 'raio' m.</summary>
        Morador DeitadoAFrente(float raio)
        {
            if (j == null) return null;
            var frente = Tri.Frente(j.facing); var p = transform.position; Morador melhor = null; float dm = raio;
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                if (!Deitado(m)) continue;
                var a = CorpoLuta.Anim(m); var q = a != null ? a.GetBoneTransform(HumanBodyBones.Hips) : null;
                var d = (q != null ? q.position : m.transform.position) - p; d.y = 0f;
                if (Mathf.Abs(m.transform.position.y - p.y) > 1.0f || d.magnitude > dm || Vector3.Angle(frente, d) > 75f) continue;
                dm = d.magnitude; melhor = m;
            }
            return melhor;
        }

        /// <summary>Preparação do golpe: o corpo vai até onde a ponta encosta no alvo no quadro do impacto (passo do GTA).</summary>
        void Aproximar(float quadro)
        {
            float imp = Impacto(clipe);
            var mira = CorpoLuta.Mira(animAlvo, alvo.transform.position, clipe, transform.position, (origem0 + rot * pontaLocal).y);
            var centro = centroDeitado ? CorpoLuta.CentroDeitado(animAlvo, origem0, out _) : alvo.transform.position;   // 19/11 (T21)
            var total = passoMalha ? passoChao : CorpoLuta.Passo(origem0, rot, pontaLocal, mira, centro);   // T23: no chão, pela malha
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(quadro / Mathf.Max(1f, imp)));
            var delta = total * u - passoFeito; delta.y = 0f;
            if (delta.sqrMagnitude < 1e-8f) return;
            var antes = transform.position;
            // 19/11/2026 (T21): no chute no chão o passo vai até o tronco deitado; a cápsula de pé do morador (ficou na raiz dele, nos pés/
            // quadril) barrava o jogador a ~0,6 m da costela e o chute passava no vazio — o passo (≤ 1,05 m, já limitado pelo CorpoLuta.Passo
            // a 0,46 m do tronco) anda sem a cápsula
            if (centroDeitado && j.cc != null && j.cc.enabled) { j.cc.enabled = false; transform.position += delta; j.cc.enabled = true; }
            else if (j.cc != null && j.cc.enabled) j.cc.Move(delta); else transform.position += delta;
            var real = transform.position - antes; real.y = 0f;
            passoFeito += real; if (!soTronco) origem += real;
        }

        /// <summary>Clique esquerdo: próximo soco da sequência (jab → direto → gancho → uppercut).</summary>
        public bool Bater() => Proximo(true);

        /// <summary>Clique direito: próximo chute da sequência (circular → teep → joelhada).</summary>
        public bool Chutar() => Proximo(false);

        /// <summary>Tecla/botão de soco (G / X do controle): o mesmo que o clique esquerdo.</summary>
        public bool Socar() => Proximo(true);

        /// <summary>Ataque2 (N / Y do controle): cadeia do direto (GTA IV attack2).</summary>
        public bool Direto() { botaoForcado = PipaVerse.GTA4.BotaoLuta.Ataque2; return Proximo(true); }

        bool Proximo(bool soco)
        {
            if (apanhando) return false;
            if (pendenteClipe != null) return true;   // T23 novo4: já há um golpe no chão esperando o mapa
            if (ativo && !emGuarda)
            {
                if (filaClipe == null) { filaClipe = ProximoClipe(soco); filaBotaoSoco = soco; }
                return true;
            }
            if (!ativo && (j == null || j.congelado || j.Escalando)) return false;
            return Comecar(ProximoClipe(soco));
        }

        /// <summary>Escolhe o golpe: continua a sequência se o último terminou há pouco (ou ainda está em guarda).</summary>
        string ProximoClipe(bool soco)
        {
            // 19/11/2026 (T21): morador DEITADO à frente (até 1,8 m) → chute no chão, nos dois botões
            if (PoseCalculadaGenies.Quadros(CHUTE_CHAO) > 0 && DeitadoAFrente(1.8f) is Morador dch && dch != null)
            {
                // 22/11/2026 (T23): chute de bico → pisão → chute de bico… no mesmo deitado (sem o clipe do pisão: só o chute)
                if (dch != alvoChao || Time.time - fimChao > 2.5f) idxChao = 0;
                alvoChao = dch; botaoForcado = null; fimChao = Time.time + 1f;
                bool pisa = idxChao % 2 == 1 && PoseCalculadaGenies.Quadros(PISAO_CHAO) > 0; idxChao++;
                return pisa ? PISAO_CHAO : CHUTE_CHAO;
            }
            var bGta = botaoForcado ?? (soco ? PipaVerse.GTA4.BotaoLuta.Ataque : PipaVerse.GTA4.BotaoLuta.Chute); botaoForcado = null;
            var gta = PipaVerse.GTA4.PonteLuta.ClipeDoJogador(gameObject, bGta, j != null && j.speed > 3f);   // GTA4 LUT-01/04/06/15
            if (gta != null && PoseCalculadaGenies.Quadros(gta) > 0) return gta;
            bool continua = emGuarda || ativo || Time.time - fimGolpe < JANELA_COMBO;
            if (soco)
            {
                if (!continua) idxSoco = 0;
                var c = SOCOS[idxSoco % SOCOS.Length]; idxSoco++; idxChute = 0; return c;
            }
            else
            {
                if (!continua) idxChute = 0;
                var c = CHUTES_PE[idxChute % CHUTES_PE.Length]; idxChute++; idxSoco = 0; return c;
            }
        }

        bool Comecar(string c)
        {
            if (string.IsNullOrEmpty(c) || PoseCalculadaGenies.Quadros(c) == 0) return false;
            // 23/11/2026 (T23 novo4): golpe no chão em quem está deitado e ainda sem mapa pronto — guarda e espera (Update)
            if (NoChao(c) && DeitadoAFrente(2.4f) is Morador mEsp && mEsp != null && EsperaMapa(mEsp)) { pendenteClipe = c; pendenteAlvo = mEsp; pendenteAte = Time.time + ESPERA_MAPA_S; filaClipe = null; return true; }
            entrando = !ativo;                 // vindo da animação normal: mistura a entrada
            bool chute = System.Array.IndexOf(CHUTES, c) >= 0;
            if (!ativo) { peso = 0f; pesoPernas = chute || !Andando() ? 1f : 0f; }
            origem = transform.position; rot = Tri.Rot(j.facing);
            clipe = c; t = 0f; ativo = true; emGuarda = false; acertou = false; filaClipe = null;
            PipaVerse.GTA4.PonteLuta.ComecouGolpe(gameObject, c);   // GTA4 EXE-19: o tempo da luta acompanha a pose
            PipaVerse.Audio.SonsCidade.GolpeNoAr(transform.position, chute, Impacto(c) / 30f * 0.85f);   // 13/10: som do golpe no ar
            EscolherAlvo(c); origem0 = origem;
            soTronco = !chute && Andando();
            chuteAndando = chute && CHUTE_ANDANDO && Andando();
            Pernas();
            j.PesoCena = peso;
            j.PoseCena(clipe, 0f, origem, rot);
            return true;
        }

        /// <summary>A ponta do golpe encostou no morador travado: ele reage (ReacaoNpc) e quem viu reage pela personalidade.</summary>
        void Acertar(Morador m)
        {
            var pontoG = ossoPonta != null ? ossoPonta.position : m.transform.position + Vector3.up * 1.3f;
            var des = PipaVerse.GTA4.PonteLuta.Acerto(gameObject, m.gameObject, clipe, pontoG, CorpoLuta.EhChute(clipe) ? "barriga" : "cabeca");
            paradaImpacto = PipaVerse.GTA4.PonteLuta.ParadaNoImpacto(des, gameObject);                       // GTA4 LUT-25 hit-stop
            if (des == PipaVerse.GTA4.DesfechoAcerto.Bloqueou || des == PipaVerse.GTA4.DesfechoAcerto.Esquivou) return;   // GTA4 LUT-11/12
            var r = m.GetComponent<ReacaoNpc>() ?? m.gameObject.AddComponent<ReacaoNpc>();
            if (des != PipaVerse.GTA4.DesfechoAcerto.Nocaute) r.Atingir(transform.position);                 // nocaute: Derrubar (ReacaoNpc)
            PipaVerse.Audio.SonsCidade.Acerto(m.transform.position, System.Array.IndexOf(CHUTES, clipe) >= 0, m.gameObject);
            // 16/10 (Eduardo): briga perto pelo sistema novo — o CerebroNpc já anuncia GolpeVisto quando a ReacaoNpc começa
            Susto(m.transform.position, m.gameObject);
        }

        /// <summary>Sem avatar medido (reserva): o morador mais perto na frente, ao alcance, reage.</summary>
        void Acertar()
        {
            var frente = Tri.Frente(j.facing); frente.y = 0f; var p = transform.position;
            Morador alvo = null; float melhor = Alcance(clipe);
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                var d = m.transform.position - p; d.y = 0f;
                if (Mathf.Abs(m.transform.position.y - p.y) > 1.0f) continue;
                float dist = d.magnitude;
                if (dist > melhor || dist < 0.05f || Vector3.Angle(frente, d) > 50f) continue;
                melhor = dist; alvo = m;
            }
            if (alvo == null) return;
            PipaVerse.Audio.SonsCidade.Acerto(alvo.transform.position, System.Array.IndexOf(CHUTES, clipe) >= 0, alvo.gameObject);
            var r = alvo.GetComponent<ReacaoNpc>() ?? alvo.gameObject.AddComponent<ReacaoNpc>();
            r.Atingir(p);
            // quem viu a agressão reage pela personalidade (corajoso se irrita, medroso foge)
            // 16/10 (Eduardo): briga perto pelo sistema novo — o CerebroNpc já anuncia GolpeVisto quando a ReacaoNpc começa
            Susto(alvo.transform.position, alvo.gameObject);
        }

        /// <summary>13/10: o morador mais perto que viu a briga (até 10 m) leva um susto audível.</summary>
        static void Susto(Vector3 onde, GameObject vitima)
        {
            VidaNpc perto = null; float melhor = 10f * 10f;
            foreach (var v in FindObjectsByType<VidaNpc>(FindObjectsSortMode.None))
            {
                if (v.gameObject == vitima) continue;
                float d = (v.transform.position - onde).sqrMagnitude;
                if (d < melhor) { melhor = d; perto = v; }
            }
            if (perto != null) PipaVerse.Audio.SonsCidade.Susto(perto.gameObject);
        }

        /// <summary>O jogador está andando ou quer andar (golpe só da cintura para cima).</summary>
        bool Andando() => QuerAndar() || (j != null && j.speed > 0.3f);

        /// <summary>Corpo inteiro (parado, pés da animação aprovada) ou só tronco (andando, pernas da caminhada).</summary>
        void Pernas()
        {
            if (soTronco || chuteAndando) { j.congelado = false; j.poseFixa = null; }
            else { j.congelado = true; j.poseFixa = "idle"; }
        }

        /// <summary>Mistura as pernas e, só tronco, mantém o referencial no jogador (ele anda e vira).</summary>
        void SeguirJogador(float dt)
        {
            pesoPernas = Mathf.MoveTowards(pesoPernas, soTronco ? 0f : 1f, dt / MISTURA_S);
            j.PesoPernas = pesoPernas;
            if (soTronco || chuteAndando) { origem = transform.position; rot = Tri.Rot(j.facing); }
        }

        /// <summary>Andar (WASD, setas ou analógico) tira da guarda.</summary>
        static bool QuerAndar()
        {
            var kb = Entrada.Digitando ? null : Keyboard.current;
            if (kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed ||
                               kb.upArrowKey.isPressed || kb.downArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed ||
                               kb.spaceKey.isPressed)) return true;
            var pad = Gamepad.current;
            return pad != null && pad.leftStick.ReadValue().sqrMagnitude > 0.09f;
        }

        void Terminar()
        {
            ativo = false; emGuarda = false; filaClipe = null; soTronco = false; chuteAndando = false; pesoPernas = 1f;
            j.FimPoseCena(); j.PesoCena = 1f; j.PesoPernas = 1f; j.poseFixa = null; j.congelado = false;
        }

        /// <summary>
        /// Morador acertou o jogador (RevideNpc): o jogador vira para quem bateu e cambaleia para trás (reacao_cambalear);
        /// o golpe/guarda em curso é cortado. Devolve false se não deu para reagir (no ar, escalando, pipa…).
        /// </summary>
        public bool Apanhar(Vector3 atacante)
        {
            if (GetComponent<Jogador>() != null && FindFirstObjectByType<Jogo>() is Jogo jogo) jogo.LevouGolpe();   // barra de vida (16/10/2026)
            if (j == null || !j.grounded || j.Escalando || PoseCalculadaGenies.Quadros(APANHOU) == 0) return false;
            if (apanhando && tApanha < 0.25f) return true;           // dois golpes colados: o primeiro já está jogando para trás
            var d = atacante - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) j.facing = Tri.YawDe(d);
            ativo = false; emGuarda = false; filaClipe = null; soTronco = false; chuteAndando = false; pesoPernas = 1f;
            apOrigem = transform.position; apRot = Tri.Rot(j.facing); tApanha = 0f; apanhando = true;
            j.congelado = true; j.poseFixa = "idle"; j.PesoPernas = 1f; j.PesoCena = 0f;
            j.PoseCena(APANHOU, 0f, apOrigem, apRot);
            PipaVerse.Audio.SonsCidade.Acerto(transform.position, false, gameObject);   // 13/10: pancada + gemido do jogador
            return true;
        }

        void AtualizarApanhando(float dt)
        {
            tApanha += dt * PipaVerse.GTA4.RitmoLuta.VelocidadeReacaoJogador;   // 03/11 RitmoLuta
            int n = PoseCalculadaGenies.Quadros(APANHOU);
            float q = Mathf.Min(tApanha * 30f, n - 1);
            j.PesoCena = Mathf.Min(1f, tApanha / 0.06f);              // entra quase seco: é pancada
            j.PoseCena(APANHOU, q, apOrigem, apRot);
            if (q < n - 1) return;
            // terminou de pé: o jogador passa a estar onde o corpo acabou (deslocamento horizontal do quadril no clipe)
            var desl = PoseCalculadaGenies.QuadrilEm(APANHOU, n - 1) - PoseCalculadaGenies.QuadrilEm(APANHOU, 0f); desl.y = 0f;
            var mov = apRot * desl;
            if (j.cc != null && j.cc.enabled) j.cc.Move(mov); else transform.position += mov;
            apanhando = false; PipaVerse.GTA4.PonteLuta.FimDaReacao(gameObject);
            j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
        }

        void Update()
        {
            if (GetComponent<PipaVerse.GTA4.EntradaLuta>() is PipaVerse.GTA4.EntradaLuta enL && enL != null && enL.NoBuffer(PipaVerse.GTA4.BotaoLuta.Ataque2)) Direto();
            if (!ativo && !apanhando && PipaVerse.GTA4.PonteLuta.Bloqueando(gameObject) && j != null && !j.Escalando)
            { ativo = true; emGuarda = true; tGuarda = 0f; peso = 0f; origem = transform.position; rot = Tri.Rot(j.facing); soTronco = Andando(); Pernas(); }   // GTA4 LUT-11
            // 23/11/2026 (T23 novo4): golpe no chão guardado à espera do mapa do deitado — sai quando o mapa fica pronto; descartado se
            // passou ESPERA_MAPA_S, se o jogador apanhou/não pode bater, ou se não há mais ninguém deitado à frente
            if (pendenteClipe != null)
            {
                if (apanhando || Time.time > pendenteAte || (ativo && !emGuarda) || (!ativo && (j == null || j.congelado || j.Escalando)) || pendenteAlvo == null || !Deitado(pendenteAlvo)) pendenteClipe = null;
                else if (!EsperaMapa(pendenteAlvo))   // mapa pronto (enquanto espera não varre os moradores: só olha o alvo guardado)
                {
                    var cp = pendenteClipe; float ate = pendenteAte; pendenteClipe = null;
                    if (DeitadoAFrente(2.4f) == pendenteAlvo) { Comecar(cp); if (pendenteClipe != null) pendenteAte = ate; }   // ainda é ele à frente
                }
            }
            if (apanhando) { AtualizarApanhando(Time.deltaTime); return; }
            if (!ativo) return;
            float dt = Time.deltaTime;
            // andou (golpe parado ou chute já terminado): passa a ser só da cintura para cima e o jogador anda
            if (!soTronco && (emGuarda || System.Array.IndexOf(CHUTES, clipe) < 0) && QuerAndar()) { soTronco = true; Pernas(); }
            SeguirJogador(dt);
            if (emGuarda)
            {
                // guarda viva em laço (andando, só nos braços) por GUARDA_S; pular sai na hora; a saída mistura de volta
                tGuarda += dt;
                var kb = Entrada.Digitando ? null : Keyboard.current;
                bool pulo = kb != null && kb.spaceKey.isPressed;
                bool bloq = PipaVerse.GTA4.PonteLuta.Bloqueando(gameObject); if (bloq) tGuarda = 0f; bool sair = pulo || (tGuarda > GUARDA_S && !bloq);   // GTA4 LUT-11
                peso = sair ? Mathf.MoveTowards(peso, 0f, dt / (pulo ? 0.06f : MISTURA_S)) : Mathf.MoveTowards(peso, 1f, dt / 0.3f);   // GTA4: entrada do bloqueio em 0,3 s
                j.PesoCena = peso;
                int qg = PoseCalculadaGenies.Quadros(GUARDA);
                j.PoseCena(GUARDA, Mathf.Repeat(tGuarda * 30f, qg), origem, rot);
                if (sair && peso <= 0.001f) Terminar();
                return;
            }
            if (paradaImpacto > 0f) paradaImpacto -= dt; else t += dt * PipaVerse.GTA4.PonteLuta.Velocidade(gameObject);   // GTA4 velocidade/hit-stop
            if (entrando) { peso = Mathf.MoveTowards(peso, 1f, dt / MISTURA_S); if (peso >= 1f) entrando = false; }
            else peso = 1f;
            j.PesoCena = peso;
            int q = PoseCalculadaGenies.Quadros(clipe);
            float quadro = Mathf.Min(t * 30f, q - 1);
            j.PoseCena(clipe, quadro, origem, rot);
            float imp = Impacto(clipe);
            if (passoMalha && !acertou) { if (seguraR != null) seguraR.SegurarNoChao(SEGURA_S); if (seguraC != null) seguraC.SegurarNoChao(SEGURA_S); }   // T23 novo4: deitado até o impacto
            // independente do FPS (o editor chega a pular 6 quadros da animação de uma vez): o passo sempre se completa e o contato
            // vale pela ponta medida no quadro do impacto (onde a mão/pé/joelho realmente chega) ou pelo osso que se vê
            if (alvo != null && temPonta && !passoOk) { Aproximar(Mathf.Min(quadro, imp)); passoOk = quadro >= imp; }
            // 22/11/2026 (T23): golpe no chão com o passo pela malha — o pé encosta no corpo no quadro do impacto por construção
            if (!acertou && passoMalha && alvo != null && quadro >= imp) { acertou = true; if (contatoMalha) Acertar(alvo); }
            if (!acertou && !passoMalha && alvo != null && temPonta && quadro >= imp - CorpoLuta.JANELA_ANTES)
            {
                var prevista = origem + rot * pontaLocal;
                if (CorpoLuta.Contato(prevista, animAlvo, alvo.transform.position, out _, out _)
                    || CorpoLuta.Contato(ossoPonta.position, animAlvo, alvo.transform.position, out _, out _)) { acertou = true; Acertar(alvo); }
                else if (quadro > imp + CorpoLuta.JANELA_DEPOIS) acertou = true;   // passou: pegou no ar
            }
            if (!acertou && !temPonta && quadro >= imp) { acertou = true; Acertar(); }   // sem medida: o acerto antigo por distância
            if (quadro < q - 1) return;
            fimGolpe = Time.time; PipaVerse.GTA4.PonteLuta.FimDoGolpe(gameObject);
            if (NoChao(clipe)) fimChao = Time.time;   // T23: a janela da alternância conta do fim do golpe no chão
            if (filaClipe != null && NoChao(filaClipe))   // T23: o golpe no chão guardado sai como foi escolhido (se o morador ainda está deitado)
            { if (DeitadoAFrente(2.4f) != null) { Comecar(filaClipe); if (pendenteClipe == null) return; } filaClipe = null; }   // T23 novo4: guardado à espera do mapa = segue para a guarda
            if (filaClipe != null) { var c = PipaVerse.GTA4.PonteLuta.ClipeDoJogador(gameObject, filaBotaoSoco ? PipaVerse.GTA4.BotaoLuta.Ataque : PipaVerse.GTA4.BotaoLuta.Chute, false) ?? filaClipe; if (PoseCalculadaGenies.Quadros(c) == 0) c = filaClipe; Comecar(c); if (pendenteClipe == null) return; }   // GTA4: combo só segue se acertou
            // golpe terminou na guarda: fica em guarda viva (a guarda em laço começa no mesmo quadro 0)
            emGuarda = true; tGuarda = 0f; peso = 1f;
            // chute andando terminou: a guarda segue só no tronco enquanto ele anda (as pernas voltam para a caminhada)
            if (chuteAndando) { chuteAndando = false; soTronco = Andando(); Pernas(); }
        }
    }
}

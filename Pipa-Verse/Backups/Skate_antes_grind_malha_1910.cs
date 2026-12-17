using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Andar de skate (bloco 3 do plano "Esportes e rodas", 14/10/2026). Física calibrada pela engenharia reversa do Skater XL
    /// (extracao_re_skaterxl_bmxstreets.md, 13/10/2026), adaptada ao CharacterController do jogador (sem Rigidbody):
    /// • chão por 4 raycasts, um em cada roda, com 5 cm de curso (<see cref="Skateboard.NoChao"/>); a média dá o plano do chão;
    /// • rolamento com atrito 0,01 (boardPhysicsMaterial) e a gravidade ao longo da rampa (desce sozinho, sobe perdendo);
    /// • remada (SHIFT, 15/10): só com Shift segurado, no tempo do clipe do Skater XL (entra 0,47 s → ciclo 1,37 s → sai 0,7 s);
    ///   o skate só ganha velocidade nos quadros em que o pé de trás está no chão (curva 1,4 → 1,0, pushCurve), teto 8 m/s;
    /// • trucks: inclinar o shape (A/D) vira as rodas pelo kingpin a 35° (TruckSettings.Angle 145°): tan δ = tan(inclinação)·sin 35°,
    ///   os dois trucks viram em sentidos opostos → ω = 2·v·tan δ / entre-eixos, limitado pela aderência lateral (0,8 g);
    /// • freio (S): pé no chão — material 1,30 do Skater XL com ~40% do peso no pé (6 m/s²); o skate não anda de ré;
    /// • ollie (Espaço): a mesma troca de velocidade do BMX Streets (normal do solo × para cima, 50/50) para 0,35 m em chão plano;
    /// • meio-fio (> 4,5 cm, duas vezes o raio da roda) de frente: o skate para (roda de 44 mm não sobe degrau).
    /// E perto de um <see cref="Skateboard"/> sobe, E no skate freia e desce (pelo lado dos dedos). Qualquer teleporte do jogador
    /// (missão, R/T) desmonta na hora (Jogador.Teleportar).
    /// 15/10/2026: CORPO = CLIPES DO SKATER XL (amostrados no esqueleto Genies, Resources/pose_skate_*.json) e o lugar do shape em
    /// cada quadro (Resources/skate_*.json): andar (Riding, laço), curva esq./dir. (TurnLeft/Right, misturada pela inclinação),
    /// remar entra/ciclo/sai (Shift), frear (Idle2Brake, S e ao descer), ollie (= trecho APROVADO da demonstração do Blender, Pop
    /// + Extend contínuos com o shape seguindo os pés: q0–3 no tempo real até o pop, q3–14 esticados no tempo do voo da física). A origem do corpo é posta para o shape ficar onde o jogo o deixa.
    /// </summary>
    public class Skate : MonoBehaviour
    {
        // ---- Skater XL (PushSettings, PhysicsMaterials, TruckSettings)
        const float VEL_MAX_REMADA = 8.0f, REMADA = 7.0f, REMADA_FORTE = 1.8f, REMADA_DUR = 0.5f, REMADA_PAUSA = 0.45f;
        const float REMADA_CURVA_INICIO = 1.4f, REMADA_CURVA_FIM = 1.0f;
        const float ATRITO_ROLAR = 0.01f, FREIO_PE = 6.0f, ARRASTO = 0.004f, VEL_MAX = 12f;
        const float KINGPIN = 35f, INCLINA_MAX = 18f, INCLINA_TEMPO = 0.15f, ADERENCIA_G = 0.8f;
        // ---- BMX Streets (HopData.IntegrateFixed), para o ollie
        const float ALTURA_OLLIE = 0.35f, HOP_REL = 0.5f;
        // ---- animação (clipes do Skater XL); quadros do ciclo de remada em que o pé de trás empurra o chão (medido no Blender)
        const float Q_SAI_REMADA = 25f;   // quadro da remada que casa com o 1º quadro do Push2Idle (medido nos clipes do jogo)
        const float Q_POUSO = 14f, FOLGA_VOO = 0.008f;   // clipe do ollie: q0–3 pop, q3–14 voo, q14–20 pouso (emenda no andar q6, como na demonstração)
        const float TRANS = 0.2f, Q_POP = 3f, Q_PE_INI = 5f, Q_PE_FIM = 13f, REMADA_PE = REMADA * REMADA_DUR / ((Q_PE_FIM - Q_PE_INI) / 30f);
        enum Anim { Andar, RemarEntra, Remar, RemarSai, Frear, FrearVolta, Pop, Ar, Pouso, Manual, Grind }
        class Clipe
        {
            public string nome; public int n; public Vector3[] pos; public Quaternion[] rot;
            /// <summary>Manobra no ar (17/10): quadro do pop e do pouso; ao pousar o shape fica virado (shove-it 180) e/ou o corpo
            /// meia volta (180, bigspin: segue de fakie).</summary>
            public float qPop = 3f, qPouso = 14f; public bool virado, corpo;
            /// <summary>18/10/2026: manobra ASSADA no Blender (aprovada pelo Eduardo): o shape de cada quadro já vem calculado em
            /// relação ao corpo (giro do flip, descida mínima, pegada) — nada é recalculado aqui. apoio = ponto do shape que toca o
            /// chão (manual/casper) ou o ponto de cima do corrimão (grind); trilhoDir = direção do corrimão no espaço do corpo.</summary>
            public bool assado; public Vector3[] apoio; public Vector3 trilhoDir = Vector3.forward;
            [System.Serializable] class J { public int quadros; public float[] pos; public float[] rot; public int q_pop, q_pouso, virado, corpo, assado; public float[] apoio, trilho_dir; }
            public static Clipe Ler(string nome)
            {
                var c = new Clipe { nome = "pose_skate_" + nome };
                var ta = Resources.Load<TextAsset>("skate_" + nome);
                var j = ta != null ? JsonUtility.FromJson<J>(ta.text) : null;
                if (j != null && j.q_pouso > 0) { c.qPop = j.q_pop; c.qPouso = j.q_pouso; c.virado = j.virado != 0; c.corpo = j.corpo != 0; }
                c.n = j != null ? j.quadros : 1; c.pos = new Vector3[c.n]; c.rot = new Quaternion[c.n];
                if (j != null && j.assado != 0)
                {
                    c.assado = true;
                    if (j.apoio != null && j.apoio.Length >= c.n * 3)
                    {
                        c.apoio = new Vector3[c.n];
                        for (int i = 0; i < c.n; i++) c.apoio[i] = new Vector3(j.apoio[i * 3], j.apoio[i * 3 + 1], j.apoio[i * 3 + 2]);
                    }
                    if (j.trilho_dir != null && j.trilho_dir.Length == 3) c.trilhoDir = new Vector3(j.trilho_dir[0], j.trilho_dir[1], j.trilho_dir[2]);
                }
                for (int i = 0; i < c.n; i++)
                {
                    c.pos[i] = j != null ? new Vector3(j.pos[i * 3], j.pos[i * 3 + 1], j.pos[i * 3 + 2]) : Vector3.zero;
                    c.rot[i] = j != null ? new Quaternion(j.rot[i * 4], j.rot[i * 4 + 1], j.rot[i * 4 + 2], j.rot[i * 4 + 3]) : Quaternion.identity;
                }
                return c;
            }
            public Vector3 Pos(float q) { q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Vector3.Lerp(pos[a], pos[b], q - a); }
            public Quaternion Rot(float q) { q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Quaternion.Slerp(rot[a], rot[b], q - a); }
            public Vector3 Apoio(float q) { if (apoio == null) return Pos(q); q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Vector3.Lerp(apoio[a], apoio[b], q - a); }
        }
        static Clipe cAndar, cCurvaE, cCurvaD, cEntra, cRemar, cSai, cFrear, cOllie;
        Anim anim; float qFrearSaida; float tAnim, tAndar, tTrans = 99f, qAnt, dtAnim, tVoo = 0.4f, yChaoOllie; Clipe clipeAnt; bool decolou;

        // ---- MANOBRAS DA REELO SKATE (17/10/2026): as 4 vagas equipadas nas teclas 1–4 (Bíblia P1: até quatro equipadas; Espaço =
        // ollie, fora das vagas). Clipes do Skater XL convertidos no Genies (Resources/pose_skate_mn_<id> + skate_mn_<id>).
        /// <summary>Vaga pedida neste quadro (0–3; −1 = nenhuma). O Jogo preenche com as teclas 1–4 enquanto o skate está ativo.</summary>
        [System.NonSerialized] public int vaga = -1;
        /// <summary>Manobra equipada na vaga (id do catálogo da LojaSkate) ou null.</summary>
        public static System.Func<int, string> ManobraNaVaga;
        static readonly System.Collections.Generic.Dictionary<string, Clipe> manobras = new System.Collections.Generic.Dictionary<string, Clipe>();
        static Clipe Manobra(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!manobras.TryGetValue(id, out var c)) { c = Resources.Load<TextAsset>("skate_mn_" + id) != null ? Clipe.Ler("mn_" + id) : null; manobras[id] = c; }
            return c;
        }
        /// <summary>
        /// 17/10 (método rápido, pedido do Eduardo): manobras do AR = corpo do OLLIE APROVADO + giro calculado do shape (graus):
        /// flip = eixo do comprimento (− kickflip, + heelflip), shuv = eixo da normal (+ backside), impossible = em pé em volta do
        /// truck de trás, corpo = o corpo gira junto (180/bigspin: segue de fakie).
        /// </summary>
        static readonly System.Collections.Generic.Dictionary<string, Vector4> GIROS = new System.Collections.Generic.Dictionary<string, Vector4>
        {
            { "nollie", new Vector4(0, 0, 0, 0) }, { "kickflip", new Vector4(-360, 0, 0, 0) }, { "heelflip", new Vector4(360, 0, 0, 0) },
            { "pop_shove_it", new Vector4(0, 180, 0, 0) }, { "shove_360", new Vector4(0, 360, 0, 0) },
            { "varial_kickflip", new Vector4(-360, 180, 0, 0) }, { "varial_heelflip", new Vector4(360, -180, 0, 0) },
            { "hardflip", new Vector4(-360, -180, 0, 0) }, { "inward_heelflip", new Vector4(360, 180, 0, 0) },
            { "tre_flip", new Vector4(-360, 360, 0, 0) }, { "laser_flip", new Vector4(360, -360, 0, 0) }, { "double_kickflip", new Vector4(-720, 0, 0, 0) },
            { "impossible", new Vector4(0, 0, 360, 0) }, { "fs_180", new Vector4(0, -180, 0, -180) }, { "bs_180", new Vector4(0, 180, 0, 180) },
            { "bigspin", new Vector4(0, 360, 0, 180) },
        };
        string giroPedido, giroAtual;
        static readonly string[] GRINDS = { "grind_50_50", "boardslide", "grind_5_0", "nosegrind", "lipslide", "tailslide", "smith", "feeble", "crooked", "darkslide", "kickflip_boardslide" };
        static readonly string[] NO_CHAO = { "manual", "nose_manual", "casper", "fakie" };
        /// <summary>Clipe do pulo em curso (ollie pelo Espaço ou a manobra da vaga) e o pedido deste quadro.</summary>
        Clipe cPulo, cPuloPedido, cChao;
        /// <summary>Andando de fakie (corpo e shape meia volta em relação ao sentido em que o skate anda) e shape virado (nose atrás).</summary>
        bool fakie, shapeVirado;
        string grindArmado; float tArmado;
        // grind em curso: trilho (a→b), posição e velocidade ao longo dele, manobra
        bool grindando; Vector3 gA, gB; float gS, gV; string gId; Clipe cGrind; Quaternion rotBoardSaida; float tSaidaGrind = 99f;
        const float GRIND_ATRITO = 0.25f * 9.81f, GRIND_VEL_MIN = 1.5f, GRIND_ALCANCE = 0.45f, GRIND_SOBE = 0.30f, GRIND_DESCE = 0.35f;
        const float ALCANCE_MONTAR = 1.6f, AGUA_MAX = 0.12f, DEGRAU_MAX = 0.045f, LADO_DESCER = 0.5f;
        /// <summary>O Jogo passa as teclas a cada quadro: frente (W/S), lado (A/D), correr (Shift) e Espaço.</summary>
        [System.NonSerialized] public float frente, lado; [System.NonSerialized] public bool correr, pular;
        /// <summary>Testes automáticos: quando definidos, valem no lugar das teclas.</summary>
        public static float? FrenteTeste, LadoTeste; public static bool? CorrerTeste; public static bool PularTeste;

        enum Fase { Andando, Descendo }
        Jogador j; CharacterController cc;
        Skateboard board; Fase fase;
        /// <summary>
        /// 17/10/2026 (Reelo Skate): multiplicador da peça instalada no skate montado ("shape", "rolamentos", "rodas", "trucks",
        /// "lixa"); o Jogo responde 1 para os skates públicos e o nível comprado para o skate do jogador.
        /// </summary>
        public static System.Func<Skateboard, string, float> MultPeca;
        float Mp(string id) => MultPeca != null && board != null ? MultPeca(board, id) : 1f;
        float VelMaxRemada => VEL_MAX_REMADA * Mp("rolamentos");
        float yaw, v, vy, inclina, inclinaVel, rodas, tRemada = -1f, tAr;
        bool noAr; Vector3 normalSolo = Vector3.up; Quaternion rotSolo = Quaternion.identity; int rodasNoChao;

        public bool Ativo => board != null;
        /// <summary>Subindo/descendo (sem animação por enquanto: nunca).</summary>
        public bool Animando => false;
        public bool NoAr => noAr;
        public float Velocidade => v;
        /// <summary>Inclinação do shape (graus, + = esquerda).</summary>
        public float Inclinacao => inclina;
        /// <summary>Remando neste instante (pé no chão), para a animação futura e o som.</summary>
        public bool Remando => anim == Anim.Remar && PeEmpurrando;
        bool PeEmpurrando { get { float q = Mathf.Repeat(tAnim * 30f, cRemar.n - 1); return q >= Q_PE_INI && q < Q_PE_FIM; } }

        void Awake()
        {
            j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>();
            if (cAndar == null)
            {
                cAndar = Clipe.Ler("andar"); cCurvaE = Clipe.Ler("curva_esq"); cCurvaD = Clipe.Ler("curva_dir"); cEntra = Clipe.Ler("remar_entra");
                cRemar = Clipe.Ler("remar"); cSai = Clipe.Ler("remar_sai"); cFrear = Clipe.Ler("frear"); cOllie = Clipe.Ler("ollie");
            }
        }

        /// <summary>Distância (no chão) até o skate livre mais perto ao alcance do E; infinito se nenhum.</summary>
        public float DistanciaSkate()
        {
            if (Ativo || j == null || j.congelado || !j.grounded) return float.PositiveInfinity;
            MaisPerto(out float d);
            return d;
        }

        /// <summary>E: desce se está no skate; sobe se há um skate perto. Devolve true se usou a tecla.</summary>
        public bool AlternarMontar(bool podeMontar)
        {
            if (Ativo) { if (fase == Fase.Andando) fase = Fase.Descendo; return true; }
            if (!podeMontar || j == null || j.congelado || !j.grounded) return false;
            var b = MaisPerto(out _);
            if (b == null) return false;
            Montar(b);
            return true;
        }

        Skateboard MaisPerto(out float dist)
        {
            Skateboard melhor = null; dist = float.PositiveInfinity;
            foreach (var b in FindObjectsByType<Skateboard>(FindObjectsSortMode.None))
            {
                if (b.Montado) continue;
                float x = Vector3.Distance(new Vector3(b.transform.position.x, 0f, b.transform.position.z), new Vector3(transform.position.x, 0f, transform.position.z));
                if (x < ALCANCE_MONTAR && x < dist && Mathf.Abs(b.transform.position.y - transform.position.y) < 1.2f) { dist = x; melhor = b; }
            }
            return melhor;
        }

        void Montar(Skateboard b)
        {
            yaw = Tri.YawDe(b.transform.forward);
            board = b; board.Montar(true);
            v = 0f; vy = 0f; inclina = 0f; inclinaVel = 0f; rodas = 0f; tRemada = -1f; noAr = false; fase = Fase.Andando;
            anim = Anim.Andar; tAnim = 0f; tTrans = 99f; clipeAnt = null; decolou = false; dtAnim = 0f;
            fakie = false; shapeVirado = false; grindando = false; grindArmado = null; cPulo = cOllie; cPuloPedido = null; cChao = null; tSaidaGrind = 99f;
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 1f;
            // pés em cima do shape, assentado no chão de verdade embaixo das 4 rodas
            board.NoChao(b.transform.position, Tri.Rot(yaw), out var noChao, out rotSolo, out normalSolo);
            MoverJogador(noChao - normalSolo * board.AlturaOrigem + normalSolo * board.AlturaShape);
            Colocar();
        }

        /// <summary>Desce na hora, sem animação (teleporte): o skate fica parado no lugar, o jogador ao lado.</summary>
        public void Desmontar() => Soltar();

        void Soltar()
        {
            if (!Ativo) return;
            var b = board; board = null;
            b.Montar(false);
            var chao = transform.position - Vector3.up * b.AlturaShape;
            if (Skateboard.Chao(transform.position, out float yChao, out _)) chao.y = yChao;
            b.Estacionar(chao, yaw);
            j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
            j.Teleportar(chao + Tri.Rot(yaw) * Vector3.right * LADO_DESCER);   // desce pelo lado dos dedos (base regular; direita = Rot(yaw)*right, como no Pedalar)
            j.facing = yaw - Mathf.PI / 2f;
        }

        void Update()
        {
            if (!Ativo) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f); tSaidaGrind += dt;
            float fr = FrenteTeste ?? frente, ld = LadoTeste ?? lado; bool rp = CorrerTeste ?? correr;
            bool descendo = fase == Fase.Descendo;
            if (descendo) { fr = -1f; ld = 0f; }                                              // E: freia com o pé e desce parado
            bool quer = pular || PularTeste; pular = false; PularTeste = false;
            float g = j.gravidade;
            cPuloPedido = quer ? cOllie : null; if (quer) giroPedido = null;
            // ---- vaga 1–4: manobra do ar (pulo com o clipe dela), do chão (manual/fakie) ou grind (arma; no chão já sai no ollie)
            int vg = vaga; vaga = -1;
            string mid = vg >= 0 && ManobraNaVaga != null && !descendo ? ManobraNaVaga(vg) : null;
            if (grindando) { AtualizarGrind(dt, g, quer); return; }
            if (!string.IsNullOrEmpty(mid))
            {
                if (System.Array.IndexOf(GRINDS, mid) >= 0)
                {
                    grindArmado = mid; tArmado = 0f;
                    if (!noAr && anim != Anim.Pop) { quer = true; cPuloPedido = cOllie; giroPedido = mid == "kickflip_boardslide" ? "kickflip" : null; }
                }
                else if (System.Array.IndexOf(NO_CHAO, mid) >= 0)
                {
                    if (mid == "fakie") { if (!noAr && anim == Anim.Andar) { fakie = !fakie; Trocar(Anim.Andar); } }
                    else if (anim == Anim.Manual) Trocar(Anim.Andar);
                    else if (!noAr && (anim == Anim.Andar || anim == Anim.RemarSai) && (cChao = Manobra(mid)) != null) Trocar(Anim.Manual);
                }
                else if (!noAr && GIROS.ContainsKey(mid)) { quer = true; cPuloPedido = Manobra(mid) ?? cOllie; giroPedido = mid; }   // 18/10: corpo do Skater XL da própria manobra (assada)
            }
            if (grindArmado != null && !noAr && anim != Anim.Pop && (tArmado += dt) > 0.8f) grindArmado = null;   // pousou sem trilho: desarma

            // ---- chão embaixo das 4 rodas (Skater XL): quantas tocam, plano médio
            var rotYaw = Tri.Rot(yaw);
            var pChao = transform.position - Vector3.up * board.AlturaShape;
            rodasNoChao = board.NoChao(pChao, rotYaw, out var noChao, out var rotCaimento, out var normal);
            // grind: no ar com uma manobra de grind armada e o shape perto de um trilho (Grind_*) → encaixa ANTES de contar como pouso
            // (as rodas tocam o próprio trilho)
            if (noAr && grindArmado != null && TentarGrind(pChao)) { dtAnim = dt; Colocar(); return; }
            bool noChaoAgora = rodasNoChao >= 2 && (!noAr || vy <= 0f);
            if (noAr && noChaoAgora) { noAr = false; vy = 0f; }                              // pousou
            if (!noAr && rodasNoChao == 0) { noAr = true; vy = Mathf.Min(vy, 0f); tAr = 0f; }   // saiu do chão (beirada)
            bool chao = !noAr;
            if (chao) { normalSolo = normal; rotSolo = rotCaimento; }
            var frentePlano = rotSolo * Vector3.forward;                                      // frente ao longo da rampa

            // ---- velocidade ao longo do shape
            float vyMedia = vy;
            if (chao)
            {
                v += -g * frentePlano.y * dt;                                                 // gravidade ao longo da rampa
                v = Mathf.MoveTowards(v, 0f, ATRITO_ROLAR * g * dt);                          // atrito de rolamento 0,01
                v -= ARRASTO * v * Mathf.Abs(v) * dt;                                         // ar
                // remada (Shift): só nos quadros do ciclo em que o pé de trás está no chão (curva 1,4 → 1,0)
                if (anim == Anim.Remar && PeEmpurrando && v < VelMaxRemada)
                {
                    float u = (Mathf.Repeat(tAnim * 30f, cRemar.n - 1) - Q_PE_INI) / (Q_PE_FIM - Q_PE_INI);
                    v = Mathf.Min(VelMaxRemada, v + REMADA_PE * Mathf.Lerp(REMADA_CURVA_INICIO, REMADA_CURVA_FIM, u) * dt);
                }
                if (fr < -0.1f) v = Mathf.MoveTowards(v, 0f, FREIO_PE * dt);                 // pé no chão: só freia, nunca ré
                v = Mathf.Clamp(v, -VEL_MAX, VEL_MAX);
            }
            else { tRemada = -1f; float vy0 = vy; vy -= g * dt; tAr += dt; vyMedia = 0.5f * (vy0 + vy); }   // trapézio

            // ---- trucks: inclinar vira (kingpin 35°), só com o skate andando no chão
            float inclinaAlvo = chao && Mathf.Abs(v) > 0.05f ? -ld * INCLINA_MAX : 0f;       // + = esquerda
            inclina = Mathf.SmoothDamp(inclina, inclinaAlvo, ref inclinaVel, INCLINA_TEMPO, Mathf.Infinity, dt);
            if (chao && Mathf.Abs(v) > 0.05f && Mathf.Abs(inclina) > 0.01f)
            {
                float delta = Mathf.Atan(Mathf.Tan(Mathf.Abs(inclina) * Mathf.Deg2Rad) * Mathf.Sin(KINGPIN * Mathf.Deg2Rad)) * Mp("trucks");
                float omega = 2f * Mathf.Abs(v) * Mathf.Tan(delta) / board.EntreEixos;           // rad/s, os dois trucks viram
                omega = Mathf.Min(omega, ADERENCIA_G * Mp("rodas") * g / Mathf.Max(Mathf.Abs(v), 0.5f));       // aderência lateral: v·ω ≤ 0,8 g
                yaw += Mathf.Sign(inclina) * Mathf.Sign(v) * omega * dt;
            }

            // ---- água funda à frente: para na beira
            if (Mathf.Abs(v) > 0.01f)
            {
                var adiante = transform.position + Tri.Frente(yaw) * (Mathf.Sign(v) * 0.8f + v * dt);
                var nivel = AguaMundo.Nivel(adiante);
                if (nivel.HasValue && nivel.Value - (transform.position.y - board.AlturaShape) > AGUA_MAX) v = 0f;
            }
            // ---- meio-fio de frente: roda de 44 mm não sobe degrau acima de 4,5 cm → para
            if (chao && Mathf.Abs(v) > 0.05f)
            {
                var centro = noChao - normalSolo * board.AlturaOrigem;
                var nariz = centro + Tri.Frente(yaw) * Mathf.Sign(v) * (board.EntreEixos * 0.5f + 0.15f + Mathf.Abs(v) * dt);
                if (Skateboard.Chao(nariz, out float yN, out _) && yN - centro.y > DEGRAU_MAX && yN - centro.y < 0.6f) v = 0f;
            }

            // ---- ollie: troca de velocidade do BMX Streets (normal do solo × para cima, 50/50)
            if (quer && chao && !descendo && anim != Anim.Pop && anim != Anim.Ar) { cPulo = cPuloPedido ?? cOllie; giroAtual = giroPedido; giroPedido = null; Trocar(Anim.Pop, false); decolou = false; yChaoOllie = transform.position.y - board.AlturaShape; }
            if (anim == Anim.Pop && !decolou && chao && tAnim * 30f >= cPulo.qPop)            // pop do clipe (q3): o skate sai do chão
            {
                decolou = true;
                float forca = Mathf.Sqrt(2f * g * ALTURA_OLLIE * Mp("shape"));
                var vJ = normalSolo * (forca * HOP_REL) + Vector3.up * (forca * (1f - HOP_REL));
                float vy0 = vJ.y; vy = vy0 - g * dt; vyMedia = 0.5f * (vy0 + vy);               // gravidade já no quadro do ollie
                v += Vector3.Dot(vJ, Tri.Frente(yaw)); noAr = true; tAr = dt; chao = false; tRemada = -1f;
                tVoo = Mathf.Max(0.2f, 2f * vy0 / g); Trocar(Anim.Ar, false);
            }

            // ---- movimento: no chão os pés ficam no topo do shape sobre o plano médio das 4 rodas; no ar, gravidade
            Vector3 desl;
            if (chao)
            {
                var centro = noChao - normalSolo * board.AlturaOrigem;
                var alvo = centro + normalSolo * board.AlturaShape + frentePlano * v * dt;
                desl = alvo - transform.position;
            }
            else desl = Tri.Frente(yaw) * v * dt + Vector3.up * vyMedia * dt;
            // ---- grind: no ar com uma manobra de grind armada, o shape perto de um trilho (Grind_*) → encaixa nele
            if (noAr && grindArmado != null && TentarGrind(transform.position + desl - Vector3.up * board.AlturaShape)) { dtAnim = dt; Colocar(); return; }
            var flags = cc.Move(desl);
            if ((flags & CollisionFlags.Sides) != 0) v *= 0.3f;
            rodas += v / board.RaioRoda * dt;

            // ---- descer: só parado de vez
            if (descendo && Mathf.Abs(v) < 0.05f && chao) { Soltar(); return; }
            dtAnim = dt; Colocar();
        }

        /// <summary>Move o jogador sem passar pelo Teleportar (que desmonta).</summary>
        void MoverJogador(Vector3 p) { bool on = cc.enabled; cc.enabled = false; transform.position = p; cc.enabled = on; }

        /// <summary>Meia volta em torno da normal do shape (fakie / shape virado: o shape é simétrico, só a estampa muda de lado).</summary>
        static readonly Quaternion MEIA_VOLTA = Quaternion.AngleAxis(180f, Vector3.up);
        float YawCorpo => yaw + (fakie ? Mathf.PI : 0f);

        void Colocar()
        {
            float facing = YawCorpo - Mathf.PI / 2f;                                         // base regular: peito para a direita (Frente(yaw-90°) = Rot(yaw)*right)
            j.facing = facing; transform.rotation = Tri.Rot(facing);
            if (grindando) { board.Girar(rodas); Animar(); return; }                           // no trilho o Animar põe o shape
            // o shape fica embaixo dos pés (o jogador pode ter sido barrado por uma parede no Move), com o caimento do chão
            var rot = rotSolo * (fakie != shapeVirado ? MEIA_VOLTA : Quaternion.identity);
            if (tSaidaGrind < TRANS) rot = Quaternion.Slerp(rotBoardSaida, rot, tSaidaGrind / TRANS);   // saiu do trilho: o shape volta a andar reto em 0,2 s
            var pos = transform.position - rot * Vector3.up * (board.AlturaShape - board.AlturaOrigem);
            board.transform.SetPositionAndRotation(pos, rot);
            board.Girar(rodas);
            board.Inclinar(inclina);
            Animar();
        }

        void Trocar(Anim nova, bool misturar = true)
        {
            if (misturar) { Atual(out clipeAnt, out qAnt); tTrans = 0f; } else { clipeAnt = null; tTrans = 99f; }
            anim = nova; tAnim = 0f;
        }

        /// <summary>Clipe e quadro do estado atual.</summary>
        void Atual(out Clipe c, out float q)
        {
            switch (anim)
            {
                case Anim.RemarEntra: c = cEntra; q = Mathf.Min(tAnim * 30f, c.n - 1); break;
                case Anim.Remar: c = cRemar; q = Mathf.Repeat(tAnim * 30f, c.n - 1); break;
                case Anim.RemarSai: c = cSai; q = Mathf.Min(tAnim * 30f, c.n - 1); break;
                case Anim.Frear: c = cFrear; q = Mathf.Min(tAnim * 30f, c.n - 1); break;
                case Anim.FrearVolta: c = cFrear; q = Mathf.Max(0f, qFrearSaida - tAnim * 30f * 3f); break;   // o pé sobe pelo mesmo caminho
                case Anim.Pop: c = cPulo ?? cOllie; q = Mathf.Min(tAnim * 30f, c.qPop); break;
                case Anim.Ar: c = cPulo ?? cOllie; q = c.qPop + Mathf.Clamp01(tAr / tVoo) * (c.qPouso - c.qPop); break;   // voo esticado no tempo da física
                case Anim.Pouso: c = cPulo ?? cOllie; q = Mathf.Min(c.qPouso + tAnim * 30f, c.n - 1); break;
                case Anim.Manual: c = cChao ?? cAndar; q = Mathf.Repeat(tAnim * 30f, c.n - 1); break;
                case Anim.Grind: c = cGrind ?? cAndar; q = Mathf.Repeat(tAnim * 30f, c.n - 1); break;
                default: c = cAndar; q = Mathf.Repeat(tAndar * 30f, c.n - 1); break;
            }
        }

        /// <summary>Corpo no clipe do Skater XL do estado atual (com a transição de 0,2 s do anterior e a curva misturada pela
        /// inclinação); a origem do corpo vai para o shape ficar onde o clipe o deixa. No voo o shape segue o clipe.</summary>
        void Animar()
        {
            float dt = dtAnim; dtAnim = 0f; tAnim += dt; tAndar += dt; tTrans += dt;
            float fr = FrenteTeste ?? frente; bool rp = CorrerTeste ?? correr; bool desc = fase == Fase.Descendo;
            if (desc) fr = -1f;
            switch (anim)
            {
                case Anim.Andar:
                    if (!noAr && fr < -0.1f && Mathf.Abs(v) > 0.3f) Trocar(Anim.Frear);
                    else if (!noAr && rp && !desc && v < VelMaxRemada) Trocar(Anim.RemarEntra);
                    break;
                case Anim.RemarEntra: if (tAnim * 30f >= cEntra.n - 1) Trocar(Anim.Remar, false); break;
                case Anim.Remar:
                {
                    if (noAr) { Trocar(Anim.Andar); break; }
                    // soltou o Shift (ou chegou no teto): termina a remada no quadro em que o Push2Idle do jogo começa (q25)
                    float qa = Mathf.Repeat((tAnim - dt) * 30f, cRemar.n - 1), qn = Mathf.Repeat(tAnim * 30f, cRemar.n - 1);
                    bool passou = qa < Q_SAI_REMADA ? qn >= Q_SAI_REMADA || qn < qa : false;
                    if (passou && !(rp && !desc && v < VelMaxRemada)) Trocar(Anim.RemarSai);
                    break;
                }
                case Anim.RemarSai: if (tAnim * 30f >= cSai.n - 1) Trocar(Anim.Andar); break;
                case Anim.Frear:
                    // soltou o S: o clipe do freio volta de trás para frente (3×) até o quadro 0 (= pose do andar), sem atravessar o shape
                    if (noAr) Trocar(Anim.Andar);
                    else if (fr >= -0.1f && !desc) { qFrearSaida = Mathf.Min(tAnim * 30f, cFrear.n - 1); Trocar(Anim.FrearVolta, false); }
                    break;
                case Anim.FrearVolta:
                    if (noAr || qFrearSaida - tAnim * 30f * 3f <= 0f) Trocar(Anim.Andar);
                    else if (fr < -0.1f && Mathf.Abs(v) > 0.3f) { float qv = qFrearSaida - tAnim * 30f * 3f; Trocar(Anim.Frear, false); tAnim = qv / 30f; }
                    break;
                case Anim.Pop: if (!decolou && tAnim > 0.6f) Trocar(Anim.Andar); break;
                case Anim.Ar: if (!noAr) { Trocar(Anim.Pouso, false); yChaoOllie = transform.position.y - board.AlturaShape; } break;
                case Anim.Pouso:
                {
                    var cp = cPulo ?? cOllie;
                    if (noAr || cp.qPouso + tAnim * 30f >= cp.n - 1)
                    {
                        // o clipe termina com o shape virado (shove-it 180) e/ou o corpo meia volta (180, bigspin): segue assim
                        if (cp.virado) shapeVirado = !shapeVirado;
                        if (cp.corpo) fakie = !fakie;                                          // corpo e shape giraram juntos: fakie
                        if (giroAtual != null && GIROS.TryGetValue(giroAtual, out var gv))
                        {
                            if (Mathf.Abs(gv.w) > 1f) fakie = !fakie;
                            else if (Mathf.Abs(Mathf.Repeat(gv.y, 360f) - 180f) < 1f) shapeVirado = !shapeVirado;
                        }
                        giroAtual = null;
                        Trocar(Anim.Andar, false); tAndar = (cp.n - 1 - cp.qPouso) / 30f; cPulo = cOllie;
                    }
                    break;
                }
                case Anim.Manual:
                    if (noAr || (fr < -0.1f && Mathf.Abs(v) > 0.3f) || (rp && !desc) || Mathf.Abs(v) < 0.4f) Trocar(Anim.Andar);
                    break;
            }
            Atual(out var c, out float q);
            var rotCorpo = Quaternion.FromToRotation(Vector3.up, normalSolo) * Tri.Rot(YawCorpo);
            var centroChao = transform.position - normalSolo * board.AlturaShape;
            var virada = shapeVirado ? MEIA_VOLTA : Quaternion.identity;
            Vector3 origem;
            if (anim == Anim.Pop || anim == Anim.Ar || anim == Anim.Pouso)
            {
                // ollie e manobras: corpo e shape como no clipe (altura do clipe, a partir do chão da decolagem); só o avanço vem da física
                // giro da manobra: 0 no pop → 1 aos 60% do voo (os pés pegam o shape de volta); no pouso já completo
                float u = anim == Anim.Pop ? 0f : anim == Anim.Pouso ? 1f : Mathf.Clamp01((q - c.qPop - 0.5f) / ((c.qPouso - c.qPop) * 0.6f));
                float e = u * u * (3f - 2f * u);
                Vector4 gv = giroAtual != null && GIROS.TryGetValue(giroAtual, out var g4) ? g4 : Vector4.zero;
                if (Mathf.Abs(gv.w) > 1f) rotCorpo = Quaternion.AngleAxis(gv.w * e, normalSolo) * rotCorpo;      // 180 / bigspin: corpo junto
                origem = new Vector3(centroChao.x, yChaoOllie, centroChao.z) - rotCorpo * c.Pos(0f);
                var rb = rotCorpo * c.Rot(q) * virada; float folga = anim == Anim.Ar ? FOLGA_VOO : 0f;   // no voo o Unity interpola quadros rápidos: 8 mm de folga sob a sola
                var pb = origem + rotCorpo * c.Pos(q) + rb * Vector3.up * (board.AlturaOrigem - folga);
                if (!c.assado && (gv.x != 0f || gv.y != 0f || gv.z != 0f))                          // assada: o giro já vem no clipe
                {
                    // o shape gira em volta do próprio centro (impossible: do truck de trás) e desce enquanto gira, longe dos pés
                    var centro = pb + rb * Vector3.up * (0.059f - board.AlturaOrigem); var pivo = centro;
                    var giro = Quaternion.AngleAxis(gv.y * e, rb * Vector3.up) * Quaternion.AngleAxis(gv.x * e, rb * Vector3.forward);
                    if (gv.z != 0f) { pivo = centro - rb * Vector3.forward * board.EntreEixos * 0.5f; giro = Quaternion.AngleAxis(-gv.z * e, rb * Vector3.right) * giro; }
                    float desce = (gv.x != 0f || gv.z != 0f ? 0.17f : 0.04f) * Mathf.Sin(Mathf.PI * u);
                    pb = pivo + giro * (pb - pivo) - normalSolo * desce; rb = giro * rb;
                }
                board.transform.SetPositionAndRotation(pb, rb);
            }
            else if (anim == Anim.Manual)
            {
                // manual / nose manual / casper: o shape inclina como no clipe, com a roda que fica no chão sobre o chão
                var rb = rotCorpo * c.Rot(q) * virada;
                if (c.assado) origem = centroChao - rotCorpo * c.Apoio(q);                          // assada: o ponto do shape que toca o chão fica no chão
                else
                {
                    float sobe = Mathf.Abs(Mathf.Sin(Vector3.Angle(rb * Vector3.up, normalSolo) * Mathf.Deg2Rad)) * board.EntreEixos * 0.5f;
                    origem = centroChao + normalSolo * sobe - rotCorpo * c.Pos(q);
                }
                board.transform.SetPositionAndRotation(origem + rotCorpo * c.Pos(q) + rb * Vector3.up * board.AlturaOrigem, rb);
            }
            else if (anim == Anim.Grind) origem = PosicionarNoTrilho(c, q);
            else origem = centroChao - rotCorpo * c.Pos(q);                                       // shape onde o clipe o deixa
            float pesoAnt = clipeAnt != null && tTrans < TRANS ? 1f - tTrans / TRANS : 0f;
            if (pesoAnt > 0f)
            {
                origem = Vector3.Lerp(origem, centroChao - rotCorpo * clipeAnt.Pos(qAnt), pesoAnt);
                j.PoseCenaTransicao(c.nome, q, origem, rotCorpo, clipeAnt.nome, qAnt, pesoAnt);
            }
            else if (anim == Anim.Andar && Mathf.Abs(inclina) > 0.3f)
            {
                var cc_ = inclina > 0f ? cCurvaE : cCurvaD; float qc = Mathf.Repeat(tAndar * 30f, cc_.n - 1);
                float w = Mathf.Clamp01(Mathf.Abs(inclina) / INCLINA_MAX);
                origem = Vector3.Lerp(origem, centroChao - rotCorpo * cc_.Pos(qc), w);
                j.PoseCenaTransicao(cc_.nome, qc, origem, rotCorpo, c.nome, q, 1f - w);
            }
            else j.PoseCena(c.nome, q, origem, rotCorpo);
        }

        // ================================================================ GRIND (17/10/2026)
        // Trilhos = gatilhos finos "Grind_*" da cena (13 por pista de skate + Grind_Cidade: corrimãos/grades das pontes da Laje Nova
        // e corrimãos de escada sem parede ao lado). Física do Skater XL: atrito 0,25 no ferro (boardGrindPhysicsMaterial) e a
        // gravidade ao longo do trilho (corrimão de escada acelera descendo). Espaço sai com um ollie; no fim do trilho cai.
        struct Trilho { public Vector3 a, b; }
        static System.Collections.Generic.List<Trilho> trilhos;
        static System.Collections.Generic.List<Trilho> Trilhos()
        {
            if (trilhos != null) return trilhos;
            trilhos = new System.Collections.Generic.List<Trilho>();
            foreach (var bc in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                if (!bc.isTrigger || !bc.name.StartsWith("Grind_")) continue;
                var t = bc.transform; var c = t.TransformPoint(bc.center); var meio = t.forward * (bc.size.z * t.lossyScale.z * 0.5f);
                trilhos.Add(new Trilho { a = c - meio, b = c + meio });
            }
            return trilhos;
        }

        /// <summary>Como o shape apoia no trilho em cada manobra: onde (meio, truck de trás/da frente, tail), giro do shape em
        /// relação ao trilho (graus) e se o shape vai de ponta-cabeça (darkslide).</summary>
        static void ApoioDoGrind(string id, out string onde, out float giro, out bool deCabeca)
        {
            deCabeca = false;
            switch (id)
            {
                case "boardslide": case "kickflip_boardslide": onde = "meio"; giro = 90f; break;
                case "lipslide": onde = "meio"; giro = -90f; break;
                case "darkslide": onde = "meio"; giro = 90f; deCabeca = true; break;
                case "tailslide": onde = "tail"; giro = 75f; break;
                case "grind_5_0": onde = "tras"; giro = 0f; break;
                case "smith": onde = "tras"; giro = -15f; break;
                case "feeble": onde = "tras"; giro = 20f; break;
                case "nosegrind": onde = "frente"; giro = 0f; break;
                case "crooked": onde = "frente"; giro = 18f; break;
                default: onde = "trucks"; giro = 0f; break;                                   // 50-50
            }
        }
        static string ClipeDoGrind(string id) => id == "kickflip_boardslide" || (id == "darkslide" && Resources.Load<TextAsset>("skate_mn_darkslide") == null) ? "boardslide" : id;

        bool TentarGrind(Vector3 pChao)
        {
            float melhor = GRIND_ALCANCE; int achou = -1; float sAchou = 0f; var lista = Trilhos();
            for (int i = 0; i < lista.Count; i++)
            {
                var t = lista[i]; var ab = t.b - t.a; float len = ab.magnitude; if (len < 0.3f) continue;
                var d = ab / len; float s = Mathf.Clamp(Vector3.Dot(pChao - t.a, d), 0.15f, len - 0.15f); var p = t.a + d * s;
                float dy = pChao.y - p.y; if (dy < -GRIND_SOBE || dy > GRIND_DESCE) continue;
                float dh = new Vector2(pChao.x - p.x, pChao.z - p.z).magnitude;
                if (dh < melhor) { melhor = dh; achou = i; sAchou = s; }
            }
            if (achou < 0) return false;
            var tr = lista[achou]; gA = tr.a; gB = tr.b; gS = sAchou;
            var dir = (gB - gA).normalized; var vel = Tri.Frente(yaw) * v + Vector3.up * vy;
            gV = Vector3.Dot(vel, dir);
            if (Mathf.Abs(gV) < GRIND_VEL_MIN) gV = (Mathf.Abs(gV) > 0.01f ? Mathf.Sign(gV) : (Vector3.Dot(Tri.Frente(yaw), dir) >= 0f ? 1f : -1f)) * GRIND_VEL_MIN;
            gId = grindArmado; grindArmado = null; cGrind = Manobra(ClipeDoGrind(gId)) ?? cAndar;                       // sem clipe próprio: corpo do andar aprovado
            if (cGrind == null) return false;
            ApoioDoGrind(gId, out _, out float giro, out _);
            var anda = dir * Mathf.Sign(gV); anda.y = 0f;
            if (cGrind.assado) { var td = cGrind.trilhoDir; td.y = 0f; yaw = Tri.YawDe(anda.normalized) - Tri.YawDe(td.normalized); }   // corpo virado em relação ao corrimão igual ao Blender
            else yaw = Tri.YawDe(anda.normalized) + giro * Mathf.Deg2Rad;
            grindando = true; noAr = false; vy = 0f; fakie = false; decolou = false;
            Trocar(Anim.Grind);
            return true;
        }

        void AtualizarGrind(float dt, float g, bool ollie)
        {
            var ab = gB - gA; float len = ab.magnitude; var dir = ab / len;
            gV += -g * dir.y * dt;                                                                 // gravidade ao longo do trilho
            gV = Mathf.MoveTowards(gV, 0f, GRIND_ATRITO * dt);                                    // atrito do ferro
            gS += gV * dt;
            bool fim = gS < 0f || gS > len || Mathf.Abs(gV) < 0.3f;
            var p = gA + dir * Mathf.Clamp(gS, 0f, len);
            MoverJogador(p + Vector3.up * board.AlturaShape);
            if (fim || ollie) { SairGrind(dir * gV, ollie ? Mathf.Sqrt(2f * g * 0.25f) : 0f); dtAnim = dt; Colocar(); return; }
            dtAnim = dt; Colocar();
        }

        void SairGrind(Vector3 vel, float vy0)
        {
            grindando = false; rotBoardSaida = board.transform.rotation; tSaidaGrind = 0f;
            var h = vel; h.y = 0f; if (h.sqrMagnitude < 1e-4f) h = Tri.Frente(yaw);
            yaw = Tri.YawDe(h.normalized); v = h.magnitude; vy = vy0 + Mathf.Min(0f, vel.y);
            noAr = true; tAr = 0f; normalSolo = Vector3.up; rotSolo = Tri.Rot(yaw);
            MoverJogador(transform.position + Vector3.up * 0.04f);
            Trocar(Anim.Andar);
        }

        /// <summary>Corpo e shape no trilho: o ponto de apoio da manobra fica sobre a linha do trilho; o corpo segue o clipe.</summary>
        Vector3 PosicionarNoTrilho(Clipe c, float q)
        {
            ApoioDoGrind(gId, out string onde, out _, out bool deCabeca);
            var rotCorpo = Tri.Rot(YawCorpo);
            var rb = rotCorpo * c.Rot(q);
            var p = transform.position - Vector3.up * board.AlturaShape;                         // ponto do trilho
            if (c.assado)
            {
                // assada (18/10): o ponto do corrimão medido no Blender (onde o shape encosta, 0,5 mm) fica sobre o trilho; o shape
                // (inclusive o darkslide de ponta-cabeça) vem do clipe em relação ao corpo
                var org = p - rotCorpo * c.Apoio(q);
                board.transform.SetPositionAndRotation(org + rotCorpo * c.Pos(q) + rb * Vector3.up * board.AlturaOrigem, rb);
                return org;
            }
            var frenteShape = rb * Vector3.forward; float meioEixos = board.EntreEixos * 0.5f;
            const float PE_TRUCK = 0.035f, PE_TABUA = 0.058f, TABUA = 0.012f;                       // do chão das rodas: eixo do truck e baixo da tábua
            Vector3 chao;                                                                          // "chão" do shape (embaixo das rodas) no trilho
            switch (onde)
            {
                case "meio": chao = p - Vector3.up * PE_TABUA; break;
                case "tail": chao = p + frenteShape * 0.36f - Vector3.up * PE_TABUA; break;
                case "tras": chao = p + frenteShape * meioEixos - Vector3.up * PE_TRUCK; break;
                case "frente": chao = p - frenteShape * meioEixos - Vector3.up * PE_TRUCK; break;
                default: chao = p - Vector3.up * PE_TRUCK; break;
            }
            var origem = chao - rotCorpo * c.Pos(q);
            if (deCabeca)
            {
                // darkslide: a lixa no trilho, rodas para cima; o pé fica na mesma altura (espessura da tábua acima do trilho)
                var meioTabua = p + Vector3.up * (TABUA * 0.5f); var rbc = rb * Quaternion.AngleAxis(180f, Vector3.forward);
                board.transform.SetPositionAndRotation(meioTabua - rbc * Vector3.up * (board.AlturaOrigem - (PE_TABUA + TABUA * 0.5f)), rbc);
            }
            else board.transform.SetPositionAndRotation(chao + rb * Vector3.up * board.AlturaOrigem, rb);
            return origem;
        }
    }
}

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
        enum Anim { Andar, RemarEntra, Remar, RemarSai, Frear, FrearVolta, Pop, Ar, Pouso }
        class Clipe
        {
            public string nome; public int n; public Vector3[] pos; public Quaternion[] rot;
            [System.Serializable] class J { public int quadros; public float[] pos; public float[] rot; }
            public static Clipe Ler(string nome)
            {
                var c = new Clipe { nome = "pose_skate_" + nome };
                var ta = Resources.Load<TextAsset>("skate_" + nome);
                var j = ta != null ? JsonUtility.FromJson<J>(ta.text) : null;
                c.n = j != null ? j.quadros : 1; c.pos = new Vector3[c.n]; c.rot = new Quaternion[c.n];
                for (int i = 0; i < c.n; i++)
                {
                    c.pos[i] = j != null ? new Vector3(j.pos[i * 3], j.pos[i * 3 + 1], j.pos[i * 3 + 2]) : Vector3.zero;
                    c.rot[i] = j != null ? new Quaternion(j.rot[i * 4], j.rot[i * 4 + 1], j.rot[i * 4 + 2], j.rot[i * 4 + 3]) : Quaternion.identity;
                }
                return c;
            }
            public Vector3 Pos(float q) { q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Vector3.Lerp(pos[a], pos[b], q - a); }
            public Quaternion Rot(float q) { q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Quaternion.Slerp(rot[a], rot[b], q - a); }
        }
        static Clipe cAndar, cCurvaE, cCurvaD, cEntra, cRemar, cSai, cFrear, cOllie;
        Anim anim; float qFrearSaida; float tAnim, tAndar, tTrans = 99f, qAnt, dtAnim, tVoo = 0.4f, yChaoOllie; Clipe clipeAnt; bool decolou;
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
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            float fr = FrenteTeste ?? frente, ld = LadoTeste ?? lado; bool rp = CorrerTeste ?? correr;
            bool descendo = fase == Fase.Descendo;
            if (descendo) { fr = -1f; ld = 0f; }                                              // E: freia com o pé e desce parado
            bool quer = pular || PularTeste; pular = false; PularTeste = false;
            float g = j.gravidade;

            // ---- chão embaixo das 4 rodas (Skater XL): quantas tocam, plano médio
            var rotYaw = Tri.Rot(yaw);
            var pChao = transform.position - Vector3.up * board.AlturaShape;
            rodasNoChao = board.NoChao(pChao, rotYaw, out var noChao, out var rotCaimento, out var normal);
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
            if (quer && chao && !descendo && anim != Anim.Pop && anim != Anim.Ar) { Trocar(Anim.Pop, false); decolou = false; yChaoOllie = transform.position.y - board.AlturaShape; }
            if (anim == Anim.Pop && !decolou && chao && tAnim * 30f >= Q_POP)                 // pop do clipe (q3): o skate sai do chão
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
            var flags = cc.Move(desl);
            if ((flags & CollisionFlags.Sides) != 0) v *= 0.3f;
            rodas += v / board.RaioRoda * dt;

            // ---- descer: só parado de vez
            if (descendo && Mathf.Abs(v) < 0.05f && chao) { Soltar(); return; }
            dtAnim = dt; Colocar();
        }

        /// <summary>Move o jogador sem passar pelo Teleportar (que desmonta).</summary>
        void MoverJogador(Vector3 p) { bool on = cc.enabled; cc.enabled = false; transform.position = p; cc.enabled = on; }

        void Colocar()
        {
            float facing = yaw - Mathf.PI / 2f;                                              // base regular: peito para a direita (Frente(yaw-90°) = Rot(yaw)*right)
            j.facing = facing; transform.rotation = Tri.Rot(facing);
            // o shape fica embaixo dos pés (o jogador pode ter sido barrado por uma parede no Move), com o caimento do chão
            var rot = rotSolo;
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
                case Anim.Pop: c = cOllie; q = Mathf.Min(tAnim * 30f, Q_POP); break;
                case Anim.Ar: c = cOllie; q = Q_POP + Mathf.Clamp01(tAr / tVoo) * (Q_POUSO - Q_POP); break;   // voo esticado no tempo da física
                case Anim.Pouso: c = cOllie; q = Mathf.Min(Q_POUSO + tAnim * 30f, c.n - 1); break;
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
                case Anim.Pouso: if (noAr || Q_POUSO + tAnim * 30f >= cOllie.n - 1) { Trocar(Anim.Andar, false); tAndar = (cOllie.n - 1 - Q_POUSO) / 30f; } break;
            }
            Atual(out var c, out float q);
            var rotCorpo = Quaternion.FromToRotation(Vector3.up, normalSolo) * Tri.Rot(yaw);
            var centroChao = transform.position - normalSolo * board.AlturaShape;
            Vector3 origem;
            if (anim == Anim.Pop || anim == Anim.Ar || anim == Anim.Pouso)
            {
                // ollie: corpo e shape como no clipe (altura do clipe, a partir do chão da decolagem); só o avanço vem da física
                origem = new Vector3(centroChao.x, yChaoOllie, centroChao.z) - rotCorpo * c.Pos(0f);
                var rb = rotCorpo * c.Rot(q); float folga = anim == Anim.Ar ? FOLGA_VOO : 0f;   // no voo o Unity interpola quadros rápidos: 8 mm de folga sob a sola
                board.transform.SetPositionAndRotation(origem + rotCorpo * c.Pos(q) + rb * Vector3.up * (board.AlturaOrigem - folga), rb);
            }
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
    }
}

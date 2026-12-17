using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Gari da praça (30/09/2026): varre o pé das muretas que cercam a laje da praça, sem parar —
    /// mureta leste até o canto, mureta norte até a casa azul, anda com a vassoura na mão pela
    /// abertura da escada, varre a outra mureta norte até o fim e volta andando ao começo.
    /// As animações foram feitas à mão no Blender para esse lugar, no esqueleto Genies (Animacoes/Blender/varredor_genies.blend):
    /// varrer_ida (mureta à direita; duas varridas e um passo por ciclo) e andar_vassoura.
    ///
    /// 29/10/2026 (Eduardo: "a animação ta rodando num avatar do meshy e fizemos ela para o avatar genies"; "nem segurando a
    /// vassoura ele tá"): antes os clipes Humanoid tocavam no modelo Meshy invisível (o "motor") e o avatar Genies que se vê
    /// ficava no idle_peso do Personagem, com a vassoura passando sozinha ao lado (o cabo ainda saía 24,7° torto: o pivô da
    /// vassoura não segue o cabo). Agora não há Meshy nenhum: a animação do Blender vai DIRETO para os ossos do avatar Genies do
    /// morador (Resources/Varrer/pose_*.json, rotação de cada osso + quadril, pelo <see cref="PoseCalculadaGenies"/> — o mesmo
    /// caminho exato dos gestos e da escada, sem retarget Humanoid, que tirava as mãos 13 cm do lugar) e a vassoura segue,
    /// quadro a quadro, a trajetória gravada no Blender no mesmo referencial do corpo, com o cabo medido na malha.
    /// Enquanto o Genies não chega, o gari espera (vassoura guardada).
    /// </summary>
    [DefaultExecutionOrder(25000)]   // depois do PoseCalculadaGenies (20000): a vassoura vai para a pose já aplicada
    public class VarredorPraca : MonoBehaviour, IPoseVisual, IFontePose, IFontePosePernas
    {
        [System.Serializable]
        class Dados
        {
            public int quadros; public float perna, passo, comprimento_vassoura;
            public float[] cerdas, cabo, largura, pega_cima, pega_baixo;
        }

        class Clipe
        {
            public string recurso;                  // Resources (PoseCalculadaGenies)
            public int n; public float duracao, passo, comprimentoVassoura, perna;
            public Vector3[] cerR, caboR, largR;   // vassoura no referencial do corpo (x direita, y cima, z frente), m do Blender
            public float[] pegaC, pegaB;           // pegadas no cabo a partir das cerdas: mão esquerda / direita (0 = solta)
        }

        struct Trecho { public Vector3 a, b; public bool varrer; }

        // Pontos em coordenadas da Unity (Blender (x, y, z) → Unity (−x, z, −y)); faces das muretas medidas no
        // Blender: leste x = −46,0 (z −12 a −40), norte z = −40,0 (x −46 a −30 e −22 a −6). Caminho a 0,62 m da face.
        static readonly Trecho[] Rota =
        {
            new Trecho { a = new Vector3(-45.38f, 6.02f, -12.6f),  b = new Vector3(-45.38f, 6.02f, -38.9f),  varrer = true  },
            new Trecho { a = new Vector3(-45.38f, 6.02f, -39.38f), b = new Vector3(-30.5f, 6.02f, -39.38f),  varrer = true  },
            new Trecho { a = new Vector3(-30.5f, 6.02f, -39.38f),  b = new Vector3(-21.7f, 6.02f, -39.38f),  varrer = false },
            new Trecho { a = new Vector3(-21.7f, 6.02f, -39.38f),  b = new Vector3(-6.5f, 6.02f, -39.38f),   varrer = true  },
            new Trecho { a = new Vector3(-6.5f, 6.02f, -39.38f),   b = new Vector3(-45.38f, 6.02f, -12.6f),  varrer = false },
        };

        public static bool EhDaPraca(Morador m) => m != null && m.name.Contains("Gari varrendo");

        /// <summary>As duas mãos estão no cabo (gesto de conversa não pode tirar os braços da vassoura).</summary>
        public bool MaosOcupadas => isActiveAndEnabled && pose != null;

        Morador morador;
        Transform vassoura, raizVisual;
        Animator anim;            // esqueleto Genies visível do morador
        PoseCalculadaGenies pose;
        Clipe varrer, andar, atual, anterior;
        float fade = 1f;
        const float FADE = 0.3f;

        int trecho, ciclo, ciclos;
        Vector3 inicio, dir;
        float guinada, guinadaDe, tGiro;
        float escala = 1f;        // esqueleto deste morador ÷ esqueleto do Blender (pela perna)
        float tAtual;

        // vassoura no espaço do pivô, medida na malha: ponta das cerdas, eixo do cabo (cerdas→topo), largura das cerdas
        Vector3 cerdasLocal, eixoLocal = Vector3.up, largLocal = Vector3.right;
        float comprLocal = 1f, raioLocal;
        float EscalaVassoura => atual.comprimentoVassoura * escala / Mathf.Max(1e-4f, comprLocal);   // pivô → mundo
        float RaioCabo => raioLocal * EscalaVassoura;

        public void Configurar(Morador m, Transform broom, float comp)
        {
            morador = m;
            vassoura = broom;
            varrer = Carregar("pose_varrer_ida");
            andar = Carregar("pose_andar_vassoura");
            if (varrer == null || andar == null) { Debug.LogWarning("VarredorPraca: poses ausentes em Resources/Varrer"); enabled = false; return; }
            m.rotaPropria = true;
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            MedirVassoura();
            trecho = 0;
            ComecarTrecho(Rota[0].a, true);
            transform.SetPositionAndRotation(NoChao(inicio), Tri.Rot(guinada));
            // sem o avatar Genies ainda: nada de vassoura solta no ar (vai para as mãos quando o Genies chega — UsarVisual)
            vassoura.gameObject.SetActive(false);
        }

        static Clipe Carregar(string nome)
        {
            var ta = Resources.Load<TextAsset>("Varrer/" + nome);
            if (ta == null) return null;
            var d = JsonUtility.FromJson<Dados>(ta.text);
            if (d == null || d.quadros < 2 || d.cerdas == null || d.cerdas.Length < 3 * d.quadros) return null;
            var c = new Clipe
            {
                recurso = "Varrer/" + nome, n = d.quadros, duracao = (d.quadros - 1) / 30f, passo = d.passo,
                comprimentoVassoura = d.comprimento_vassoura > 0.1f ? d.comprimento_vassoura : 1.24f, perna = d.perna > 0.3f ? d.perna : 0.668f,
                cerR = new Vector3[d.quadros], caboR = new Vector3[d.quadros], largR = new Vector3[d.quadros], pegaC = d.pega_cima, pegaB = d.pega_baixo,
            };
            for (int i = 0; i < d.quadros; i++)
            {
                c.cerR[i] = new Vector3(d.cerdas[3 * i], d.cerdas[3 * i + 1], d.cerdas[3 * i + 2]);
                c.caboR[i] = new Vector3(d.cabo[3 * i], d.cabo[3 * i + 1], d.cabo[3 * i + 2]);
                c.largR[i] = new Vector3(d.largura[3 * i], d.largura[3 * i + 1], d.largura[3 * i + 2]);
            }
            return c;
        }

        /// <summary>
        /// Eixo do cabo pela malha (a vassoura do jogo tem o cabo 24,7° fora do Y do pivô — o Objetos.Normalizar só alinha a
        /// caixa). Direção principal dos vértices; o lado das cerdas é o de maior espalhamento; o eixo passa pelo meio da cabeça
        /// e pelo meio do topo; a largura é a maior abertura das cerdas.
        /// </summary>
        void MedirVassoura()
        {
            var pts = new List<Vector3>();
            foreach (var mf in vassoura.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null)
                    foreach (var v in mf.sharedMesh.vertices) pts.Add(vassoura.InverseTransformPoint(mf.transform.TransformPoint(v)));
            if (pts.Count < 8) return;
            var c = Vector3.zero; foreach (var p in pts) c += p; c /= pts.Count;
            float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
            foreach (var p in pts) { var d = p - c; xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z; yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z; }
            var e = Vector3.up;
            for (int it = 0; it < 40; it++)
                e = new Vector3(xx * e.x + xy * e.y + xz * e.z, xy * e.x + yy * e.y + yz * e.z, xz * e.x + yz * e.y + zz * e.z).normalized;
            float t0 = float.MaxValue, t1 = float.MinValue;
            foreach (var p in pts) { float t = Vector3.Dot(p - c, e); t0 = Mathf.Min(t0, t); t1 = Mathf.Max(t1, t); }
            float L = t1 - t0;
            Vector3 cb = Vector3.zero, ct = Vector3.zero; int nb = 0, nt = 0; float lb = 0f, lt = 0f;
            foreach (var p in pts)
            {
                float t = Vector3.Dot(p - c, e); var lat = (p - c) - e * t;
                if (t < t0 + L * 0.2f) { cb += p; nb++; lb = Mathf.Max(lb, lat.magnitude); }
                if (t > t1 - L * 0.2f) { ct += p; nt++; lt = Mathf.Max(lt, lat.magnitude); }
            }
            if (nb == 0 || nt == 0) return;
            cb /= nb; ct /= nt;
            if (lt > lb) { var x = cb; cb = ct; ct = x; }              // cerdas = ponta mais larga
            eixoLocal = (ct - cb).normalized;
            float s0 = float.MaxValue, s1 = float.MinValue; float melhor = 0f; var larg = Vector3.zero;
            foreach (var p in pts) { float s = Vector3.Dot(p - cb, eixoLocal); s0 = Mathf.Min(s0, s); s1 = Mathf.Max(s1, s); }
            foreach (var p in pts)
            {
                float s = Vector3.Dot(p - cb, eixoLocal);
                if (s > s0 + (s1 - s0) * 0.2f) continue;
                var lat = (p - cb) - eixoLocal * s;
                if (lat.magnitude > melhor) { melhor = lat.magnitude; larg = lat; }
            }
            cerdasLocal = cb + eixoLocal * s0;
            comprLocal = s1 - s0;
            // raio do cabo: maior distância ao eixo na metade de cima (sem as cerdas e sem a tampa da ponta)
            raioLocal = 0f;
            foreach (var p in pts)
            {
                float s = (Vector3.Dot(p - cb, eixoLocal) - s0) / Mathf.Max(1e-6f, comprLocal);
                if (s < 0.5f || s > 0.995f) continue;
                raioLocal = Mathf.Max(raioLocal, ((p - cb) - eixoLocal * Vector3.Dot(p - cb, eixoLocal)).magnitude);
            }
            largLocal = larg.sqrMagnitude > 1e-8f ? larg.normalized : Vector3.Cross(eixoLocal, Mathf.Abs(eixoLocal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        }

        /// <summary>O avatar Genies do morador ficou pronto: a animação do Blender passa a ir direto para os ossos dele.</summary>
        public void UsarVisual(Transform r)
        {
            if (r == null || varrer == null) return;
            Animator a = null;
            foreach (var x in r.GetComponentsInChildren<Animator>(true))
                if (x.avatar != null && x.avatar.isValid && x.avatar.isHuman) { a = x; break; }
            if (a == null) { Debug.LogWarning("VarredorPraca: avatar Genies sem esqueleto humano"); return; }
            raizVisual = r; anim = a;
            maoE = a.GetBoneTransform(HumanBodyBones.LeftHand); maoD = a.GetBoneTransform(HumanBodyBones.RightHand);
            furoE = furoD = default; quadrosComPose = 0;
            var p = GetComponent<Personagem>();
            if (p != null) p.Pausar();      // o Personagem tocava idle_peso/andar neste mesmo esqueleto
            // escala: perna (coxa + canela) deste avatar ÷ a do Genies do Blender
            var coxa = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var joelho = a.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var pe = a.GetBoneTransform(HumanBodyBones.LeftFoot);
            float perna = coxa != null && joelho != null && pe != null ? Vector3.Distance(coxa.position, joelho.position) + Vector3.Distance(joelho.position, pe.position) : 0f;
            escala = perna > 0.3f ? perna / varrer.perna : 1f;
            pose = r.GetComponent<PoseCalculadaGenies>();
            if (pose == null) pose = r.gameObject.AddComponent<PoseCalculadaGenies>();
            pose.enabled = true;
            pose.Configurar(this, r);
            ComecarTrecho(inicio, true);
            vassoura.gameObject.SetActive(true);
            Debug.Log($"VarredorPraca: animação do Blender direto no Genies {a.name} (avatar {a.avatar.name}); perna {perna:F3} m, escala {escala:F3}");
        }

        void OnEnable()
        {
            // a reação a golpe (ReacaoNpc) usa o mesmo PoseCalculadaGenies e me desliga enquanto dura: na volta, a pose é minha de novo
            if (pose != null && raizVisual != null) { pose.enabled = true; pose.Configurar(this, raizVisual); }
        }

        void Trocar(Clipe c)
        {
            if (atual == c) return;
            anterior = atual;
            atual = c;
            fade = anterior == null ? 1f : 0f;   // o anterior fica no quadro 0 (= último sem o avanço: casa com a raiz nova)
        }

        void ComecarTrecho(Vector3 de, bool primeiro)
        {
            var t = Rota[trecho];
            inicio = de;
            var d = t.b - de; d.y = 0f;
            float len = d.magnitude;
            dir = len > 1e-3f ? d / len : transform.forward;
            var c = t.varrer ? varrer : andar;
            ciclos = Mathf.Max(1, t.varrer ? Mathf.FloorToInt(len / (c.passo * escala)) : Mathf.RoundToInt(len / (c.passo * escala)));
            ciclo = 0;
            guinadaDe = primeiro ? Tri.YawDe(dir) : Tri.YawDe(transform.forward);
            guinada = Tri.YawDe(dir);
            tGiro = primeiro ? 1f : 0f;
            Trocar(c);
        }

        Vector3 NoChao(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                p.y = h.point.y;
            return p;
        }

        void Update()
        {
            if (pose == null || atual == null) return;
            float dt = Time.deltaTime;
            float t = tAtual + dt;
            if (t >= atual.duracao)
            {
                t -= atual.duracao;
                ciclo++;
                if (ciclo >= ciclos)
                {
                    // próximo trecho começa onde o corpo está
                    var corpo = inicio + dir * (atual.passo * escala * ciclo);
                    trecho = (trecho + 1) % Rota.Length;
                    ComecarTrecho(corpo, false);
                    t = 0f;
                }
            }
            tAtual = t;
            fade = Mathf.Min(1f, fade + dt / FADE);
            if (fade >= 1f) anterior = null;
            // raiz: início do trecho + ciclos completos (o avanço dentro do ciclo está no quadril do Blender)
            tGiro = Mathf.Min(1f, tGiro + dt / 1.2f);
            float g = Mathf.LerpAngle(guinadaDe * Mathf.Rad2Deg, guinada * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 1f, tGiro)) * Mathf.Deg2Rad;
            var pos = NoChao(inicio + dir * (atual.passo * escala * ciclo));
            transform.SetPositionAndRotation(pos, Tri.Rot(g));
        }

        // ------------------------------------------------ IFontePose: a pose do Blender neste quadro (com a troca suave entre os dois)
        bool Trocando => anterior != null && fade < 1f;
        public bool PoseAtiva => pose != null && atual != null && isActiveAndEnabled;
        public string PoseClipe => Trocando ? anterior.recurso : atual.recurso;
        public float PosePeso => 1f;
        public float PoseQuadro => Trocando ? 0f : tAtual * 30f;
        public Vector3 PoseOrigem => transform.position;
        public Quaternion PoseRot => transform.rotation;
        public string PoseClipe2 => Trocando ? atual.recurso : null;
        public float PoseMistura => Trocando ? fade : 0f;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => Trocando;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => tAtual * 30f;
        public Vector3 PoseOrigem2 => transform.position;
        public Quaternion PoseRot2 => transform.rotation;
        public float PoseEscala => escala;
        public float PosePesoPernas => 1f;

        static void Amostrar(Clipe c, float t, out Vector3 cer, out Vector3 cab, out Vector3 lar, out float pc)
        {
            float f = Mathf.Clamp(t * 30f, 0f, c.n - 1.001f); int i = (int)f; float k = f - i;
            cer = Vector3.Lerp(c.cerR[i], c.cerR[i + 1], k);
            cab = Vector3.Slerp(c.caboR[i], c.caboR[i + 1], k);
            lar = Vector3.Slerp(c.largR[i], c.largR[i + 1], k);
            pc = c.pegaC != null && c.pegaC.Length > i + 1 ? Mathf.Lerp(c.pegaC[i], c.pegaC[i + 1], k) : 0f;
        }

        // vassoura na trajetória do Blender, no mesmo referencial e escala da pose já aplicada neste quadro, com o cabo passando
        // pelo furo de cada punho fechado (medido uma vez na malha deste avatar)
        void LateUpdate()
        {
            if (pose == null || atual == null) return;
            Amostrar(atual, tAtual, out var cer, out var cab, out var lar, out var pc);
            if (Trocando)
            {
                Amostrar(anterior, 0f, out var cer0, out var cab0, out var lar0, out var pc0);
                cer = Vector3.Lerp(cer0, cer, fade); cab = Vector3.Slerp(cab0, cab, fade); lar = Vector3.Slerp(lar0, lar, fade);
                pc = Mathf.Min(pc, pc0);
            }
            var r = transform;
            Vector3 L(Vector3 v) => r.right * v.x + r.up * v.y + r.forward * v.z;
            var cerdas = r.position + L(cer) * escala;
            var eixo = L(cab).normalized;
            var larg = L(lar); larg = (larg - eixo * Vector3.Dot(larg, eixo)).normalized;
            bool comE = pc > 0.01f;
            // mede o punho só com a pose do Blender já nos ossos (o PoseCalculadaGenies entra alguns quadros depois de criado)
            if (quadrosComPose < 5) quadrosComPose++;
            else
            {
                if (!furoD.ok && !furoD.tentou) Calibrar(ref furoD, maoD, "Right", cerdas, eixo);
                if (comE && !Trocando && !furoE.ok && !furoE.tentou) Calibrar(ref furoE, maoE, "Left", cerdas, eixo);
            }
            if (furoD.ok)
            {
                // a mão direita leva o cabo pelo furo do punho; com a esquerda no cabo, o eixo passa pelos dois furos
                var gD = maoD.TransformPoint(furoD.local);
                if (comE && furoE.ok)
                {
                    var gE = maoE.TransformPoint(furoE.local);
                    var novo = gE - gD;
                    if (novo.magnitude > 0.1f && Vector3.Dot(novo, eixo) > 0f)
                    {
                        novo.Normalize();
                        larg = Quaternion.FromToRotation(eixo, novo) * larg; eixo = novo;
                        larg = (larg - eixo * Vector3.Dot(larg, eixo)).normalized;
                    }
                }
                cerdas = gD - eixo * Vector3.Dot(gD - cerdas, eixo);
            }
            Posicionar(cerdas, eixo, larg);
            // dedos fechados em volta do cabo: abrem só o necessário para encostar na superfície, sem entrar nele
            if (furoD.ok) Envolver(furoD, false, cerdas, eixo);
            if (comE && furoE.ok) Envolver(furoE, true, cerdas, eixo);
        }

        static readonly HumanBodyBones[,] DedosE =
        {
            { HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal },
            { HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal },
            { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal },
            { HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal },
            { HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal },
        };
        static readonly HumanBodyBones[,] DedosD =
        {
            { HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal },
            { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal },
            { HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal },
            { HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal },
            { HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal },
        };
        Dictionary<string, Quaternion> repousoLocal;
        readonly Quaternion[] dedoPose = new Quaternion[3];
        readonly Transform[] dedoOsso = new Transform[3];

        /// <summary>
        /// Cada dedo (3 falanges, como cápsulas com a grossura medida na malha) sai da curvatura do Blender em direção ao repouso
        /// só até não entrar no cabo — 8 passos de bisseção. Os dedos que já estão fora do cabo ficam como no Blender.
        /// </summary>
        void Envolver(Furo f, bool esquerda, Vector3 cerdas, Vector3 eixo)
        {
            if (anim == null) return;
            if (repousoLocal == null)
            {
                repousoLocal = new Dictionary<string, Quaternion>();
                foreach (var b in anim.avatar.humanDescription.skeleton) repousoLocal[b.name] = b.rotation;
            }
            float R = RaioCabo;
            var ossos = esquerda ? DedosE : DedosD;
            for (int d = 0; d < 5; d++)
            {
                bool ok = true;
                for (int k = 0; k < 3; k++) { dedoOsso[k] = anim.GetBoneTransform(ossos[d, k]); if (dedoOsso[k] == null) ok = false; }
                if (!ok) continue;
                float rf = f.dedo != null && f.dedo[d] > 0f ? f.dedo[d] : 0.008f * escala;
                if (Folga(cerdas, eixo, R + rf) >= 0f) continue;               // não encosta no cabo: fica como no Blender
                for (int k = 0; k < 3; k++) dedoPose[k] = dedoOsso[k].localRotation;
                float a = 0f, b = 1f;
                for (int it = 0; it < 8; it++)
                {
                    float u = (a + b) * 0.5f; Abrir(u);
                    if (Folga(cerdas, eixo, R + rf) >= 0f) b = u; else a = u;
                }
                Abrir(b);
            }
        }

        void Abrir(float u)
        {
            for (int k = 0; k < 3; k++)
                dedoOsso[k].localRotation = repousoLocal.TryGetValue(dedoOsso[k].name, out var r) ? Quaternion.Slerp(dedoPose[k], r, u) : dedoPose[k];
        }

        /// <summary>Menor distância do dedo atual (juntas + ponta) ao eixo do cabo, menos o raio pedido (negativo = dentro).</summary>
        float Folga(Vector3 cerdas, Vector3 eixo, float raio)
        {
            var p0 = dedoOsso[0].position; var p1 = dedoOsso[1].position; var p2 = dedoOsso[2].position;
            var p3 = p2 + (p2 - p1) * 0.85f;
            float m = float.MaxValue;
            void Seg(Vector3 a, Vector3 b) { for (int s = 0; s <= 4; s++) { var p = Vector3.Lerp(a, b, s / 4f) - cerdas; m = Mathf.Min(m, (p - eixo * Vector3.Dot(p, eixo)).magnitude); } }
            Seg(p0, p1); Seg(p1, p2); Seg(p2, p3);
            return m - raio;
        }

        struct Furo { public bool ok, tentou; public Vector3 local; public float raio; public float[] dedo; }
        Furo furoE, furoD;
        int quadrosComPose;
        Transform maoE, maoD;

        /// <summary>
        /// Furo do punho fechado, uma vez por mão, na pose do Blender: na fatia da mão em volta do cabo (±3,5 cm da base do dedo
        /// médio, ao longo do cabo), o ponto mais longe de toda a malha da mão e cercado por ela (palma e dedos em volta, ≥ 10 de
        /// 12 setores). Guardado no espaço do osso da mão: o cabo passa ali em todos os quadros.
        /// </summary>
        void Calibrar(ref Furo f, Transform mao, string lado, Vector3 cerdas, Vector3 eixo)
        {
            f.tentou = true;
            if (mao == null || raizVisual == null || anim == null) return;
            var medio = anim.GetBoneTransform(lado == "Left" ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            if (medio == null) return;
            float tc = Vector3.Dot(medio.position - cerdas, eixo);
            var e1 = Vector3.Cross(eixo, Mathf.Abs(Vector3.Dot(eixo, Vector3.up)) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var e2 = Vector3.Cross(eixo, e1);
            var pts = new List<Vector2>(); var palma = new List<Vector2>();
            // grossura de cada dedo (polegar, indicador, médio, anelar, mínimo): distância mediana da pele à 1ª falange
            string[] nomes = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
            var raios = new List<float>[5]; for (int k = 0; k < 5; k++) raios[k] = new List<float>();
            var ossosDedo = lado == "Left" ? DedosE : DedosD;
            var malha = new Mesh();
            foreach (var smr in raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null || !smr.enabled) continue;
                var ossos = smr.bones; var bw = smr.sharedMesh.boneWeights; if (bw.Length == 0) continue;
                bool temMao = false; foreach (var b in ossos) if (b != null && b.name.StartsWith(lado + "Hand")) { temMao = true; break; }
                if (!temMao) continue;
                smr.BakeMesh(malha, true);
                var vs = malha.vertices; var m = smr.transform.localToWorldMatrix;   // BakeMesh(useScale) devolve no espaço do próprio SMR, com a escala dele
                float P(int bi, float w) => bi >= 0 && bi < ossos.Length && ossos[bi] != null && ossos[bi].name.StartsWith(lado + "Hand") ? w : 0f;
                for (int i = 0; i < vs.Length && i < bw.Length; i++)
                {
                    var w = bw[i];
                    if (P(w.boneIndex0, w.weight0) + P(w.boneIndex1, w.weight1) + P(w.boneIndex2, w.weight2) + P(w.boneIndex3, w.weight3) < 0.3f) continue;
                    var pw = m.MultiplyPoint3x4(vs[i]);
                    var d = pw - cerdas; float t = Vector3.Dot(d, eixo);
                    // osso dominante do vértice
                    int bi = w.boneIndex0; float wm = w.weight0;
                    if (w.weight1 > wm) { bi = w.boneIndex1; wm = w.weight1; } if (w.weight2 > wm) { bi = w.boneIndex2; wm = w.weight2; } if (w.weight3 > wm) { bi = w.boneIndex3; }
                    var dono = bi >= 0 && bi < ossos.Length && ossos[bi] != null ? ossos[bi].name.Replace("Bind", "") : "";
                    for (int k = 0; k < 5; k++)
                        if (dono == lado + "Hand" + nomes[k] + "1")
                        {
                            var a0 = anim.GetBoneTransform(ossosDedo[k, 0]); var a1 = anim.GetBoneTransform(ossosDedo[k, 1]);
                            if (a0 != null && a1 != null)
                            {
                                var sg = a1.position - a0.position; float u = Mathf.Clamp01(Vector3.Dot(pw - a0.position, sg) / Mathf.Max(1e-8f, sg.sqrMagnitude));
                                raios[k].Add((pw - (a0.position + sg * u)).magnitude);
                            }
                        }
                    if (Mathf.Abs(t - tc) > 0.035f) continue;
                    var q2 = new Vector2(Vector3.Dot(d, e1), Vector3.Dot(d, e2));
                    pts.Add(q2);
                    if (dono == lado + "Hand") palma.Add(q2);
                }
            }
            Destroy(malha);
            if (pts.Count < 30) return;
            float melhor = -1f; var centro = Vector2.zero; const float PASSO = 0.0015f, ALC = 0.05f;
            for (float x = -ALC; x <= ALC; x += PASSO)
                for (float y = -ALC; y <= ALC; y += PASSO)
                {
                    var q = new Vector2(x, y); float d2 = float.MaxValue;
                    foreach (var p in pts) { float dd = (p - q).sqrMagnitude; if (dd < d2) d2 = dd; }
                    float dmin = Mathf.Sqrt(d2);
                    if (dmin <= melhor) continue;
                    float lim = (dmin + 0.03f) * (dmin + 0.03f); int setores = 0;
                    foreach (var p in pts) { var v = p - q; if (v.sqrMagnitude > lim) continue; setores |= 1 << Mathf.Clamp((int)((Mathf.Atan2(v.y, v.x) + Mathf.PI) / (Mathf.PI / 6f)), 0, 11); }
                    int n = 0; for (int k = 0; k < 12; k++) if ((setores & (1 << k)) != 0) n++;
                    if (n < 10) continue;
                    melhor = dmin; centro = q;
                }
            if (melhor <= 0f) { Debug.LogWarning($"VarredorPraca: furo do punho {lado} não achado"); return; }
            // o cabo encosta na palma (1 mm de folga) e se afasta dela o necessário: quem abre são os dedos (Envolver)
            float R = RaioCabo, dp = float.MaxValue; var pp = centro;
            foreach (var p in palma) { float dd = (p - centro).magnitude; if (dd < dp) { dp = dd; pp = p; } }
            var centroFuro = centro;
            if (dp < R + 0.001f && dp > 1e-5f) centro += (centro - pp).normalized * (R + 0.001f - dp);
            var mundo = cerdas + eixo * tc + e1 * centro.x + e2 * centro.y;
            f.local = mao.InverseTransformPoint(mundo); f.raio = melhor; f.ok = true;
            f.dedo = new float[5];
            for (int k = 0; k < 5; k++) { if (raios[k].Count == 0) continue; raios[k].Sort(); f.dedo[k] = raios[k][raios[k].Count / 2]; }
            Debug.Log($"VarredorPraca: punho {lado}: furo raio {melhor * 1000f:F1} mm a {centroFuro.magnitude * 1000f:F1} mm do eixo do Blender; palma a {dp * 1000f:F1} mm → cabo (raio {R * 1000f:F1} mm) afastado {(centro - centroFuro).magnitude * 1000f:F1} mm; dedos {string.Join("/", System.Array.ConvertAll(f.dedo, x => (x * 1000f).ToString("F1")))} mm");
        }

        /// <summary>Ponta das cerdas em <paramref name="cerdas"/>, cabo em <paramref name="eixo"/>, comprimento do Blender na escala do morador.</summary>
        void Posicionar(Vector3 cerdas, Vector3 eixo, Vector3 larg)
        {
            if (larg.sqrMagnitude < 1e-6f) return;
            var lLoc = (largLocal - eixoLocal * Vector3.Dot(largLocal, eixoLocal)).normalized;
            var rot = Quaternion.LookRotation(eixo, larg) * Quaternion.Inverse(Quaternion.LookRotation(eixoLocal, lLoc));
            float escMundo = atual.comprimentoVassoura * escala / Mathf.Max(1e-4f, comprLocal);
            var pai = vassoura.parent; float escPai = pai != null ? pai.lossyScale.x : 1f;
            vassoura.localScale = Vector3.one * (escMundo / Mathf.Max(1e-6f, escPai));
            vassoura.SetPositionAndRotation(cerdas - rot * (cerdasLocal * escMundo), rot);
        }
    }
}

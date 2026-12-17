using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json.Linq;

namespace PipaVerse
{
    /// <summary>
    /// Planar com a pipa (aprovado no Blender em 05/10/2026, pipa_genies.blend): no salto duplo, ou caindo de alto, o
    /// jogador tira a pipa "do nada" (pegar_pipa_APROVADA → pose_pegar_pipa, 31 q), desce planando pendurado na vareta
    /// (planar_APROVADA → pose_planar, 61 q: quadro 0 = curva para a direita, 15 = reto, 30 = curva para a esquerda) e, ao
    /// tocar o chão, sai correndo na hora (03/11/2026, Eduardo: "bateu no chão, sai correndo; sem animação de guardar"):
    /// a pipa some, a pose do planador se mistura na locomoção (0,15 s) e o corpo segue com parte da velocidade.
    /// Teclas (09/10): A/D fazem a curva (a curva escolhe o quadro do planar); W inclina o bico para cima e desce devagar,
    /// S inclina para baixo e desce bem rápido; sem tecla segue reto no planar normal. A pipa do planador (seda moldada pelas mãos,
    /// escala 1,3) vem de Resources/pipa_planador.json com a posição dela em cada quadro dos três clipes.
    /// </summary>
    public class Planador : MonoBehaviour, IAjusteDepoisDaPose
    {
        const string PEGAR = "pose_pegar_pipa", PLANAR = "pose_planar";
        /// <summary>Pegar: a pipa aparece quando as mãos chegam na vareta (Eduardo: "ele vai tirar a pipa do nada").</summary>
        const int Q_APARECE = 6;
        /// <summary>09/12/2026 (Eduardo: "quando eu fique apertado espaço pra começar a planar demore menos que 1s pra abrir a pipa e
        /// começar a planar"): quadros por segundo da animação de pegar a pipa (31 quadros). Era 30 (1,0 s: pulando do chão a pessoa
        /// pousava antes de a pipa abrir); a 62 dura 0,5 s. Medido no Play com tecla real: o planador ativa ~0,32 s depois do aperto
        /// (PuloDuplo.esperaPlanador 0,25 s + quadros), pipa aberta e planando ~0,85 s depois do aperto.</summary>
        public float fpsPegar = 62f;
        /// <summary>Velocidade para a frente, descida e curva máxima planando.</summary>
        public float velFrente = 7f, afunda = 2.2f, giroMax = 90f;
        /// <summary>
        /// Inclinação (Eduardo, 09/10): W levanta o bico e desce planando devagar; S abaixa o bico e desce bem rápido.
        /// Valores de quando a inclinação está cheia (W ou S até o fim); sem tecla fica no planar normal acima.
        /// </summary>
        public float afundaCima = 0.6f, frenteCima = 5f, angCima = 15f;
        public float afundaBaixo = 11f, frenteBaixo = 12f, angBaixo = 32f;
        /// <summary>
        /// 03/11/2026 (Eduardo: "bateu no chão → sai correndo direto, sem animação de guardar"): fração da velocidade horizontal do
        /// planador que o corpo leva para o chão ao pousar (1 = toda, 0 = para). A locomoção freia/acelera a partir dela.
        /// </summary>
        public float fracaoVelPouso = 0.75f;
        /// <summary>O Jogo põe as teclas a cada quadro: frente = W(+1)/S(−1), lado = D(+1)/A(−1).</summary>
        [System.NonSerialized] public float frente, lado;
        /// <summary>Caindo mais rápido que isto com o chão a mais de ALTURA_QUEDA começa sozinho; o salto duplo pede ALTURA_DUPLO.</summary>
        const float QUEDA_VY = -3f, ALTURA_QUEDA = 4f, ALTURA_DUPLO = 0.5f, IMPULSO_DUPLO = 6.5f;   // o pulo normal sobe ~1 m; o 2º pulo impulsiona igual ao 1º
        /// <summary>O Jogo liga quando pode: pipa liberada (Digo), sem pipa no ar e fora de loja.</summary>
        public bool podePlanar;
        public Color corVela = Color.white;
        /// <summary>18/10/2026: material da vela da pipa equipada (papel, plástico ou tecido).</summary>
        public MaterialPipa materialVela = MaterialPipa.Papel;
        /// <summary>17/10/2026: cores da rabiola da pipa equipada e o vento (a rabiola nova pendurada na ponta de baixo).</summary>
        [System.NonSerialized] public Color corRabiolaA = new Color(0.9f, 0.22f, 0.27f), corRabiolaB = new Color(0.96f, 0.95f, 0.92f);
        [System.NonSerialized] public Vento vento;

        enum Estado { Nada, Pegando, Planando }
        Estado estado;
        Jogador j; CharacterController cc;
        float t, yaw, vF, vy, curva, qPlanar = 15f;
        /// <summary>−1 (bico para baixo) .. +1 (bico para cima), suavizada.</summary>
        float incl;
        public bool Ativo => estado != Estado.Nada;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); }

        /// <summary>09/12/2026: regra do Espaço no ar (2º toque = pulo duplo; 2º toque segurado = planador). O Jogador zera no chão.</summary>
        public readonly PuloDuplo puloDuplo = new PuloDuplo();
        /// <summary>Impulso para cima do pulo duplo (m/s): o mesmo do 1º pulo.</summary>
        public float ImpulsoPuloDuplo => IMPULSO_DUPLO;

        /// <summary>
        /// Chamado pelo Jogador a cada passo no ar. 09/12/2026 (Eduardo): o 2º toque do Espaço no ar devolve
        /// <paramref name="puloDuploAgora"/> = true (o Jogador dá o impulso; o planador NÃO abre); com o Espaço desse toque segurado
        /// <see cref="PuloDuplo.esperaPlanador"/> s, começa a planar. Caindo de alto o planador continua abrindo sozinho (como antes).
        /// </summary>
        public bool TentarComecar(Intencao intent, Vector3 velH, float vSpeed, float dt, out bool puloDuploAgora)
        {
            puloDuploAgora = false;
            // fora dos lugares do planador (pipa não liberada, loja) não há pulo duplo também: lá o Espaço no ar não fazia nada
            if (Ativo || !podePlanar || j == null || j.Escalando) { puloDuplo.Cancelar(); return false; }
            // 28/11/2026 (BUG1 b18, "falar com o Digo joga o personagem para fora do mapa planando"): a tecla que abre/avança/fecha a
            // fala também é o pulo; com o jogador fora do chão naquele instante, ela virava o salto duplo do planador (impulso 6,5 m/s).
            // Durante a fala e 0,6 s depois dela nem o pulo duplo nem o planador começam.
            if (Time.time - PipaVerse.Demo.Dialogo.UltimaFala < 0.6f) { puloDuplo.Cancelar(); return false; }
            bool podeAbrir = PoseCalculadaGenies.Quadros(PLANAR) >= 2;
            float h = AlturaDoChao();
            var acao = puloDuplo.PassoNoAr(intent.jump, intent.pularSegurando, h > ALTURA_DUPLO, podeAbrir, dt);
            if (acao == PuloDuplo.Acao.PuloDuplo) { puloDuploAgora = true; return false; }
            bool segurou = acao == PuloDuplo.Acao.Planador;
            bool queda = podeAbrir && vSpeed < QUEDA_VY && h > ALTURA_QUEDA;
            if (!segurou && !queda) return false;
            puloDuplo.Cancelar();
            yaw = velH.sqrMagnitude > 0.25f ? Tri.YawDe(velH) : j.facing;
            vF = new Vector2(velH.x, velH.z).magnitude;
            vy = vSpeed;   // 09/12/2026: o impulso já veio do pulo duplo; o planador segue com a subida/descida que o corpo tem
            curva = 0f; incl = 0f; t = 0f; estado = Estado.Pegando;
            maosProntas = false; ajPos = Vector3.zero; ajRot = Quaternion.identity;    // o avatar pode ter trocado de roupa/malha
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 0f;
            Pose(PEGAR, 0f);
            return true;
        }

        /// <summary>Ponto do último toque por baixo (CharacterController): para saber de que lado fica a beirada.</summary>
        Vector3? toqueBaixo;
        void OnControllerColliderHit(ControllerColliderHit h) { if (Ativo && h.normal.y > 0.3f) toqueBaixo = h.point; }

        /// <summary>Há chão de verdade embaixo do CENTRO do corpo (até 0,4 m abaixo dos pés)? Uma beirada só na borda da cápsula não conta.</summary>
        bool ChaoEmbaixoDoCorpo()
        {
            int mascara = ~(1 << Tri.CamadaJogador | 1 << Tri.CamadaPipa);
            return Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, 0.9f, mascara, QueryTriggerInteraction.Ignore);
        }

        float AlturaDoChao()
        {
            var o = transform.position + Vector3.up * 0.2f;
            int mascara = ~(1 << Tri.CamadaJogador | 1 << Tri.CamadaPipa);
            return Physics.Raycast(o, Vector3.down, out var hit, 200f, mascara, QueryTriggerInteraction.Ignore) ? hit.distance - 0.2f : 200f;
        }

        void Update()
        {
            if (!Ativo) { MostrarPipa(false); return; }
            // tempo real: a animação dura o mesmo com qualquer taxa de quadros (só um teto contra travadas)
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            t += dt;
            var gravidade = j.gravidade;
            int nPeg = PoseCalculadaGenies.Quadros(PEGAR);
            float qPeg = Mathf.Min(t * fpsPegar, nPeg - 1);
            bool aberta = estado == Estado.Planando || qPeg >= 15f;                 // a pipa já está acima da cabeça
            // inclinação (09/10): W levanta o bico, S abaixa; leva ~0,5 s para inclinar toda e volta sozinha ao soltar
            incl = Mathf.MoveTowards(incl, estado == Estado.Planando ? Mathf.Clamp(frente, -1f, 1f) : 0f, 2f * dt);
            float alvoVy = incl >= 0f ? Mathf.Lerp(-afunda, -afundaCima, incl) : Mathf.Lerp(-afunda, -afundaBaixo, -incl);
            float alvoVF = incl >= 0f ? Mathf.Lerp(velFrente, frenteCima, incl) : Mathf.Lerp(velFrente, frenteBaixo, -incl);
            // descida: queda livre até a pipa abrir, depois freia até a descida do planador (mergulhando acelera mais rápido)
            vy = aberta ? Mathf.MoveTowards(vy, alvoVy, (alvoVy < vy ? 6f + 8f * Mathf.Max(0f, -incl) : 9f) * dt) : vy - gravidade * dt;
            if (aberta) vF = Mathf.MoveTowards(vF, alvoVF, (incl < 0f ? 6f : 3f) * dt);
            // direção pelas teclas: A/D fazem a curva (W/S agora inclinam a pipa); sem tecla segue reto
            float giro = estado == Estado.Planando ? -Mathf.Clamp(lado, -1f, 1f) * giroMax : 0f;   // °/s, + = esquerda (yaw do Three)
            yaw += giro * Mathf.Deg2Rad * dt;
            curva = Mathf.MoveTowards(curva, -giro / giroMax, 3f * dt);         // + = direita (quadro 0)
            var flags = cc.Move((Tri.Frente(yaw) * vF + Vector3.up * vy) * dt);
            if ((flags & CollisionFlags.Sides) != 0) vF *= 0.5f;
            if ((flags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
            j.facing = yaw; transform.rotation = Tri.Rot(yaw);
            if (estado == Estado.Pegando)
            {
                j.PesoCena = Mathf.Clamp01(t / 0.15f);
                Pose(PEGAR, qPeg);
                if (qPeg >= nPeg - 1) { estado = Estado.Planando; qPlanar = 15f; }
            }
            else
            {
                qPlanar = 15f - 15f * Mathf.Clamp(curva, -1f, 1f);
                j.PesoCena = 1f;
                Pose(PLANAR, qPlanar);
            }
            bool encostouEmbaixo = cc.isGrounded || (flags & CollisionFlags.Below) != 0;
            if (encostouEmbaixo && !ChaoEmbaixoDoCorpo())
            {
                // beirada estreita (peitoril de janela, quina, marquise) só na borda da cápsula: não é pouso.
                // escorrega para fora dela e continua planando (antes ficava "em pé" grudado na fachada)
                var fora = transform.position - (toqueBaixo ?? transform.position); fora.y = 0f;
                if (fora.sqrMagnitude < 1e-6f) fora = -Tri.Frente(yaw);
                cc.Move(fora.normalized * 0.12f + Vector3.down * 0.05f);
                encostouEmbaixo = false;
            }
            toqueBaixo = null;
            if (encostouEmbaixo)
            {
                // 03/11/2026 (Eduardo: "bateu no chão → sai correndo direto, sem animação de guardar"): pousa na hora. A pipa
                // some, a pose do planador sai em 0,15 s por cima da locomoção (FimPoseCena) e o corpo segue com
                // fracaoVelPouso da velocidade horizontal (ContinuarNado só grava a velocidade horizontal do Jogador)
                var vPouso = Tri.Frente(yaw) * (vF * Mathf.Clamp01(fracaoVelPouso));
                Fim();
                j.ContinuarNado(vPouso);
            }
        }

        void Pose(string clipe, float q)
        {
            var rot = Quaternion.LookRotation(Tri.Frente(yaw), Vector3.up);
            var origem = transform.position;
            Inclinar(clipe, q, ref origem, ref rot);
            j.PoseCena(clipe, q, origem, rot);
            PipaNoQuadro(clipe, q, origem, rot);
        }

        /// <summary>
        /// Inclina corpo e pipa juntos em volta da vareta (onde as mãos seguram): bico para cima joga os pés à frente,
        /// bico para baixo joga os pés para trás, como um piloto de asa-delta. Só muda o desenho; a cápsula fica igual.
        /// 03/11/2026: o pivô é o meio das PALMAS medido no próprio quadro (PivoDasMaos); antes era o centro da pipa do json, e
        /// inclinando o corpo girava em volta de um ponto acima das mãos.
        /// </summary>
        void Inclinar(string clipe, float q, ref Vector3 origem, ref Quaternion rot)
        {
            if (Mathf.Abs(incl) < 0.001f) return;
            var d = Carregar();
            if (d == null || !d.clipes.TryGetValue(clipe, out var c)) return;
            int i = Mathf.Clamp(Mathf.RoundToInt(q), 0, c.Length / 9 - 1);
            var pivo = origem + rot * PivoDasMaos(clipe, i, new Vector3(c[9 * i], c[9 * i + 1], c[9 * i + 2]));
            float ang = incl >= 0f ? incl * angCima : incl * angBaixo;        // + = bico para cima
            var giro = Quaternion.AngleAxis(-ang, rot * Vector3.right);
            origem = pivo + giro * (origem - pivo);
            rot = giro * rot;
        }

        /// <summary>Termina: volta ao controle normal, no chão.</summary>
        public void Fim()
        {
            if (!Ativo) return;
            estado = Estado.Nada;
            j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
            MostrarPipa(false);
        }

        // ------------------------------------------------------------------ pipa do planador
        static Dados dados;
        class Dados
        {
            public Vector3[] verts; public int[] triSeda, triVareta, sedaIdx; public float[][] formaY;
            public Dictionary<string, float[]> clipes = new Dictionary<string, float[]>();
        }
        Transform pipa; Mesh malha; Vector3[] vAtual; int formaAtual = -9;
        MeshRenderer mrPipa; Color corAplicada; MaterialPipa matAplicado; Rabiola rabiola; Color rabA, rabB;

        static Dados Carregar()
        {
            if (dados != null) return dados;
            var ta = Resources.Load<TextAsset>("pipa_planador");
            if (ta == null) { Debug.LogError("[Planador] Resources/pipa_planador.json ausente"); return null; }
            var o = JObject.Parse(ta.text);
            var d = new Dados();
            var v = o["verts"].ToObject<float[]>();
            d.verts = new Vector3[v.Length / 3];
            for (int i = 0; i < d.verts.Length; i++) d.verts[i] = new Vector3(v[3 * i], v[3 * i + 1], v[3 * i + 2]);
            d.triSeda = o["tri_seda"].ToObject<int[]>(); d.triVareta = o["tri_vareta"].ToObject<int[]>();
            d.sedaIdx = o["seda_idx"].ToObject<int[]>(); d.formaY = o["forma_y"].ToObject<float[][]>();
            foreach (var kv in (JObject)o["clipes"])
            {
                var linhas = kv.Value.ToObject<float[][]>();
                var plano = new float[linhas.Length * 9];
                for (int i = 0; i < linhas.Length; i++) for (int k = 0; k < 9; k++) plano[9 * i + k] = linhas[i][k];
                d.clipes[kv.Key] = plano;
            }
            return dados = d;
        }

        void Construir()
        {
            var d = Carregar();
            if (d == null) return;
            var go = new GameObject("PipaPlanador");
            go.layer = Tri.CamadaPipa;
            malha = new Mesh { name = "pipa_planador" };
            vAtual = (Vector3[])d.verts.Clone();
            malha.vertices = vAtual;
            malha.subMeshCount = 2;
            malha.SetTriangles(d.triSeda, 0); malha.SetTriangles(d.triVareta, 1);
            malha.uv = UVs(d);
            malha.RecalculateNormals(); malha.RecalculateTangents(); malha.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            // 17/10/2026 (Eduardo): só a textura muda — em cima o papel de seda da pipa realista na cor da pipa equipada,
            // embaixo as varetas com a textura de bambu
            mrPipa = go.AddComponent<MeshRenderer>();
            corAplicada = corVela; matAplicado = materialVela;
            mrPipa.sharedMaterials = new[] { PipaRealista.Vela(materialVela, corVela), PipaRealista.Vareta };
            pipa = go.transform;
            formaAtual = 0;
        }

        // pontas da pipa do planador (plano XZ, escala 1,3): bico z = −0,715, cruzamento −0,104, base 0,585, lados x = ±0,546
        const float Z_BICO = -0.715f, Z_CRUZ = -0.104f, Z_BASE = 0.585f, X_LADO = 0.546f;

        /// <summary>
        /// UV da textura da pipa realista (u = (x+0,27)/0,54, v = altura/0,64 no modelo de 62 cm) com o cruzamento das varetas
        /// no mesmo lugar da textura (a sombra das varetas no papel cai em cima delas); nas varetas, ao longo do comprimento.
        /// </summary>
        static Vector2[] UVs(Dados d)
        {
            var uv = new Vector2[d.verts.Length];
            var ehVareta = new bool[d.verts.Length];
            foreach (var i in d.triVareta) ehVareta[i] = true;
            for (int i = 0; i < uv.Length; i++)
            {
                var p = d.verts[i];
                if (ehVareta[i])
                {
                    bool vertical = Mathf.Abs(p.x) < 0.03f;
                    float ao = vertical ? (p.z - Z_BICO) : (p.x + X_LADO);
                    float lado = vertical ? p.x : p.z - Z_CRUZ;
                    uv[i] = new Vector2(Mathf.Clamp(0.5f + lado * 40f + p.y * 40f, 0.1f, 0.9f), ao / 0.75f);
                    continue;
                }
                float alt = p.z >= Z_CRUZ ? Mathf.Lerp(0.42f, 0.006f, (p.z - Z_CRUZ) / (Z_BASE - Z_CRUZ))
                                          : Mathf.Lerp(0.42f, 0.614f, (Z_CRUZ - p.z) / (Z_CRUZ - Z_BICO));
                uv[i] = new Vector2((p.x * (0.254f / X_LADO) + 0.27f) / 0.54f, alt / 0.64f);
            }
            return uv;
        }

        void MostrarPipa(bool v)
        {
            if (pipa != null && pipa.gameObject.activeSelf != v) pipa.gameObject.SetActive(v);
            if (!v && rabiola != null) rabiola.SetVisible(false);
        }

        /// <summary>17/10/2026: a rabiola nova (física, a mesma das pipas no céu) pendurada na ponta de baixo da pipa do planador.</summary>
        void AtualizarRabiola()
        {
            if (pipa == null || vento == null) return;
            var ponta = pipa.TransformPoint(new Vector3(0f, 0f, Z_BASE));
            if (rabiola == null)
            {
                rabiola = new Rabiola(pipa, vento);
                rabiola.Reset(ponta);
                rabA = default;
            }
            if (rabA != corRabiolaA || rabB != corRabiolaB) { rabA = corRabiolaA; rabB = corRabiolaB; rabiola.Cores(rabA, rabB); }
            rabiola.SetVisible(true);
            rabiola.Update(Time.deltaTime, ponta);
        }

        /// <summary>Põe a pipa no lugar dela no quadro q do clipe (posição/rotação no referencial da pose, forma da seda).</summary>
        void PipaNoQuadro(string clipe, float q, Vector3 origem, Quaternion rot)
        {
            var d = Carregar();
            if (d == null || !d.clipes.TryGetValue(clipe, out var c)) return;
            int n = c.Length / 9;
            int i0 = Mathf.Clamp(Mathf.FloorToInt(q), 0, n - 1), i1 = Mathf.Min(i0 + 1, n - 1); float u = Mathf.Clamp01(q - i0);
            bool vis = c[9 * i0 + 8] > 0.5f && !(clipe == PEGAR && q < Q_APARECE);
            if (!vis) { MostrarPipa(false); return; }
            if (pipa == null) Construir();
            if (pipa == null) return;
            MostrarPipa(true);
            var p = Vector3.Lerp(new Vector3(c[9 * i0], c[9 * i0 + 1], c[9 * i0 + 2]), new Vector3(c[9 * i1], c[9 * i1 + 1], c[9 * i1 + 2]), u);
            var r = Quaternion.Slerp(new Quaternion(c[9 * i0 + 3], c[9 * i0 + 4], c[9 * i0 + 5], c[9 * i0 + 6]),
                                     new Quaternion(c[9 * i1 + 3], c[9 * i1 + 4], c[9 * i1 + 5], c[9 * i1 + 6]), u);
            // posição gravada (Blender) = base; o encaixe nas mãos do último quadro vai junto (a rabiola já sai do lugar certo) e
            // AjustarDepoisDaPose remede com a pose deste quadro
            basePos = origem + rot * p; baseRot = rot * r; poseOrigem = origem; poseRot = rot;
            pipaClipe = clipe; pipaQ = q; quadroPipa = Time.frameCount;
            pipa.SetPositionAndRotation(basePos + baseRot * ajPos, baseRot * ajRot);
            // a textura é sempre a da pipa selecionada no inventário
            if (mrPipa != null && (corAplicada != corVela || matAplicado != materialVela))
            { corAplicada = corVela; matAplicado = materialVela; var ms = mrPipa.sharedMaterials; ms[0] = PipaRealista.Vela(materialVela, corVela); mrPipa.sharedMaterials = ms; }
            // 12/11/2026 (t29, Eduardo: "quando a gente está planando, vamos tirar essa rabiola, porque ela buga"): a pipa do
            // planador NÃO tem rabiola (não é criada); ao sair do planar a pipa normal (Pipa.cs) segue com a dela
            // forma da seda: a do quadro (em degrau, como no Blender)
            int f = (int)c[9 * i0 + 7];
            if (f < 0) f = 0;
            if (f != formaAtual && f < d.formaY.Length)
            {
                var ys = d.formaY[f];
                for (int k = 0; k < d.sedaIdx.Length; k++) vAtual[d.sedaIdx[k]].y = ys[k];
                malha.vertices = vAtual; malha.RecalculateNormals(); malha.RecalculateTangents(); malha.RecalculateBounds();
                formaAtual = f;
            }
        }

        void OnDestroy()
        {
            if (pipa != null) Destroy(pipa.gameObject);
            if (malhaAssada != null) foreach (var m in malhaAssada) if (m != null) Destroy(m);
        }

        // ------------------------------------------------------------------ mãos na vareta (03/11/2026)
        // Eduardo: "os dedos atravessam a pipa". A pipa vinha só da posição gravada no json (relativa à raiz do corpo); no Unity
        // o avatar tem outras proporções e os dedos furavam a seda. Agora, logo DEPOIS da pose aplicada nos ossos (mesmo quadro,
        // IAjusteDepoisDaPose), mede a MALHA das mãos (vértices presos aos ossos da mão/dedos, assados) contra a malha da pipa
        // (relevo de baixo e de cima da seda + varetas, no espaço da pipa) e afasta/encosta a pipa pela normal dela (com uma
        // rolagem pequena para encostar nas DUAS mãos): penetração ≤ 1 mm, folga ≤ 8 mm (LEI DO EDUARDO, item 5).
        // Orientação medida no json: seda em y ∈ [0; 0,032] e varetas em y ∈ [-0,021; 0] (espaço da pipa); no planar o +y local
        // aponta para cima (~0,96 em y do mundo): as mãos ficam EMBAIXO, então a pipa sobe quando um dedo entra nela.

        /// <summary>Folga alvo (m) entre o ponto da mão mais perto e a pipa depois do encaixe (lei: penetração ≤ 1 mm, folga ≤ 8 mm).</summary>
        public float maoFolga = 0.0005f;
        /// <summary>Mão mais longe que isto da pipa (m) não encaixa (pegar: a mão ainda indo até a vareta); some de 60% a 100%.</summary>
        public float maoAlcance = 0.06f;
        /// <summary>Quanto o encaixe pode mexer a pipa pela normal (m) e girar em volta do eixo bico-base (graus).</summary>
        public float maoAjusteMax = 0.1f, maoRolagemMax = 8f;   // 03/11/2026: medido no Play — sem ajuste os dedos entram 68 mm na pipa; 5 cm não bastava (ficava −18 mm)
        /// <summary>Folga medida de cada mão (0 esq., 1 dir.) até a pipa no fim do encaixe deste quadro (m; negativo = dentro; NaN = fora da pipa).</summary>
        public readonly float[] FolgaMaos = { float.NaN, float.NaN };
        /// <summary>Quadro (Time.frameCount) em que o encaixe das mãos rodou por último (para os testes).</summary>
        public int QuadroMaos { get; private set; } = -1;
        /// <summary>Usou só os ossos dos dedos (malha sem leitura): medida aproximada, raio do dedo descontado.</summary>
        public bool MaosPorOsso { get; private set; }

        const float RAIO_DEDO = 0.009f;
        Vector3 basePos, poseOrigem, ajPos; Quaternion baseRot = Quaternion.identity, poseRot = Quaternion.identity, ajRot = Quaternion.identity;
        string pipaClipe; float pipaQ; int quadroPipa = -1;
        bool maosProntas;
        Transform[] ossoMao;                                                           // LeftHand, LeftHandMiddle1, RightHand, RightHandMiddle1
        readonly List<SkinnedMeshRenderer> corpoMaos = new List<SkinnedMeshRenderer>();
        readonly List<Mesh> malhaOrigMaos = new List<Mesh>();
        readonly List<(int r, int i)>[] vertMao = { new List<(int r, int i)>(), new List<(int r, int i)>() };
        readonly List<Vector3>[] maoMundo = { new List<Vector3>(), new List<Vector3>() };
        Mesh[] malhaAssada;

        /// <summary>Pivô da inclinação no referencial da pose: meio das palmas medido neste quadro do clipe (ou o último medido
        /// do clipe; sem medida ainda, o centro da pipa gravado).</summary>
        readonly Dictionary<string, Vector3[]> pivoQuadro = new Dictionary<string, Vector3[]>();
        readonly Dictionary<string, Vector3> pivoUltimo = new Dictionary<string, Vector3>();
        Vector3 PivoDasMaos(string clipe, int i, Vector3 semMedida)
        {
            if (pivoQuadro.TryGetValue(clipe, out var arr) && i >= 0 && i < arr.Length && arr[i] != Vector3.zero) return arr[i];
            return pivoUltimo.TryGetValue(clipe, out var u) ? u : semMedida;
        }

        /// <summary>Acha os vértices das mãos: os de peso ≥ 50% em ossos da mão/dedos (inclui os auxiliares "...Bind" do Genies).</summary>
        void PrepararMaos(Transform quadril)
        {
            maosProntas = true; MaosPorOsso = false;
            corpoMaos.Clear(); malhaOrigMaos.Clear(); vertMao[0].Clear(); vertMao[1].Clear();
            if (malhaAssada != null) foreach (var m in malhaAssada) if (m != null) Destroy(m);
            malhaAssada = null;
            ossoMao = new[] { Tri.Achar(quadril, "LeftHand"), Tri.Achar(quadril, "LeftHandMiddle1"), Tri.Achar(quadril, "RightHand"), Tri.Achar(quadril, "RightHandMiddle1") };
            if (ossoMao[0] == null || ossoMao[2] == null) return;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = r.sharedMesh;
                if (m == null || !r.enabled || !r.gameObject.activeInHierarchy || !m.isReadable) continue;
                var ossos = r.bones; if (ossos == null || ossos.Length == 0) continue;
                var lado = new int[ossos.Length]; bool algum = false;
                for (int b = 0; b < ossos.Length; b++)
                {
                    var o = ossos[b];
                    lado[b] = o == null ? -1 : o.IsChildOf(ossoMao[0]) ? 0 : o.IsChildOf(ossoMao[2]) ? 1 : -1;
                    algum |= lado[b] >= 0;
                }
                if (!algum) continue;
                var bw = m.boneWeights; if (bw.Length != m.vertexCount) continue;
                int ir = -1;
                for (int vi = 0; vi < bw.Length; vi++)
                {
                    var w = bw[vi]; float e = 0f, d = 0f;
                    Somar(lado, w.boneIndex0, w.weight0, ref e, ref d); Somar(lado, w.boneIndex1, w.weight1, ref e, ref d);
                    Somar(lado, w.boneIndex2, w.weight2, ref e, ref d); Somar(lado, w.boneIndex3, w.weight3, ref e, ref d);
                    int k = e >= 0.5f ? 0 : d >= 0.5f ? 1 : -1;
                    if (k < 0) continue;
                    if (ir < 0) { ir = corpoMaos.Count; corpoMaos.Add(r); malhaOrigMaos.Add(m); }
                    vertMao[k].Add((ir, vi));
                }
            }
            malhaAssada = new Mesh[corpoMaos.Count];
            for (int k = 0; k < malhaAssada.Length; k++) malhaAssada[k] = new Mesh { name = "maos_planador" };
            MaosPorOsso = vertMao[0].Count == 0 || vertMao[1].Count == 0;
        }

        static void Somar(int[] lado, int bi, float w, ref float e, ref float d)
        {
            if (w <= 0f || bi < 0 || bi >= lado.Length) return;
            if (lado[bi] == 0) e += w; else if (lado[bi] == 1) d += w;
        }

        bool MaosMudaram(Transform quadril)
        {
            if (ossoMao == null || ossoMao[0] == null || ossoMao[2] == null || !ossoMao[0].IsChildOf(quadril)) return true;
            for (int k = 0; k < corpoMaos.Count; k++) if (corpoMaos[k] == null || corpoMaos[k].sharedMesh != malhaOrigMaos[k]) return true;
            return false;
        }

        /// <summary>Lê a malha das mãos neste quadro (assada, já com a pose). Sem malha legível: os ossos da mão e dos dedos, com a
        /// ponta do dedo estendida além do último osso.</summary>
        void LerMaos()
        {
            maoMundo[0].Clear(); maoMundo[1].Clear();
            if (!MaosPorOsso && malhaAssada != null)
            {
                var porR = new List<Vector3>[corpoMaos.Count]; var Ms = new Matrix4x4[corpoMaos.Count];
                for (int r = 0; r < corpoMaos.Count; r++)
                {
                    corpoMaos[r].BakeMesh(malhaAssada[r], false); porR[r] = new List<Vector3>(); malhaAssada[r].GetVertices(porR[r]);
                    Ms[r] = Matrix4x4.TRS(corpoMaos[r].transform.position, corpoMaos[r].transform.rotation, Vector3.one);
                }
                for (int k = 0; k < 2; k++) foreach (var (r, i) in vertMao[k]) if (i < porR[r].Count) maoMundo[k].Add(Ms[r].MultiplyPoint3x4(porR[r][i]));
                return;
            }
            for (int k = 0; k < 2; k++)
            {
                var mao = ossoMao[2 * k]; if (mao == null) continue;
                foreach (var o in mao.GetComponentsInChildren<Transform>())
                {
                    maoMundo[k].Add(o.position);
                    if (o.childCount == 0 && o != mao && o.parent != null) maoMundo[k].Add(o.position + (o.position - o.parent.position) * 0.9f);
                }
            }
        }

        // relevo da pipa no espaço dela (grade de 5 mm em x/z): y mais baixo e mais alto de seda + varetas em cada nó; um por forma da seda
        const float GRADE = 0.005f, GX0 = -0.57f, GZ0 = -0.73f;
        const int GNX = 229, GNZ = 268;
        class Relevo { public float[] baixo, cima; }
        readonly Dictionary<int, Relevo> relevos = new Dictionary<int, Relevo>();

        Relevo RelevoAtual()
        {
            if (relevos.TryGetValue(formaAtual, out var rv)) return rv;
            var d = Carregar(); if (d == null || vAtual == null) return null;
            rv = new Relevo { baixo = new float[GNX * GNZ], cima = new float[GNX * GNZ] };
            for (int k = 0; k < rv.baixo.Length; k++) rv.baixo[k] = rv.cima[k] = float.NaN;
            Rasterizar(rv, d.triSeda); Rasterizar(rv, d.triVareta);
            return relevos[formaAtual] = rv;
        }

        void Rasterizar(Relevo rv, int[] tri)
        {
            var v = vAtual;
            for (int t = 0; t + 2 < tri.Length; t += 3)
            {
                Vector3 A = v[tri[t]], B = v[tri[t + 1]], C = v[tri[t + 2]];
                float den = (B.z - C.z) * (A.x - C.x) + (C.x - B.x) * (A.z - C.z); if (Mathf.Abs(den) < 1e-10f) continue;
                int x0 = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(A.x, Mathf.Min(B.x, C.x)) - GX0) / GRADE)), x1 = Mathf.Min(GNX - 1, Mathf.FloorToInt((Mathf.Max(A.x, Mathf.Max(B.x, C.x)) - GX0) / GRADE));
                int z0 = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(A.z, Mathf.Min(B.z, C.z)) - GZ0) / GRADE)), z1 = Mathf.Min(GNZ - 1, Mathf.FloorToInt((Mathf.Max(A.z, Mathf.Max(B.z, C.z)) - GZ0) / GRADE));
                for (int w = z0; w <= z1; w++) for (int u = x0; u <= x1; u++)
                {
                    float x = GX0 + u * GRADE, z = GZ0 + w * GRADE;
                    float l1 = ((B.z - C.z) * (x - C.x) + (C.x - B.x) * (z - C.z)) / den, l2 = ((C.z - A.z) * (x - C.x) + (A.x - C.x) * (z - C.z)) / den, l3 = 1f - l1 - l2;
                    if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) continue;
                    float y = l1 * A.y + l2 * B.y + l3 * C.y; int k = w * GNX + u;
                    if (float.IsNaN(rv.baixo[k]) || y < rv.baixo[k]) rv.baixo[k] = y;
                    if (float.IsNaN(rv.cima[k]) || y > rv.cima[k]) rv.cima[k] = y;
                }
            }
        }

        /// <summary>Altura (espaço da pipa) da face de baixo (<paramref name="baixo"/>) ou de cima no ponto (x, z): a mais
        /// desfavorável dos 4 nós vizinhos (conservador: nunca diz que o dedo está fora quando está dentro); NaN fora da pipa.</summary>
        static float AlturaRelevo(Relevo rv, bool baixo, float x, float z)
        {
            var g = baixo ? rv.baixo : rv.cima;
            int ix = Mathf.FloorToInt((x - GX0) / GRADE), iz = Mathf.FloorToInt((z - GZ0) / GRADE);
            float h = float.NaN;
            for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++)
            {
                int u = ix + a, w = iz + b; if (u < 0 || w < 0 || u >= GNX || w >= GNZ) continue;
                float v = g[w * GNX + u]; if (float.IsNaN(v)) continue;
                if (float.IsNaN(h) || (baixo ? v < h : v > h)) h = v;
            }
            return h;
        }

        /// <summary>Menor folga (m) da mão k até a pipa posta em (pos, rot), pelo lado <paramref name="embaixo"/>; x local do ponto
        /// mais perto. NaN = nenhum ponto da mão sob/sobre a pipa.</summary>
        float FolgaMao(Relevo rv, int k, Vector3 pos, Quaternion rot, bool embaixo, out float xPerto)
        {
            xPerto = 0f; float m = float.NaN; var inv = Quaternion.Inverse(rot);
            float raio = MaosPorOsso ? RAIO_DEDO : 0f;
            foreach (var w in maoMundo[k])
            {
                var l = inv * (w - pos);
                float h = AlturaRelevo(rv, embaixo, l.x, l.z); if (float.IsNaN(h)) continue;
                float g = (embaixo ? h - l.y : l.y - h) - raio;
                if (float.IsNaN(m) || g < m) { m = g; xPerto = l.x; }
            }
            return m;
        }

        static float Menor(float a, float b) => float.IsNaN(a) ? b : float.IsNaN(b) ? a : Mathf.Min(a, b);

        /// <summary>
        /// Chamado pela PoseCalculadaGenies logo depois de posar os ossos neste quadro: encaixa a pipa nas mãos (malha × malha) e
        /// guarda o meio das palmas como pivô da inclinação.
        /// </summary>
        public void AjustarDepoisDaPose(Transform quadril)
        {
            FolgaMaos[0] = FolgaMaos[1] = float.NaN;
            if (!Ativo || quadril == null || pipa == null || !pipa.gameObject.activeSelf || quadroPipa != Time.frameCount) return;
            if (j.PoseClipe != pipaClipe) return;
            QuadroMaos = Time.frameCount;
            if (!maosProntas || MaosMudaram(quadril)) PrepararMaos(quadril);
            if (ossoMao == null || ossoMao[0] == null || ossoMao[2] == null) return;
            // pivô da inclinação = meio das palmas (centro entre o pulso e a base do dedo médio), no referencial da pose
            if (j.PesoCena >= 0.999f)
            {
                var pe = ossoMao[1] != null ? Vector3.Lerp(ossoMao[0].position, ossoMao[1].position, 0.6f) : ossoMao[0].position;
                var pd = ossoMao[3] != null ? Vector3.Lerp(ossoMao[2].position, ossoMao[3].position, 0.6f) : ossoMao[2].position;
                var loc = Quaternion.Inverse(poseRot) * ((pe + pd) * 0.5f - poseOrigem);
                int n = Mathf.Max(1, PoseCalculadaGenies.Quadros(pipaClipe)), qi = Mathf.Clamp(Mathf.RoundToInt(pipaQ), 0, n - 1);
                if (!pivoQuadro.TryGetValue(pipaClipe, out var arr) || arr.Length != n) pivoQuadro[pipaClipe] = arr = new Vector3[n];
                arr[qi] = loc; pivoUltimo[pipaClipe] = loc;
            }
            var rv = RelevoAtual(); if (rv == null) return;
            LerMaos();
            // de que lado da pipa as mãos estão (planar: embaixo)
            var inv0 = Quaternion.Inverse(baseRot);
            bool embaixo = (inv0 * (ossoMao[0].position - basePos)).y + (inv0 * (ossoMao[2].position - basePos)).y <= 0f;
            float sinal = embaixo ? 1f : -1f;                                          // subir a pipa (+y dela) aumenta a folga de quem está embaixo
            float gE = FolgaMao(rv, 0, basePos, baseRot, embaixo, out float xE), gD = FolgaMao(rv, 1, basePos, baseRot, embaixo, out float xD);
            float gMin = Menor(gE, gD);
            if (float.IsNaN(gMin) || gMin > maoAlcance)
            {
                ajPos = Vector3.zero; ajRot = Quaternion.identity;
                pipa.SetPositionAndRotation(basePos, baseRot);
                FolgaMaos[0] = gE; FolgaMaos[1] = gD;
                return;
            }
            float peso = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f * maoAlcance, maoAlcance, gMin));
            var up = baseRot * Vector3.up; var eixo = baseRot * Vector3.forward;
            // 1ª passada: sobe/desce pela normal e rola em volta do eixo bico-base para as duas mãos encostarem
            float s, ang = 0f, xm = float.IsNaN(gE) ? xD : float.IsNaN(gD) ? xE : 0.5f * (xE + xD);
            if (!float.IsNaN(gE) && !float.IsNaN(gD) && Mathf.Abs(xD - xE) > 0.05f)
            {
                float bE = sinal * (maoFolga - gE), bD = sinal * (maoFolga - gD);
                ang = Mathf.Clamp((bD - bE) / (xD - xE) * Mathf.Rad2Deg, -maoRolagemMax, maoRolagemMax);   // +ang leva o +x local para +y
                s = 0.5f * (bE + bD);
            }
            else s = sinal * (maoFolga - gMin);
            s = Mathf.Clamp(s, -maoAjusteMax, maoAjusteMax);
            var pivo = basePos + baseRot * new Vector3(xm, 0f, 0f);
            var giro = Quaternion.AngleAxis(ang * peso, eixo);
            var rot = giro * baseRot;
            var pos = pivo + giro * (basePos - pivo) + up * (s * peso);
            // 2ª passada (medida de novo): a mão mais perto fica exatamente na folga alvo; garante penetração ≤ 1 mm
            gE = FolgaMao(rv, 0, pos, rot, embaixo, out _); gD = FolgaMao(rv, 1, pos, rot, embaixo, out _);
            gMin = Menor(gE, gD);
            if (!float.IsNaN(gMin) && (gMin < maoFolga || peso >= 0.999f))
            {
                var n2 = rot * Vector3.up;
                float jaMoveu = Vector3.Dot(pos - basePos, n2);
                float s2 = Mathf.Clamp(jaMoveu + sinal * (maoFolga - gMin), -maoAjusteMax, maoAjusteMax) - jaMoveu;
                pos += n2 * s2;
                gE = FolgaMao(rv, 0, pos, rot, embaixo, out _); gD = FolgaMao(rv, 1, pos, rot, embaixo, out _);
            }
            FolgaMaos[0] = gE; FolgaMaos[1] = gD;
            pipa.SetPositionAndRotation(pos, rot);
            ajPos = inv0 * (pos - basePos); ajRot = inv0 * rot;
        }
    }
}

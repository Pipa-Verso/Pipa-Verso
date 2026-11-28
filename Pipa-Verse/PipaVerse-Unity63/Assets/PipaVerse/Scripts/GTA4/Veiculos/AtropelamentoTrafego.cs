using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>Veículo que informa a própria velocidade (m/s, mundo) — carro de teste, veículos com movimento próprio.</summary>
    public interface IVelocidadeVeiculo { Vector3 VelocidadeMundo { get; } }

    /// <summary>Último contato de atropelamento detectado (para o teste medido e o relatório).</summary>
    public static class RegistroAtropelamento
    {
        public static float PassoContato = -1f;      // Time.fixedTime do passo em que o para-choque alcança a pessoa
        public static int QuadroContato = -1;        // Time.frameCount desse passo
        public static float FolgaNoPasso;            // m entre o para-choque e o corpo no início do passo (≤ v·dt)
        public static float VelocidadeCarro;         // m/s
        public static float TempoApoio = -1f;        // Time.time em que o NMBrace foi pedido pelo detector
        public static float TtcApoio = -1f;          // s até o impacto previsto quando o brace foi pedido
        public static GameObject Pessoa, Carro;
        public static int Raspoes;                   // 29/10 (T29): braço raspou no carro (empurrão, sem atropelamento)
        public static float UltimoRaspao = -1f;
    }

    /// <summary>
    /// VEI-20: atropelamento e quase-atropelamento (taskParams.txt, NMBrace). Em cada carro perto da câmera.
    /// 15/10 — CONSERTO ("a colisão está atrasadíssima"): antes era um OverlapBox no Update a cada 0,1 s (a 40 km/h o carro andava
    /// até 1,1 m entre duas olhadas e o corpo só reagia no quadro seguinte). Agora, no FixedUpdate:
    ///  • a cada 0,1 s um OverlapBox comprido à frente (no sentido do movimento) junta os CANDIDATOS (o que o carro alcança em
    ///    0,65 m + v·(0,45 s + 0,1 s + dt));
    ///  • a cada passo físico, só para os candidatos (normalmente nenhum), conta pura: o para-choque AGORA + v·dt (teste varrido)
    ///    contra os OSSOS da pessoa (canela, joelho, quadril… com o raio de cada parte) — se o carro a alcança neste passo, o
    ///    impulso é aplicado AQUI, antes da simulação deste passo (mesmo passo físico do contato);
    ///  • previsão do NMBrace: tempo até o impacto &lt; 0,45 s (braceTargetPredictionTime) → QuaseAtropelado (brace) e o capô do
    ///    carro já é preparado (nada é criado no impacto).
    /// O Motorista continua freando para gente como antes; isto só faz a reação acontecer.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class AtropelamentoTrafego : MonoBehaviour
    {
        // NMBrace (taskParams.txt)
        public const float DistanciaApoio = 0.65f, TempoPrevisao = 0.45f, TempoAbsorver = 0.15f;
        public const float ForcaAgarrarNormal = 40f, ForcaAgarrarFraco = 20f, RigidezEmPeNormal = 3.0f, RigidezEmPeFraco = 1.3f, RigidezPerna = 12f;

        /// <summary>(pessoa, carro, tempo até o impacto em s, perfil fraco). Quem tiver a animação de apoio no capô assina aqui.</summary>
        public static event System.Action<GameObject, GameObject, float, bool> AoPreverAtropelamento;
        /// <summary>Idoso/criança = perfil WEAK (menos força, mais chance de cair). Quem souber a idade troca este delegado.</summary>
        public static System.Func<GameObject, bool> PerfilFraco = g => false;

        [Tooltip("Só verifica até esta distância da câmera (m)")] public float distancia = 60f;
        [Tooltip("Velocidade mínima de atropelamento (m/s)")] public float vAtropelar = 2f;
        [Tooltip("Intervalo da busca de candidatos (s); o contato é conferido em TODO passo físico")] public float intervalo = 0.1f;

        PipaVerse.Motorista mot; CarroDirigivel cd; Rigidbody rbCarro; IVelocidadeVeiculo vext; BoxCollider bc; DanoVeiculo dano;
        float prox;
        struct Candidato { public GameObject pessoa; public Transform raiz; public CorpoAtivo corpo; public float raio; public int id; }
        readonly Candidato[] cand = new Candidato[8]; int nCand;
        static readonly Collider[] buf = new Collider[16];
        static readonly Vector3[] escC = new Vector3[ContatoCorpo.MAX]; static readonly float[] escR = new float[ContatoCorpo.MAX];
        static readonly bool[] escB = new bool[ContatoCorpo.MAX];
        /// <summary>Raspão do braço no carro (a mão/antebraço encosta, o resto do corpo fora da frente do carro): empurrão em cm por m/s do carro e limites (cm).</summary>
        public const float RaspaoPorMs = 2.5f, RaspaoMin = 8f, RaspaoMax = 25f;
        readonly Dictionary<int, float> raspado = new Dictionary<int, float>();
        // 29/10 (T29): meia largura da MALHA do carro por altura (faixas de 2 cm, no referencial da caixa). A caixa é a largura máxima
        // (retrovisor/para-lama); na altura da mão a lataria é até 12 cm mais estreita — medido no Play: a caixa "encostava" na mão com
        // a malha a 8 cm. Calculada uma vez, na primeira vez que alguém chega perto deste carro.
        float[] perfilX; bool perfilFeito; const float FAIXA = 0.02f;
        // 29/10 (T29): onde a lataria termina na frente (z máx.) e atrás (z mín.) em cada célula 4×4 cm da seção do carro (x, y, no
        // referencial da caixa). A caixa tem cantos retos; o bico do carro é arredondado — medido no Play: o canto da caixa derrubou
        // quem estava ao lado do para-choque com a lataria a 40–57 cm. Célula sem lataria = float.MinValue (o carro não passa ali).
        float[,] frenteZ, trasZ; int nGx, nGy; const float CEL = 0.04f;
        readonly Dictionary<int, float> avisado = new Dictionary<int, float>(), atropelado = new Dictionary<int, float>();
        static int MascaraGente => (1 << PipaVerse.Tri.CamadaMoradores) | (1 << PipaVerse.Tri.CamadaJogador);

        void Start()
        {
            mot = GetComponent<PipaVerse.Motorista>(); cd = GetComponent<CarroDirigivel>(); rbCarro = GetComponent<Rigidbody>();
            vext = GetComponent<IVelocidadeVeiculo>(); bc = GetComponent<BoxCollider>(); dano = GetComponent<DanoVeiculo>();
        }

        /// <summary>Velocidade do carro (m/s, mundo), pelos componentes guardados no Start.</summary>
        public Vector3 Velocidade()
        {
            if (vext != null) return vext.VelocidadeMundo;
            if (rbCarro != null && !rbCarro.isKinematic && rbCarro.linearVelocity.sqrMagnitude > 0.25f) return rbCarro.linearVelocity;
            if (mot != null) return (mot.frenteV.sqrMagnitude > 0.5f ? mot.frenteV.normalized : transform.forward) * mot.v;
            if (cd != null) return transform.forward * cd.Velocidade;
            return Vector3.zero;
        }

        void FixedUpdate()
        {
            if (bc == null) return;
            var V = Velocidade(); float v = V.magnitude;
            if (v < 1f) { nCand = 0; return; }
            float dt = Time.fixedDeltaTime;
            if (Time.fixedTime >= prox) { prox = Time.fixedTime + intervalo; Buscar(V, v, dt); }
            if (nCand > 0) Conferir(V, dt);
        }

        // caixa do carro no mundo: centro, eixos e meias medidas (m)
        void Caixa(out Vector3 centro, out Vector3 meia)
        {
            var t = bc.transform;
            centro = t.TransformPoint(bc.center);
            meia = Vector3.Scale(bc.size, t.lossyScale) * 0.5f;
            meia.x = Mathf.Abs(meia.x); meia.y = Mathf.Abs(meia.y); meia.z = Mathf.Abs(meia.z);
        }

        // sentido do movimento ao longo do comprimento do carro (+1 frente, −1 ré) e a velocidade nesse eixo
        float Sentido(Vector3 V, out float vEixo)
        {
            vEixo = Vector3.Dot(V, bc.transform.forward);
            return vEixo >= 0f ? 1f : -1f;
        }

        void Buscar(Vector3 V, float v, float dt)
        {
            var o = PipaVerse.TrafegoCidade.Olho;
            if (o != Vector3.zero && (transform.position - o).sqrMagnitude > distancia * distancia) { nCand = 0; return; }
            Caixa(out var centro, out var meia);
            float sentido = Sentido(V, out _);
            var fw = bc.transform.forward * sentido;
            // do meio do carro até o alcance do brace + o que anda até a próxima busca (cobre também quem já está colado)
            float alcance = DistanciaApoio + v * (TempoPrevisao + intervalo + dt) + 0.5f;
            float comp = meia.z + alcance;
            // 16/10 — CONSERTO (teste medido: "o carro passou e não houve impulso"): o NMBrace pausa o dono e DESLIGA o
            // CharacterController, o único colisor da pessoa nas camadas Moradores/Jogador; o corpo físico fica na camada do
            // corpo ativo, que este OverlapBox não vê. Zerar a lista aqui fazia o carro "esquecer" quem ia atropelar 0,1 s depois
            // do brace. Agora quem já é candidato continua sendo conferido pelos ossos (Conferir tira quem foi atingido ou ficou
            // para trás); só sai da lista quem sumiu ou se afastou além do alcance da busca.
            float limite = comp + meia.x + 2f;
            for (int i = nCand - 1; i >= 0; i--)
            {
                var ca = cand[i];
                if (ca.pessoa == null || ca.raiz == null || (ca.raiz.position - centro).sqrMagnitude > limite * limite) { cand[i] = cand[--nCand]; continue; }
                if (ca.corpo == null) { ca.corpo = CorpoAtivo.De(ca.pessoa, false); cand[i] = ca; }   // o brace pode ter criado o corpo agora
            }
            var c = centro + fw * (comp * 0.5f);
            var m = new Vector3(meia.x + 0.6f, meia.y + 0.3f, comp * 0.5f);
            int n = Physics.OverlapBoxNonAlloc(c, m, buf, bc.transform.rotation, MascaraGente, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n && nCand < cand.Length; i++)
            {
                var k = buf[i];
                var pessoa = GatilhosCorpo.ResolverPessoa(k.attachedRigidbody != null ? k.attachedRigidbody.gameObject : k.gameObject, k.transform.position);
                if (pessoa == null || pessoa == gameObject || pessoa.transform.IsChildOf(transform)) continue;   // quem está dentro do carro
                int id = pessoa.GetInstanceID();
                bool repetido = false;
                for (int j = 0; j < nCand; j++) if (cand[j].id == id) { repetido = true; break; }
                if (repetido) continue;
                var ext = k.bounds.extents;
                cand[nCand++] = new Candidato
                {
                    pessoa = pessoa, raiz = pessoa.transform, id = id, raio = Mathf.Clamp(Mathf.Min(ext.x, ext.z), 0.15f, 0.5f),
                    corpo = CorpoAtivo.De(pessoa, false)
                };
            }
        }

        // folga (m) entre o para-choque e o corpo, ao longo do movimento; < 0 = já encostou. Pelas esferas do corpo de verdade
        // (ContatoCorpo: partes do corpo ativo, se montado, ou os ossos do Animator).
        // 29/10/2026 (T29, medido no Play: mão a 0,6 cm do lado do carro → brace → avatar caído sem batida): só o TRONCO, o quadril,
        // a cabeça e as pernas contam para o atropelamento e o brace. O braço sai em folgaBraco (raspão: empurrão proporcional).
        float Folga(in Candidato c, Vector3 centro, Vector3 meia, float sentido, out Vector3 ponto, out float folgaBraco, out Vector3 pontoBraco)
        {
            var t = bc.transform;
            float melhor = float.MaxValue; ponto = c.raiz.position; folgaBraco = float.MaxValue; pontoBraco = ponto;
            int ne = ContatoCorpo.Esferas(c.pessoa, escC, escR, escB);
            if (ne > 0)
            {
                for (int i = 0; i < ne; i++)
                {
                    var l = t.InverseTransformDirection(escC[i] - centro); float r = escR[i];
                    if (Mathf.Abs(l.x) > meia.x + r || Mathf.Abs(l.y) > meia.y + r) continue;   // fora da largura/altura do carro
                    if (Mathf.Abs(l.x) > LarguraMalha(l.y, meia) + r) continue;                  // passa ao lado da lataria de verdade
                    float bico = Bico(l.x, l.y, r, sentido, meia);                              // onde a lataria termina nessa faixa
                    if (bico == float.MinValue) continue;                                        // não há lataria na frente dessa esfera
                    float f = l.z * sentido - bico - r;
                    if (escB[i]) { if (f < folgaBraco) { folgaBraco = f; pontoBraco = escC[i]; } }
                    else if (f < melhor) { melhor = f; ponto = escC[i]; }
                }
                return melhor;
            }
            // sem esqueleto: cápsula do personagem (raiz nos pés), com o raio do colisor
            {
                var l = t.InverseTransformDirection(c.raiz.position - centro);
                float lz = l.z * sentido, lx = l.x, ly = l.y;
                if (Mathf.Abs(lx) > meia.x + c.raio || ly > meia.y + 0.2f || ly < -meia.y - 2f) return float.MaxValue;
                return lz - meia.z - c.raio;
            }
        }

        // meia largura da lataria (m) na altura ly (referencial da caixa); sem malha legível, a da caixa
        float LarguraMalha(float ly, Vector3 meia)
        {
            if (!perfilFeito) FazerPerfil(meia);
            if (perfilX == null) return meia.x;
            int k = Mathf.FloorToInt((ly + meia.y) / FAIXA);
            if (k < 0 || k >= perfilX.Length) return meia.x;
            float w = perfilX[k];
            if (k > 0) w = Mathf.Max(w, perfilX[k - 1]);
            if (k + 1 < perfilX.Length) w = Mathf.Max(w, perfilX[k + 1]);
            return Mathf.Min(w, meia.x);
        }

        void FazerPerfil(Vector3 meia)
        {
            perfilFeito = true;
            var t = bc.transform; var esc = t.lossyScale; var cen = Vector3.Scale(bc.center, esc);
            int nb = Mathf.Max(1, Mathf.CeilToInt(2f * meia.y / FAIXA) + 1);
            var w = new float[nb]; for (int i = 0; i < nb; i++) w[i] = -1f;
            var outros = new HashSet<Renderer>();
            var lod = GetComponentInChildren<LODGroup>();
            if (lod != null) { var ls = lod.GetLODs(); for (int i = 1; i < ls.Length; i++) foreach (var x in ls[i].renderers) if (x != null) outros.Add(x); if (ls.Length > 0) foreach (var x in ls[0].renderers) outros.Remove(x); }
            int usados = 0;
            nGx = Mathf.Max(1, Mathf.CeilToInt(2f * meia.x / CEL) + 1); nGy = Mathf.Max(1, Mathf.CeilToInt(2f * meia.y / CEL) + 1);
            var fz = new float[nGx, nGy]; var tz = new float[nGx, nGy];
            for (int x = 0; x < nGx; x++) for (int y = 0; y < nGy; y++) { fz[x, y] = float.MinValue; tz[x, y] = float.MinValue; }
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                var rd = mf.GetComponent<MeshRenderer>(); var ms = mf.sharedMesh;
                if (rd == null || !rd.enabled || outros.Contains(rd) || ms == null || !ms.isReadable) continue;
                var M = t.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var vs = ms.vertices; var tr = ms.triangles;
                for (int i = 0; i + 2 < tr.Length; i += 3)
                {
                    // vértices e meio das arestas: a lataria é densa (malha ultra realista), 2 cm por faixa basta
                    var a = Vector3.Scale(M.MultiplyPoint3x4(vs[tr[i]]), esc) - cen; var b2 = Vector3.Scale(M.MultiplyPoint3x4(vs[tr[i + 1]]), esc) - cen; var c2 = Vector3.Scale(M.MultiplyPoint3x4(vs[tr[i + 2]]), esc) - cen;
                    Marcar(w, fz, tz, a, meia); Marcar(w, fz, tz, b2, meia); Marcar(w, fz, tz, c2, meia);
                    Marcar(w, fz, tz, (a + b2) * 0.5f, meia); Marcar(w, fz, tz, (b2 + c2) * 0.5f, meia); Marcar(w, fz, tz, (a + c2) * 0.5f, meia); Marcar(w, fz, tz, (a + b2 + c2) / 3f, meia);
                }
                usados++;
            }
            if (usados == 0) return;
            // faixa vazia (vão entre peças) = a maior das vizinhas (nunca mais estreito do que a lataria em volta)
            for (int i = 0; i < nb; i++) if (w[i] < 0f) { float m = -1f; for (int d = 1; d < nb && m < 0f; d++) { if (i - d >= 0) m = Mathf.Max(m, w[i - d]); if (i + d < nb) m = Mathf.Max(m, w[i + d]); } w[i] = m < 0f ? meia.x : m; }
            perfilX = w;
            // dilata 1 célula (4 cm) em x e y: buraco entre peças nunca vira passagem
            frenteZ = new float[nGx, nGy]; trasZ = new float[nGx, nGy];
            for (int x = 0; x < nGx; x++) for (int y = 0; y < nGy; y++)
            {
                float f = float.MinValue, b = float.MinValue;
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                {
                    int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= nGx || yy >= nGy) continue;
                    f = Mathf.Max(f, fz[xx, yy]); b = Mathf.Max(b, tz[xx, yy]);
                }
                frenteZ[x, y] = f; trasZ[x, y] = b;
            }
        }

        // w: meia largura por altura; fz/tz: z da frente e (−z) da traseira por célula (x, y)
        void Marcar(float[] w, float[,] fz, float[,] tz, Vector3 p, Vector3 meia)
        {
            int k = Mathf.FloorToInt((p.y + meia.y) / FAIXA);
            if (k >= 0 && k < w.Length) { float x = Mathf.Abs(p.x); if (x > w[k]) w[k] = x; }
            int gx = Mathf.FloorToInt((p.x + meia.x) / CEL), gy = Mathf.FloorToInt((p.y + meia.y) / CEL);
            if (gx < 0 || gy < 0 || gx >= nGx || gy >= nGy) return;
            if (p.z > fz[gx, gy]) fz[gx, gy] = p.z;
            if (-p.z > tz[gx, gy]) tz[gx, gy] = -p.z;
        }

        // até onde a lataria vai no sentido do movimento (m a partir do centro da caixa) na faixa da esfera (x ± r, y ± r);
        // float.MinValue = nada do carro nessa faixa; sem malha legível, a caixa
        float Bico(float lx, float ly, float r, float sentido, Vector3 meia)
        {
            if (!perfilFeito) FazerPerfil(meia);
            if (frenteZ == null) return meia.z;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((lx - r + meia.x) / CEL)), x1 = Mathf.Min(nGx - 1, Mathf.FloorToInt((lx + r + meia.x) / CEL));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((ly - r + meia.y) / CEL)), y1 = Mathf.Min(nGy - 1, Mathf.FloorToInt((ly + r + meia.y) / CEL));
            if (x0 > x1 || y0 > y1) return float.MinValue;
            float m = float.MinValue; var g = sentido > 0f ? frenteZ : trasZ;
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) if (g[x, y] > m) m = g[x, y];
            return m == float.MinValue ? float.MinValue : Mathf.Min(m, meia.z);
        }

        /// <summary>
        /// 29/10 (T29): a esfera (centro no mundo, raio r) encosta na LATARIA de verdade com a caixa do carro deslocada por "passo"
        /// (mundo)? Usado pelo passo do trânsito (Motorista.TocaGente): a caixa de cantos retos não pode atropelar quem a lataria
        /// arredondada ainda não alcançou. Sem malha legível, vale a caixa (true).
        /// </summary>
        public bool ToqueReal(Vector3 c, float r, Vector3 passo)
        {
            if (bc == null) bc = GetComponent<BoxCollider>(); if (bc == null) return true;
            Caixa(out var centro, out var meia);
            if (!perfilFeito) FazerPerfil(meia);
            if (frenteZ == null) return true;
            var l = bc.transform.InverseTransformDirection(c - (centro + passo));
            if (Mathf.Abs(l.y) > meia.y + r || Mathf.Abs(l.x) > LarguraMalha(l.y, meia) + r) return false;
            float fr = Bico(l.x, l.y, r, 1f, meia), tr = Bico(l.x, l.y, r, -1f, meia);
            if (fr == float.MinValue || tr == float.MinValue) return false;
            return l.z <= fr + r && -l.z <= tr + r;
        }

        void Conferir(Vector3 V, float dt)
        {
            Caixa(out var centro, out var meia);
            float sentido = Sentido(V, out float vEixo);
            float vAbs = Mathf.Abs(vEixo);
            if (vAbs < 0.5f) return;
            for (int i = nCand - 1; i >= 0; i--)
            {
                var c = cand[i];
                if (c.pessoa == null || c.raiz == null) { cand[i] = cand[--nCand]; continue; }
                float folga = Folga(c, centro, meia, sentido, out var ponto, out float folgaBraco, out var pontoBraco);
                // raspão: só o braço na frente do carro e ele alcança o braço neste passo → empurrão proporcional, sem brace nem queda
                if (folgaBraco != float.MaxValue && folgaBraco >= -meia.z && folgaBraco <= vAbs * dt + 0.01f && folgaBraco < folga
                    && vAbs >= vAtropelar && !(raspado.TryGetValue(c.id, out float tr) && Time.time - tr < 1.5f))
                {
                    raspado[c.id] = Time.time;
                    Raspar(c, pontoBraco, V, vAbs);
                }
                if (folga == float.MaxValue) continue;
                // passou da metade do carro = está dentro (motorista/passageiro) ou já ficou para trás: não é atropelamento
                if (folga < -meia.z) { cand[i] = cand[--nCand]; continue; }
                // teste varrido: o para-choque anda vAbs·dt neste passo → encosta AGORA?
                if (folga <= vAbs * dt + 0.01f)
                {
                    // 26/11/2026 (T08b): jogador de bike/skate só é atropelado se o carro se aproxima dele a >= EncostoMontado.VelAtropela
                    // (velocidade relativa ao longo do movimento do carro); devagar só encosta (o Motorista para encostado)
                    if (vAbs >= vAtropelar && !(atropelado.TryGetValue(c.id, out float t0) && Time.time - t0 < 2f) && !EncostoMontado.SoEncostou(c.pessoa, V))
                    {
                        atropelado[c.id] = Time.time;
                        RegistroAtropelamento.PassoContato = Time.fixedTime; RegistroAtropelamento.QuadroContato = Time.frameCount;
                        RegistroAtropelamento.FolgaNoPasso = folga; RegistroAtropelamento.VelocidadeCarro = vAbs;
                        RegistroAtropelamento.Pessoa = c.pessoa; RegistroAtropelamento.Carro = gameObject;
                        Atingir(c.pessoa, ponto, V, vAbs);
                    }
                    cand[i] = cand[--nCand];
                    continue;
                }
                // previsão do NMBrace: impacto em menos de 0,45 s
                float ttc = folga / vAbs;
                if (ttc < TempoPrevisao)
                {
                    if (avisado.TryGetValue(c.id, out float t1) && Time.time - t1 < 3f) continue;      // um aviso a cada 3 s
                    avisado[c.id] = Time.time;
                    var corpoP = c.corpo != null ? c.corpo.P : ParametrosQueda.Padrao;
                    CapoTemporario.Preparar(gameObject, c.corpo != null ? c.corpo.Camada : 13, corpoP.atropelamento);   // nada é criado no impacto
                    RegistroAtropelamento.TempoApoio = Time.time; RegistroAtropelamento.TtcApoio = ttc;
                    var e = TabelaEventos.Padrao(TipoEvento.QuaseAtropelado); e.posicao = ponto; e.autor = gameObject; e.vitima = c.pessoa;
                    EventosUrbanos.Anunciar(e);                                                     // → GatilhosCorpo: NMBrace
                    AoPreverAtropelamento?.Invoke(c.pessoa, gameObject, ttc, PerfilFraco(c.pessoa));
                }
            }
        }

        // braço raspou no carro (29/10, T29): reação PROPORCIONAL, sem ragdoll e sem queda — o corpo é empurrado alguns centímetros
        // para fora do carro e gira um pouco para o lado da batida, em 0,25 s, pelo próprio CharacterController (nada entra em nada).
        // Medido no Play: o Empurrar do corpo ativo (NMBalance) com 21 N·s derrubava quem estava andando — raspão de mão não derruba.
        void Raspar(in Candidato c, Vector3 ponto, Vector3 V, float v)
        {
            var cc = c.pessoa.GetComponent<CharacterController>(); if (cc == null) cc = c.pessoa.GetComponentInParent<CharacterController>();
            if (cc == null || !cc.enabled) return;
            var t = bc.transform;
            float lado = Mathf.Sign(Vector3.Dot(ponto - t.position, t.right));
            var dir = t.right * lado + V.normalized * 0.5f; dir.y = 0f; dir.Normalize();
            float dist = Mathf.Clamp(v * RaspaoPorMs * 0.01f, RaspaoMin * 0.01f, RaspaoMax * 0.01f);   // 8,3 m/s → 21 cm; 12–35 cm
            float giro = Mathf.Clamp(v * 2f, 8f, 25f);                                                    // graus, para o lado em que o carro vai
            var sentidoGiro = Mathf.Sign(Vector3.Dot(Vector3.Cross(cc.transform.forward, V), Vector3.up));
            StartCoroutine(Empurrao(cc, dir * dist, giro * sentidoGiro));
            RegistroAtropelamento.Raspoes++; RegistroAtropelamento.UltimoRaspao = Time.time;
        }

        static System.Collections.IEnumerator Empurrao(CharacterController cc, Vector3 desloc, float giro)
        {
            const float DUR = 0.25f; float t = 0f;
            while (t < DUR && cc != null && cc.enabled)
            {
                float dt = Time.deltaTime; float a = t / DUR, b = Mathf.Min(1f, (t + dt) / DUR); t += dt;
                // desaceleração (rápido no início, para no fim), como um esbarrão
                float k = (1f - (1f - b) * (1f - b)) - (1f - (1f - a) * (1f - a));
                cc.Move(desloc * k);
                cc.transform.Rotate(0f, giro * k, 0f, Space.World);
                yield return null;
            }
        }

        void Atingir(GameObject pessoa, Vector3 ponto, Vector3 V, float v)
        {
            bool fisico = GatilhosCorpo.Atropelar(pessoa, gameObject, ponto - Vector3.up * 0.5f, V);   // corpo ativo: impulso NESTE passo
            EventosUrbanos.Anunciar(TipoEvento.Atropelamento, ponto, gameObject, pessoa);              // testemunhas/IA (o corpo não repete em 0,3 s)
            if (!fisico)
            {
                var r = pessoa.GetComponentInParent<PipaVerse.ReacaoNpc>();
                if (r != null) r.Atingir(transform.position);                                           // longe/teto cheio: reação aprovada
            }
            if (dano != null) dano.RegistrarImpacto(ponto, -transform.forward * Mathf.Min(v * 0.2f, 3f), pessoa);
        }
    }

    /// <summary>
    /// VEI-20 (NMJumpRollFromRoadVehicle): pular de veículo em movimento — herda a velocidade (limitada a 40 m/s), +3 m/s para
    /// cima e rola no chão depois de 1 s (Rolamento.cs, animação já aprovada).
    /// </summary>
    public static class SaltoDeVeiculo
    {
        public const float VelocidadeMax = 40f, Subida = 3f, TempoAteRolar = 1.0f, ReducaoGiroZ = 0.9f;

        /// <summary>Velocidade de saída do corpo a partir da velocidade do veículo.</summary>
        public static Vector3 VelocidadeSaida(Vector3 vVeiculo) => Vector3.ClampMagnitude(vVeiculo, VelocidadeMax) + Vector3.up * Subida;

        /// <summary>Agenda o rolamento (Rolamento.Comecar) TempoAteRolar s depois do salto.</summary>
        public static void RolarDepois(MonoBehaviour quem, Vector3 vVeiculo)
        {
            if (quem == null) return;
            quem.StartCoroutine(Rolar(quem, vVeiculo));
        }

        static System.Collections.IEnumerator Rolar(MonoBehaviour quem, Vector3 v)
        {
            yield return new WaitForSeconds(TempoAteRolar);
            var r = quem != null ? quem.GetComponent<PipaVerse.Rolamento>() : null;
            var h = v; h.y = 0f;
            if (r != null && h.sqrMagnitude > 0.01f) r.Comecar(h.normalized, Mathf.Min(h.magnitude, VelocidadeMax));
        }
    }
}

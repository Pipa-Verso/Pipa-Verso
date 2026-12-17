using System;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (réu): o réu no mundo — passa a física (<see cref="ReuFisica"/>) todo quadro com a mão e os pés do jogador e
    /// desenha a linha (todos os nós da simulação, segmentos de 20 cm: curva suave, largura de ~1,2 mm com mínimo de
    /// <see cref="ConfigReu.linhaPx"/> px na tela, como a linha da pipa) e a pedra (<see cref="PedraReu"/>) amarrada na ponta,
    /// pendurada pelo nó (a pedra aponta para a linha). Quem usa (Jogo, JogoReu.cs) decide alvo, começo e o que acontece no fim.
    /// </summary>
    public class ReuPipa : MonoBehaviour
    {
        /// <summary>A física do arremesso atual (nula antes do primeiro).</summary>
        public ReuFisica Fisica { get; private set; }
        /// <summary>Posição do osso da mão de onde a linha sai, e dos pés do jogador.</summary>
        public Func<Vector3> mao, pes;
        /// <summary>Mão esquerda (onde fica a meada, animação aprovada: ela tira a meada do bolso esquerdo e segura até o q45 do arremesso).</summary>
        public Func<Vector3> maoEsq;
        /// <summary>Giro da mão esquerda relativo ao repouso, e o eixo do canal dela no repouso (a meada fica com o X nele).</summary>
        public Func<Quaternion> giroMaoEsq;
        public Func<Vector3> eixoMeada;
        /// <summary>Chamado depois de cada passo da física (o jogo puxa a pipa, confere cancelamento e o fim).</summary>
        public Action<ReuPipa> aoPasso;
        /// <summary>Câmera para a largura mínima da linha na tela (nula = Camera.main).</summary>
        public Camera camara;

        ConfigReu cfg;
        LineRenderer linha;
        Transform pedra;
        MeshRenderer rPedra;
        Vector3[] pts = new Vector3[0];
        readonly AnimationCurve curva = new AnimationCurve();
        Keyframe[] chaves;
        const int AMOSTRAS_LARGURA = 12;
        float giroPedra;
        // meada (as voltas de linha, Ø 6,8 cm) na mão esquerda; no q45 do arremesso cai no chão e a linha corre dela
        Transform meada; MeshRenderer rMeada; LineRenderer linhaMeada;
        Vector3 meadaVel; bool meadaSolta, meadaNoChao;
        static Mesh malhaMeada;
        bool pedraAprovada, meadaAprovada;

        /// <summary>Copia malha e materiais do prefab aprovado (Resources) para o objeto; falso/sem malha = usa o procedural.</summary>
        bool ModeloAprovado(string caminho, GameObject destino, MeshRenderer mr, out bool usou)
        {
            usou = false;
            var pf = Resources.Load<GameObject>(caminho);
            if (pf == null) return false;
            var mf = pf.GetComponentInChildren<MeshFilter>(true); var r0 = pf.GetComponentInChildren<MeshRenderer>(true);
            if (mf == null || mf.sharedMesh == null || r0 == null) return false;
            destino.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            mr.sharedMaterials = r0.sharedMaterials;
            usou = true;
            if (caminho.EndsWith("pedra")) pedraAprovada = true;
            return true;
        }

        public static ReuPipa Criar(ConfigReu cfg)
        {
            var go = new GameObject("Reu");
            var r = go.AddComponent<ReuPipa>();
            r.Montar(cfg);
            return r;
        }

        void Montar(ConfigReu c)
        {
            cfg = c;
            var lo = new GameObject("LinhaReu");
            lo.transform.SetParent(transform, false);
            lo.layer = Tri.CamadaPipa;
            linha = lo.AddComponent<LineRenderer>();
            linha.useWorldSpace = true;
            linha.widthMultiplier = 1f;
            linha.numCapVertices = 0;
            linha.alignment = LineAlignment.View;
            linha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            linha.receiveShadows = false;
            linha.material = MateriaisBase.Unlit(cfg.corLinha, true);
            linha.startColor = linha.endColor = cfg.corLinha;
            var po = new GameObject("PedraReu", typeof(MeshFilter), typeof(MeshRenderer));
            po.transform.SetParent(transform, false);
            po.layer = Tri.CamadaPipa;
            rPedra = po.GetComponent<MeshRenderer>();
            // a pedra aprovada do 2B (seixo de ~3 cm, textura assada), se o prefab estiver instalado; senão a procedural
            if (!ModeloAprovado("Reu/reu_pedra", po, rPedra, out bool usouPedra) || !usouPedra)
            {
                po.GetComponent<MeshFilter>().sharedMesh = PedraReu.Malha();
                rPedra.sharedMaterial = PedraReu.MaterialPedra();
            }
            rPedra.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
            pedra = po.transform;
            pedra.localScale = pedraAprovada ? Vector3.one : Vector3.one * cfg.raioPedra;
            giroPedra = UnityEngine.Random.Range(0f, 360f);
            var mo = new GameObject("MeadaReu", typeof(MeshFilter), typeof(MeshRenderer));
            mo.transform.SetParent(transform, false);
            mo.layer = Tri.CamadaPipa;
            rMeada = mo.GetComponent<MeshRenderer>();
            if (!ModeloAprovado("Reu/reu_meada", mo, rMeada, out meadaAprovada) || !meadaAprovada)
            {
                mo.GetComponent<MeshFilter>().sharedMesh = MalhaMeada(cfg.raioMeada);
                rMeada.sharedMaterial = MateriaisBase.Lit(new Color(cfg.corLinha.r, cfg.corLinha.g, cfg.corLinha.b), 0.12f);
            }
            meada = mo.transform;
            var lm = new GameObject("LinhaMeada");
            lm.transform.SetParent(transform, false);
            lm.layer = Tri.CamadaPipa;
            linhaMeada = lm.AddComponent<LineRenderer>();
            linhaMeada.useWorldSpace = true; linhaMeada.positionCount = 2; linhaMeada.numCapVertices = 0; linhaMeada.alignment = LineAlignment.View;
            linhaMeada.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; linhaMeada.receiveShadows = false;
            linhaMeada.sharedMaterial = linha.sharedMaterial; linhaMeada.startColor = linhaMeada.endColor = cfg.corLinha;
            Mostrar(false);
        }

        /// <summary>Física nova para um arremesso (a anterior, se houver, é descartada).</summary>
        public ReuFisica Novo(int semente)
        {
            Fisica = new ReuFisica(cfg, semente);
            if (pts.Length != Fisica.N) pts = new Vector3[Fisica.N];
            linha.positionCount = Fisica.N;
            meadaSolta = meadaNoChao = false; meadaVel = Vector3.zero;
            return Fisica;
        }

        void Mostrar(bool v)
        {
            if (linha != null && linha.enabled != v) linha.enabled = v;
            if (rPedra != null && rPedra.enabled != v) rPedra.enabled = v;
            if (rMeada != null && rMeada.enabled != v) rMeada.enabled = v;
            if (linhaMeada != null && linhaMeada.enabled != v) linhaMeada.enabled = v;
        }

        void Update()
        {
            if (Fisica == null || !Fisica.Ativo || mao == null || pes == null) { Mostrar(false); return; }
            if (maoEsq != null) Fisica.MaoEsquerda = maoEsq();
            Fisica.Passo(Time.deltaTime, mao(), pes());
            aoPasso?.Invoke(this);
            Meada(Time.deltaTime);
            Desenhar();
        }

        /// <summary>Linha e pedra onde a física está agora (o teste em modo de edição chama direto).</summary>
        public void Desenhar()
        {
            if (Fisica == null || !Fisica.Ativo) { Mostrar(false); return; }
            Mostrar(true);
            var n = Fisica.nos; int N = Fisica.N;
            var p = n[N - 1];
            // a pedra pende do nó: o "alto" dela aponta para a linha (o primeiro nó a mais de 2 cm)
            var dir = Vector3.up;
            for (int i = N - 2; i >= 0; i--)
            {
                var d = n[i] - p;
                if (d.sqrMagnitude > 0.02f * 0.02f) { dir = d.normalized; break; }
            }
            pedra.SetPositionAndRotation(p, Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, giroPedra, 0f));
            Array.Copy(n, pts, N);
            pts[N - 1] = p + dir * (cfg.raioPedra * 0.78f);   // a linha amarra no alto da pedra
            linha.SetPositions(pts);
            Largura(pts, N);
            bool lv = Fisica.LinhaVisivel;
            if (linha.enabled != lv) linha.enabled = lv;
            // da meada até a pinça/mão direita passa a linha que ainda vai sair (antes do q20 está toda enrolada)
            if (linhaMeada.enabled != lv) linhaMeada.enabled = lv;
            if (lv) { linhaMeada.SetPosition(0, meada.position); linhaMeada.SetPosition(1, n[0]); linhaMeada.widthCurve = AnimationCurve.Constant(0f, 1f, linha.widthCurve.Evaluate(0f)); }
        }

        /// <summary>A meada: na mão esquerda (deitada no eixo da mão) até cair; caindo, gravidade e chão de verdade; no chão, deitada.</summary>
        public void Meada(float dt)
        {
            if (Fisica == null) return;
            var f = Fisica;
            if (f.MeadaNaMao && !meadaSolta)
            {
                var m = f.MaoEsquerda != Vector3.zero ? f.MaoEsquerda : f.Bolso();
                Quaternion rot;
                if (giroMaoEsq != null && eixoMeada != null)
                {
                    // modelo do 2B: X = eixo do canal da mão esquerda (repouso), girando com a mão
                    var x = eixoMeada().normalized; var y = Vector3.ProjectOnPlane(Vector3.up, x).normalized;
                    rot = giroMaoEsq() * Quaternion.LookRotation(Vector3.Cross(x, y), y);
                }
                else rot = Quaternion.LookRotation(f.Direita, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                meada.SetPositionAndRotation(m, meadaAprovada ? rot : rot * Quaternion.Euler(0f, 0f, 90f));
                return;
            }
            if (!meadaSolta) { meadaSolta = true; meadaVel = Vector3.zero; }
            if (meadaNoChao) return;
            meadaVel += Vector3.down * 9.81f * dt;
            var de = meada.position; var mov = meadaVel * dt; float L = mov.magnitude;
            float r = cfg.raioMeada;
            if (L > 1e-6f && Physics.SphereCast(de, r * 0.5f, mov / L, out var h, L, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
            {
                // deita no chão: o centro fica a meia grossura da volta acima da superfície
                meada.SetPositionAndRotation(h.point + h.normal * 0.007f, Quaternion.FromToRotation(Vector3.up, h.normal));
                meadaNoChao = true;
                return;
            }
            meada.position = de + mov;
        }

        /// <summary>Meada = toro (voltas de linha): 72 × 16 faixas (5° na volta grande), grossura 1,4 cm.</summary>
        static Mesh MalhaMeada(float raio)
        {
            if (malhaMeada != null) return malhaMeada;
            const int A = 72, B = 16; float R = raio - 0.007f, rr = 0.007f;
            var v = new Vector3[(A + 1) * (B + 1)]; var nn = new Vector3[v.Length]; var uv = new Vector2[v.Length];
            for (int i = 0; i <= A; i++)
                for (int j = 0; j <= B; j++)
                {
                    float a = 2f * Mathf.PI * i / A, b = 2f * Mathf.PI * j / B;
                    var c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var nrm = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    // voltas de linha: leve ondulação a cada volta (não é anel liso)
                    float onda = 1f + 0.06f * Mathf.Sin(a * 37f + b * 2f);
                    v[i * (B + 1) + j] = c * R + nrm * (rr * onda);
                    nn[i * (B + 1) + j] = nrm; uv[i * (B + 1) + j] = new Vector2(i / (float)A, j / (float)B);
                }
            var t = new int[A * B * 6]; int k = 0;
            for (int i = 0; i < A; i++)
                for (int j = 0; j < B; j++)
                {
                    int i0 = i * (B + 1) + j, i1 = i0 + 1, i2 = i0 + B + 1, i3 = i2 + 1;
                    t[k++] = i0; t[k++] = i1; t[k++] = i2; t[k++] = i1; t[k++] = i3; t[k++] = i2;
                }
            malhaMeada = new Mesh { name = "MeadaReu", vertices = v, normals = nn, uv = uv, triangles = t };
            malhaMeada.RecalculateBounds();
            return malhaMeada;
        }

        /// <summary>Largura real da linha (2 × raio), mas nunca menos que <see cref="ConfigReu.linhaPx"/> px na tela.</summary>
        void Largura(Vector3[] p, int N)
        {
            var cam = camara != null ? camara : Camera.main;
            float real = cfg.raioLinha * 2f;
            if (cam == null) { linha.widthCurve = AnimationCurve.Constant(0f, 1f, real); return; }
            if (chaves == null) chaves = new Keyframe[AMOSTRAS_LARGURA];
            float k = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, cam.pixelHeight) * cfg.linhaPx;
            var c = cam.transform.position; var f = cam.transform.forward;
            for (int i = 0; i < AMOSTRAS_LARGURA; i++)
            {
                float s = i / (float)(AMOSTRAS_LARGURA - 1);
                int idx = Mathf.Clamp(Mathf.RoundToInt(s * (N - 1)), 0, N - 1);
                float z = Mathf.Max(0.05f, Vector3.Dot(p[idx] - c, f));
                chaves[i] = new Keyframe(s, Mathf.Max(real, k * z));
            }
            for (int i = 0; i < AMOSTRAS_LARGURA; i++)
            {
                float si = i > 0 ? (chaves[i].value - chaves[i - 1].value) / (chaves[i].time - chaves[i - 1].time) : 0f;
                float so = i < AMOSTRAS_LARGURA - 1 ? (chaves[i + 1].value - chaves[i].value) / (chaves[i + 1].time - chaves[i].time) : si;
                if (i == 0) si = so;
                chaves[i].inTangent = si; chaves[i].outTangent = so;
            }
            curva.keys = chaves;
            linha.widthCurve = curva;
        }
    }
}

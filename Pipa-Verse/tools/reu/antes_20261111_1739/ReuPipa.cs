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
            po.GetComponent<MeshFilter>().sharedMesh = PedraReu.Malha();
            rPedra = po.GetComponent<MeshRenderer>();
            rPedra.sharedMaterial = PedraReu.MaterialPedra();
            rPedra.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            pedra = po.transform;
            pedra.localScale = Vector3.one * cfg.raioPedra;
            giroPedra = UnityEngine.Random.Range(0f, 360f);
            Mostrar(false);
        }

        /// <summary>Física nova para um arremesso (a anterior, se houver, é descartada).</summary>
        public ReuFisica Novo(int semente)
        {
            Fisica = new ReuFisica(cfg, semente);
            if (pts.Length != Fisica.N) pts = new Vector3[Fisica.N];
            linha.positionCount = Fisica.N;
            return Fisica;
        }

        void Mostrar(bool v)
        {
            if (linha != null && linha.enabled != v) linha.enabled = v;
            if (rPedra != null && rPedra.enabled != v) rPedra.enabled = v;
        }

        void Update()
        {
            if (Fisica == null || !Fisica.Ativo || mao == null || pes == null) { Mostrar(false); return; }
            Fisica.Passo(Time.deltaTime, mao(), pes());
            aoPasso?.Invoke(this);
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

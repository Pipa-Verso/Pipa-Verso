using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>VEI-21: janelas (fase normalizada 0–1 da animação) em que a porta abre/fecha, por grupo de animação (bloco "^").</summary>
    [System.Serializable]
    public struct GrupoEmbarque
    {
        public int grupo;
        public string nome;
        public float tempoEntrar, tempoPularFora, tempoSair, tempoArrancado, tempoCair;   // GetInTime, JumpOutTime, GetOutTime, JkdOutTime, FallTime
        public Vector2 abrePorFora;     // entrar: abre de fora (inferido = mesma janela do "sair abre")
        public Vector2 fechaPorDentro;  // depois de entrar
        public Vector2 abrePorDentro;   // para sair
        public Vector2 sairAbre;        // porta (sair) abre
        public Vector2 fechaPorFora;    // depois de sair
        public bool naoFechaDepoisDeEntrar;   // flag 2 (ônibus: porta pneumática)
        public bool animCaminhao, portaTrancadaEspecial;   // flag 8 / 32 (caminhão)

        public static readonly GrupoEmbarque[] Tabela =
        {
            new GrupoEmbarque { grupo = 0, nome = "carro padrão", tempoEntrar = 0.5f, tempoPularFora = 0f, tempoSair = -0.5f, tempoArrancado = -0.3f, tempoCair = 0.3f,
                abrePorFora = new Vector2(0.41f, 0.80f), fechaPorDentro = new Vector2(0.30f, 0.45f), abrePorDentro = new Vector2(0.06f, 0.43f), sairAbre = new Vector2(0.41f, 0.80f), fechaPorFora = new Vector2(0.20f, 0.43f) },
            new GrupoEmbarque { grupo = 2, nome = "caminhão", tempoEntrar = 0.5f, tempoPularFora = 0f, tempoSair = -0.5f, tempoArrancado = -0.3f, tempoCair = 0.3f,
                abrePorFora = new Vector2(0.41f, 0.80f), fechaPorDentro = new Vector2(0.30f, 0.45f), abrePorDentro = new Vector2(0.06f, 0.43f), sairAbre = new Vector2(0.41f, 0.80f), fechaPorFora = new Vector2(0.03f, 0.23f),
                animCaminhao = true, portaTrancadaEspecial = true },
            new GrupoEmbarque { grupo = 16, nome = "ônibus", tempoEntrar = 0.5f, tempoPularFora = 0f, tempoSair = -0.5f, tempoArrancado = -0.3f, tempoCair = 0.3f,
                abrePorFora = new Vector2(0.41f, 0.80f), fechaPorDentro = new Vector2(0.30f, 0.45f), abrePorDentro = new Vector2(0.06f, 0.43f), sairAbre = new Vector2(0.41f, 0.80f), fechaPorFora = new Vector2(0.10f, 0.23f),
                naoFechaDepoisDeEntrar = true },
        };

        public static GrupoEmbarque De(int grupo) { foreach (var g in Tabela) if (g.grupo == grupo) return g; return Tabela[0]; }
    }

    /// <summary>
    /// VEI-21: porta guiada pela FASE da animação do personagem (normalizedTime), nas janelas do grupo — em vez de abrir a
    /// porta e depois animar (acaba a mão atravessando a porta). Gancho: ainda não há animação aprovada de entrar/sair do carro;
    /// quem tocar a animação chama <see cref="Atualizar"/> com a fase e o normalizedTime.
    /// </summary>
    public class PortaVeiculo : MonoBehaviour
    {
        public enum Fase { Entrando, Saindo }
        [Tooltip("Dobradiça da porta (gira em torno do próprio eixo vertical)")] public Transform porta;
        public Vector3 eixoLocal = Vector3.up;
        [Tooltip("Abertura máxima (°); negativo abre para o outro lado")] public float anguloAberta = 65f;
        [Tooltip("Grupo de animação (FichaVeiculo.grupoAnimacao): 0 carro, 2 caminhão, 16 ônibus")] public int grupo = 0;
        Quaternion fechada; bool pronto;

        void Start() { if (porta != null) { fechada = porta.localRotation; pronto = true; } }

        /// <summary>Abertura 0..1 da porta para a fase e o tempo normalizado (0..1) da animação do personagem.</summary>
        public static float Abertura(GrupoEmbarque g, Fase f, float t)
        {
            t = Mathf.Clamp01(t);
            if (f == Fase.Entrando)
            {
                float abre = Janela(g.abrePorFora, t);
                if (g.naoFechaDepoisDeEntrar) return abre;
                // a porta fecha (por dentro) depois de aberta: só começa a fechar depois que terminou de abrir
                return t <= g.abrePorFora.y ? abre : 1f - Janela(new Vector2(Mathf.Max(g.fechaPorDentro.x, g.abrePorFora.y), Mathf.Max(g.fechaPorDentro.y, g.abrePorFora.y + 0.05f)), t);
            }
            float a = Janela(g.abrePorDentro, t);
            return t <= g.abrePorDentro.y ? a : 1f - Janela(new Vector2(Mathf.Max(g.fechaPorFora.x, g.abrePorDentro.y), Mathf.Max(g.fechaPorFora.y, g.abrePorDentro.y + 0.05f)), t);
        }

        static float Janela(Vector2 j, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(j.x, j.y, t));

        public void Atualizar(Fase f, float normalizedTime)
        {
            if (!pronto) return;
            float a = Abertura(GrupoEmbarque.De(grupo), f, normalizedTime);
            porta.localRotation = fechada * Quaternion.AngleAxis(anguloAberta * a, eixoLocal);
        }

        /// <summary>Atalho para quem usa Animator: lê o normalizedTime da camada.</summary>
        public void Atualizar(Fase f, Animator anim, int camada = 0)
        {
            if (anim == null) return;
            Atualizar(f, Mathf.Repeat(anim.GetCurrentAnimatorStateInfo(camada).normalizedTime, 1.0001f));
        }
    }

    /// <summary>VEI-23: ponto de embarque com direção (VehicleExtras.dat: X Y Z HEADING), por veículo.</summary>
    [System.Serializable]
    public class PontoEmbarque
    {
        public string nome = "Porta";
        public Vector3 posicaoLocal;
        [Tooltip("Direção de quem entra (graus em torno de Y, no espaço do veículo)")] public float direcao;
        [Tooltip("Índice da PortaVeiculo deste ponto (−1 = sem porta)")] public int porta = -1;
        [System.NonSerialized] public GameObject ocupadoPor;
    }

    /// <summary>
    /// VEI-23: lista de pontos de embarque. O NPC/jogador pede o ponto livre mais próximo, anda até ele pelo NavMesh, gira para
    /// a direção e toca a animação — acaba gente entrando "de lado" ou atravessando a lataria.
    /// Vazio: cria padrão pelo BoxCollider (carro: 2 portas da frente; ônibus: porta dianteira direita e a do meio).
    /// Exemplo do IV (Dinghy): (−1,58; −2,02; 0,66; 1,57 rad) e (1,56; −1,99; 0,66; 4,71 rad).
    /// </summary>
    public class PontosEmbarque : MonoBehaviour
    {
        public const float NavMaxMudancaAltura = 1.0f, NavMinDistZ = 0.75f;   // NAV_MAXHEIGHTCHANGE / NAV_MINZDIST
        public List<PontoEmbarque> pontos = new List<PontoEmbarque>();
        [Tooltip("Afastamento do ponto para fora da lataria (m)")] public float afastar = 0.45f;

        void Awake() { if (pontos.Count == 0) CriarPadrao(); }

        public void CriarPadrao()
        {
            var bc = GetComponent<BoxCollider>(); if (bc == null) return;
            Vector3 c = bc.center, h = bc.size * 0.5f;
            bool onibus = name.IndexOf("onibus", System.StringComparison.OrdinalIgnoreCase) >= 0 || h.z > 4f;
            if (onibus)
            {
                // Brasil: portas do lado direito; quem entra olha para a esquerda (−90°)
                pontos.Add(new PontoEmbarque { nome = "Porta dianteira", posicaoLocal = new Vector3(h.x + afastar, 0f, c.z + h.z - 1.2f), direcao = -90f, porta = 0 });
                pontos.Add(new PontoEmbarque { nome = "Porta do meio", posicaoLocal = new Vector3(h.x + afastar, 0f, c.z), direcao = -90f, porta = 1 });
            }
            else
            {
                float z = c.z + h.z * 0.15f;
                pontos.Add(new PontoEmbarque { nome = "Motorista", posicaoLocal = new Vector3(-h.x - afastar, 0f, z), direcao = 90f, porta = 0 });
                pontos.Add(new PontoEmbarque { nome = "Carona", posicaoLocal = new Vector3(h.x + afastar, 0f, z), direcao = -90f, porta = 1 });
            }
        }

        /// <summary>Ponto livre mais perto de "de" (mundo). false se todos ocupados.</summary>
        public bool MaisProximoLivre(Vector3 de, out PontoEmbarque ponto, out Vector3 posicao, out Quaternion rotacao)
        {
            ponto = null; posicao = default; rotacao = default; float melhor = float.MaxValue;
            foreach (var p in pontos)
            {
                if (p.ocupadoPor != null) continue;
                var w = transform.TransformPoint(p.posicaoLocal);
                float d = (w - de).sqrMagnitude; if (d >= melhor) continue;
                melhor = d; ponto = p; posicao = w; rotacao = transform.rotation * Quaternion.Euler(0f, p.direcao, 0f);
            }
            return ponto != null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            foreach (var p in pontos)
            {
                var w = transform.TransformPoint(p.posicaoLocal);
                Gizmos.DrawWireSphere(w, 0.2f);
                Gizmos.DrawRay(w, transform.rotation * Quaternion.Euler(0f, p.direcao, 0f) * Vector3.forward * 0.6f);
            }
        }
    }
}

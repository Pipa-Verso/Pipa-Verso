using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-07 — Reação a golpe (soco/taco) e tiro. Origem: GTA IV taskParams.txt:
    // NMFlinch padrão: rigidez 12.0, inclinar para longe 0.2, arquear as costas −0.55, mãos à frente 0.15 m, 3–8 passos, 1 000–2 000 ms.
    // NMFlinch MELEE: inclinar 0.3, costas −0.3, 1 000–1 500 ms. Passiva: 2–5 passos, 200–900 ms.
    // NMShot_Standing MELEE: sem inclinação, sem giro. MELEE_BASEBALL: giro de choque 90–220 °/s, decaimento 2.0.
    // Tiro padrão: giro 40–80, olhar o ferimento 0.10–0.75 s e o atirador 0.75–1.5 s.
    // Aqui: recuo da raiz (passos), giro do tronco (valor que decai) e para onde/quando olhar — tudo como SAÍDA para a camada
    // de animação/IK da luta (clipes aprovados). Sem ragdoll e sem pose inventada.
    public enum TipoGolpeRecebido { Soco, GolpeForte, Taco, Tiro, Passivo }

    [Serializable]
    public class PerfilReacao
    {
        public string nome;
        public Vector2Int passos;          // min–max
        public Vector2 duracaoMs;          // tempo inclinado
        public float inclinarLonge;        // fração (0.2 / 0.3)
        public float arquearCostas;        // −0.55 / −0.3
        public float maosFrente;           // m
        public Vector2 giroGrausSeg;       // 0 = sem giro
        public float decaimentoGiro;       // 1/s
        public Vector2 olharFerimento;     // s
        public Vector2 olharAgressor;      // s
        public PerfilReacao(string n, int p0, int p1, float d0, float d1, float incl, float costas, float maos, float g0, float g1, float dec, float of0, float of1, float oa0, float oa1)
        { nome = n; passos = new Vector2Int(p0, p1); duracaoMs = new Vector2(d0, d1); inclinarLonge = incl; arquearCostas = costas; maosFrente = maos; giroGrausSeg = new Vector2(g0, g1); decaimentoGiro = dec; olharFerimento = new Vector2(of0, of1); olharAgressor = new Vector2(oa0, oa1); }
    }

    public class ReacaoGolpeRecuo : MonoBehaviour
    {
        [Tooltip("Soco: NMFlinch MELEE (passos limitados a 1–3, pedido do estudo para a luta).")]
        public PerfilReacao soco = new PerfilReacao("soco", 1, 3, 1000, 1500, 0.3f, -0.3f, 0.15f, 0, 0, 2f, 0f, 0f, 0.75f, 1.5f);
        [Tooltip("Golpe forte (circular/chute): MELEE_BASEBALL giro 90–220 °/s, decaimento 2.0.")]
        public PerfilReacao golpeForte = new PerfilReacao("golpe_forte", 1, 3, 1000, 1500, 0.3f, -0.3f, 0.15f, 90, 220, 2f, 0f, 0f, 0.75f, 1.5f);
        [Tooltip("Taco: MELEE_BASEBALL.")]
        public PerfilReacao taco = new PerfilReacao("taco", 2, 4, 1000, 2000, 0.3f, -0.3f, 0.15f, 90, 220, 2f, 0f, 0f, 0.75f, 1.5f);
        [Tooltip("Tiro: NMShot padrão giro 40–80, olha o ferimento 0.10–0.75 s e o atirador 0.75–1.5 s.")]
        public PerfilReacao tiro = new PerfilReacao("tiro", 1, 3, 1000, 2000, 0.2f, -0.55f, 0.15f, 40, 80, 2f, 0.10f, 0.75f, 0.75f, 1.5f);
        [Tooltip("Passiva (NMFlinch passivo): 2–5 passos, 200–900 ms.")]
        public PerfilReacao passivo = new PerfilReacao("passivo", 2, 5, 200, 900, 0.2f, -0.55f, 0.15f, 0, 0, 2f, 0f, 0f, 0.75f, 1.5f);
        [Header("Raiz")]
        [Tooltip("Tamanho de cada passo de recuo (m).")] public float passo = 0.22f;
        [Tooltip("Ouvir EventosUrbanos (LevouGolpe/LevouTiro com vítima = este objeto).")] public bool escutarEventos = true;

        // saídas para a animação/IK
        public bool Reagindo => Time.time < fimReacao;
        public PerfilReacao PerfilAtual { get; private set; }
        /// <summary>Peso 0–1 da inclinação (sobe rápido, desce até o fim da duração).</summary>
        public float PesoInclinacao { get; private set; }
        /// <summary>Giro acumulado do tronco (graus, + = horário visto de cima). Decai a zero.</summary>
        public float GiroTronco { get; private set; }
        public bool OlharAtivo => Time.time < olharAte && Time.time >= olharDe;
        public Vector3 PontoOlhar { get; private set; }
        public Vector3 DirecaoRecuo { get; private set; }
        public event Action<TipoGolpeRecebido> AoReagir;

        float fimReacao, inicio, duracao, velGiro, olharDe, olharAte, recuoRestante;
        CharacterController cc; Transform agressor;

        void Awake() { cc = GetComponent<CharacterController>(); }
        void OnEnable() { if (escutarEventos) EventosUrbanos.AoAnunciar += AoEvento; }
        void OnDisable() { EventosUrbanos.AoAnunciar -= AoEvento; }

        void AoEvento(EventoUrbano e)
        {
            if (e.vitima != gameObject) return;
            var dir = e.autor != null ? (transform.position - e.autor.transform.position) : -transform.forward;
            if (e.tipo == TipoEvento.LevouGolpe) Receber(TipoGolpeRecebido.Soco, dir, e.autor != null ? e.autor.transform : null);
            else if (e.tipo == TipoEvento.LevouTiro) Receber(TipoGolpeRecebido.Tiro, dir, e.autor != null ? e.autor.transform : null);
        }

        PerfilReacao Perfil(TipoGolpeRecebido t) => t switch
        {
            TipoGolpeRecebido.GolpeForte => golpeForte, TipoGolpeRecebido.Taco => taco, TipoGolpeRecebido.Tiro => tiro,
            TipoGolpeRecebido.Passivo => passivo, _ => soco
        };

        /// <summary>Recebe o golpe. direcao = para onde o golpe empurra (do agressor para a vítima).</summary>
        public void Receber(TipoGolpeRecebido tipo, Vector3 direcao, Transform deQuem = null)
        {
            var p = Perfil(tipo); PerfilAtual = p; agressor = deQuem;
            direcao.y = 0f; DirecaoRecuo = direcao.sqrMagnitude > 1e-4f ? direcao.normalized : -transform.forward;
            inicio = Time.time;
            duracao = UnityEngine.Random.Range(p.duracaoMs.x, p.duracaoMs.y) / 1000f * PipaVerse.GTA4.RitmoLuta.MultDuracaoRecuo;
            fimReacao = inicio + duracao;
            recuoRestante = UnityEngine.Random.Range(p.passos.x, p.passos.y + 1) * passo;
            float g = p.giroGrausSeg.y > 0f ? UnityEngine.Random.Range(p.giroGrausSeg.x, p.giroGrausSeg.y) : 0f;
            // gira para o lado do golpe (golpe vindo da esquerda gira o tronco para a direita)
            float lado = Mathf.Sign(Vector3.Dot(Vector3.Cross(transform.forward, DirecaoRecuo), Vector3.up));
            velGiro = g * (lado == 0f ? 1f : lado);
            // olhar: primeiro o ferimento, depois o agressor
            float of = p.olharFerimento.y > 0f ? UnityEngine.Random.Range(p.olharFerimento.x, p.olharFerimento.y) : 0f;
            olharDe = inicio + of;
            olharAte = olharDe + UnityEngine.Random.Range(p.olharAgressor.x, p.olharAgressor.y);
            AoReagir?.Invoke(tipo);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            // giro do tronco: integra a velocidade e decai (decaimento 2.0 → ~0,5 s)
            if (Mathf.Abs(velGiro) > 0.01f || Mathf.Abs(GiroTronco) > 0.01f)
            {
                GiroTronco += velGiro * dt;
                float k = Mathf.Exp(-(PerfilAtual != null ? PerfilAtual.decaimentoGiro : 2f) * dt);
                velGiro *= k * k;                      // a velocidade some primeiro
                GiroTronco *= k;                       // depois o corpo volta
                GiroTronco = Mathf.Clamp(GiroTronco, -60f, 60f);   // nunca torce além do que a coluna permite (LEI)
            }
            if (!Reagindo) { PesoInclinacao = Mathf.MoveTowards(PesoInclinacao, 0f, dt * 3f); return; }
            float u = (Time.time - inicio) / Mathf.Max(0.05f, duracao);
            PesoInclinacao = u < 0.15f ? u / 0.15f : 1f - (u - 0.15f) / 0.85f;
            if (agressor != null) PontoOlhar = agressor.position + Vector3.up * 1.6f;
            if (recuoRestante > 0f)
            {
                float d = Mathf.Min(recuoRestante, dt * passo / (0.28f * PipaVerse.GTA4.RitmoLuta.MultDuracaoRecuo));
                recuoRestante -= d;
                var m = DirecaoRecuo * d;
                if (cc != null && cc.enabled) cc.Move(m + Vector3.down * 0.05f); else transform.position += m;
            }
        }
    }
}

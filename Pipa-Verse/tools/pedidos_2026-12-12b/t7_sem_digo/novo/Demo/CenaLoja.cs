using System;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Cortina do provador: o pivô fica na ponta da parede e a malha franzida se estende
    /// para −X; aberta, ela se recolhe (escala X pequena); fechada, cobre a frente toda.
    /// </summary>
    public class Cortina : MonoBehaviour
    {
        /// <summary>escala X quando aberta (recolhida junto à parede)</summary>
        public float aberta = 0.18f;
        /// <summary>velocidade de abrir/fechar (escala por segundo)</summary>
        public float velocidade = 2.6f;
        float alvo, atual, balanco;

        void Awake()
        {
            atual = alvo = transform.localScale.x;
        }

        public void Abrir(bool v) => alvo = v ? aberta : 1f;

        /// <summary>O tecido balança por alguns segundos (alguém trocando de roupa lá dentro).</summary>
        public void Balancar(float segundos) => balanco = Mathf.Max(balanco, segundos);

        void Update()
        {
            float dt = Time.deltaTime;
            atual = Mathf.MoveTowards(atual, alvo, dt * velocidade);
            balanco = Mathf.Max(0f, balanco - dt);
            float onda = balanco > 0f ? Mathf.Sin(Time.time * 13f) * Mathf.Min(1f, balanco) : 0f;
            transform.localScale = new Vector3(atual * (1f + onda * 0.015f), 1f, 1f + onda * 0.9f);
        }
    }

    /// <summary>
    /// Objeto seguro na mão do corpo visível (pipa ou carretel na loja de pipas). Roda depois
    /// do espelho do avatar Genies, para acompanhar a mão já na pose final do quadro.
    /// A pipa fica em pé, com a face virada para a frente do jogador, presa pela vareta.
    /// </summary>
    [DefaultExecutionOrder(21000)]
    public class SeguirMao : MonoBehaviour
    {
        Func<Transform> mao;
        Func<Vector3> frente;
        bool carretel;
        Vector3 escalaFinal;
        float t0;

        /// <summary>altura: tamanho final (m) no eixo vertical do objeto.</summary>
        public void Configurar(Func<Transform> mao, Func<Vector3> frente, float altura, bool carretel)
        {
            this.mao = mao;
            this.frente = frente;
            this.carretel = carretel;
            transform.rotation = Quaternion.identity;
            var rs = GetComponentsInChildren<Renderer>(true);
            float h = 1f;
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                h = Mathf.Max(b.size.y, 1e-3f);
            }
            escalaFinal = transform.localScale * (altura / h);
            transform.localScale = escalaFinal * 0.01f;
            t0 = Time.time;
            LateUpdate();
        }

        void LateUpdate()
        {
            var m = mao?.Invoke();
            if (m == null) return;
            var f = frente();
            f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            f.Normalize();
            // aparece com um pequeno "pop" (cresce, passa um pouco e assenta)
            float k = Mathf.Clamp01((Time.time - t0) / 0.25f);
            float s = k < 1f ? Mathf.SmoothStep(0f, 1f, k) * (1f + 0.12f * Mathf.Sin(k * Mathf.PI)) : 1f;
            transform.localScale = escalaFinal * Mathf.Max(s, 0.01f);
            if (carretel)
            {
                transform.SetPositionAndRotation(m.position, Quaternion.LookRotation(f));
                return;
            }
            // Losango em pé, ao lado do ombro. A ponta de baixo fica na mão;
            // o centro sai para o lado o bastante para o rosto ficar livre.
            var lado = Vector3.Cross(Vector3.up, f);
            var rot = Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(4f, 0f, 8f);
            transform.rotation = rot;
            Transform finger = null;
            foreach (var child in m.GetComponentsInChildren<Transform>())
                if (child.name.Contains("Middle") && child != m) { finger = child; break; }
            var palm = finger != null ? Vector3.Lerp(m.position, finger.position, 0.8f)
                                      : m.position + (m.position - m.parent.position).normalized * 0.065f;
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { transform.position = palm + lado * 0.35f; return; }
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float meia = Mathf.Max(b.size.x, b.size.z) * 0.5f;
            var centro = palm + lado * (meia + 0.28f);
            // A ponta de cima fica na mão. O losango pende, e não cobre o rosto.
            transform.position += new Vector3(centro.x - b.center.x, palm.y - 0.04f - b.max.y, centro.z - b.center.z);
        }
    }

    /// <summary>
    /// Pernas de quem está sentado numa cadeira: o quadril já está no assento; aqui as pernas
    /// passam POR CIMA da borda da frente, sem atravessar a cadeira. Se a coxa alcança a borda,
    /// o joelho fica logo depois dela e a canela pende na frente; se a coxa é curta (criança em
    /// cadeira alta), a perna estica por cima da borda. IK de dois ossos, joelho para cima/frente.
    /// Roda depois da pose (e do espelho do avatar Genies).
    /// </summary>
    [DefaultExecutionOrder(20030)]
    public class PernasSentadas : MonoBehaviour
    {
        public Transform coxaE, joelhoE, peE, coxaD, joelhoD, peD;
        /// <summary>frente de quem está sentado (horizontal)</summary>
        public Vector3 frente;
        /// <summary>posição da borda da frente do assento ao longo de <see cref="frente"/></summary>
        public float borda;
        /// <summary>altura do assento na borda</summary>
        public float alturaBorda;
        /// <summary>altura do chão</summary>
        public float chao;
        public bool ativo;
        float peso;

        /// <summary>
        /// Pêndulo de cada canela em volta do joelho: ângulo (rad, + para a frente) e velocidade.
        /// Gravidade + amortecimento dos músculos + um chute de vez em quando (a criança balança
        /// as pernas esperando), cada perna no seu tempo. Para trás, trava antes da cadeira.
        /// </summary>
        class Pendulo { public float ang, vel, proximo; }
        readonly Pendulo pE = new Pendulo { proximo = 0.8f }, pD = new Pendulo { proximo = 2.1f };
        float relogio;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            peso = Mathf.MoveTowards(peso, ativo ? 1f : 0f, dt * 4f);
            if (peso <= 0f || coxaE == null || coxaD == null) return;
            relogio += dt;
            Perna(coxaE, joelhoE, peE, pE, dt);
            Perna(coxaD, joelhoD, peD, pD, dt);
        }

        void Balancar(Pendulo p, float comprimento, float dt)
        {
            // chute: quase sempre para a frente, força variada
            if (relogio >= p.proximo)
            {
                p.vel += UnityEngine.Random.Range(1.8f, 3.6f) * (UnityEngine.Random.value < 0.8f ? 1f : -0.6f);
                p.proximo = relogio + UnityEngine.Random.Range(1.4f, 3.8f);
            }
            float g = 9.81f / Mathf.Max(0.15f, comprimento);
            // passos pequenos (estável com quadros longos)
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 8);
            float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                float acel = -g * Mathf.Sin(p.ang) - 1.6f * p.vel;
                p.vel += acel * h;
                p.ang += p.vel * h;
            }
            // para trás bate na frente da cadeira: para ali (pouco quique); para a frente, até ~70°
            const float tras = 0.05f, frenteMax = 1.2f;
            if (p.ang < tras) { p.ang = tras; if (p.vel < 0f) p.vel = -p.vel * 0.15f; }
            if (p.ang > frenteMax) { p.ang = frenteMax; if (p.vel > 0f) p.vel = 0f; }
        }

        void Perna(Transform coxa, Transform joelho, Transform pe, Pendulo pend, float dt)
        {
            if (joelho == null || pe == null) return;
            var f = frente;
            var baixo = Vector3.down;
            var direita = Vector3.Cross(Vector3.up, f);
            float l1 = Vector3.Distance(coxa.position, joelho.position);
            float l2 = Vector3.Distance(joelho.position, pe.position);
            var h = coxa.position;
            // borda do assento sob esta perna, com a espessura da coxa por cima (~6 cm)
            var e = h + f * (borda - Vector3.Dot(h, f));
            e.y = alturaBorda + 0.06f;
            var paraBorda = e - h;
            Vector3 joelhoAlvo, peAlvo;
            Balancar(pend, l2, dt);
            if (paraBorda.magnitude <= l1)
            {
                // a coxa passa da borda: joelho adiante dela, canela pendurada balançando (pêndulo)
                joelhoAlvo = h + paraBorda.normalized * l1;
                var canela = Quaternion.AngleAxis(-pend.ang * Mathf.Rad2Deg, direita) * baixo;
                peAlvo = joelhoAlvo + canela * l2;
            }
            else
            {
                // coxa curta: a perna vai por cima da borda e desce depois dela; balança menos
                joelhoAlvo = h + paraBorda.normalized * l1;
                var alem = e + f * 0.12f + baixo * 0.1f;
                var basica = (alem - joelhoAlvo).normalized;
                var canela = Quaternion.AngleAxis(-(pend.ang - 0.05f) * 0.5f * Mathf.Rad2Deg, direita) * basica;
                peAlvo = joelhoAlvo + canela * l2;
            }
            // nunca abaixo do chão
            if (peAlvo.y < chao + 0.04f) peAlvo.y = chao + 0.04f;
            var dica = joelhoAlvo + Vector3.up * 0.15f + f * 0.1f;
            var rotPe = pe.rotation;
            IK.DoisOssos(coxa, joelho, pe, peAlvo, dica, peso);
            pe.rotation = rotPe;
        }
    }
}

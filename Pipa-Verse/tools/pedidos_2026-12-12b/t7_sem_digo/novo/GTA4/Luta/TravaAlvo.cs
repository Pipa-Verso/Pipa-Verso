using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// LUT-03: travar alvo (lock-on). Raio 10 m (targetrange do WeaponInfo.xml), escolhe o lutador mais perto do
    /// centro da câmera. Travado = postura de luta (PlayerLockEnablesMeleeMode) e +10 de prioridade nas ações.
    /// Solta sozinho se o alvo passar de 10 m + folga, cair nocauteado ou sumir.
    /// </summary>
    public class TravaAlvo : MonoBehaviour
    {
        [SerializeField] float raio = 10f;              // targetrange="10.0"
        [SerializeField] float folgaSoltar = 2f;
        [SerializeField] float coneCameraGraus = 60f;   // só alvos dentro deste cone do centro da tela
        [SerializeField] bool soltarNoNocaute = true;

        EntradaLuta entrada;
        public LutadorGTA Alvo { get; private set; }
        public bool Travado => Alvo != null;
        public event System.Action<LutadorGTA> AoMudar;

        void Awake() { entrada = GetComponent<EntradaLuta>(); }

        void Update()
        {
            if (entrada != null)
            {
                if (entrada.TravarApertado) { if (Travado) Soltar(); else Travar(); }
                if (entrada.TravarSegurado && !Travado) Travar();
            }
            if (Alvo == null) return;
            var d = Alvo.transform.position - transform.position;
            bool nocaute = soltarNoNocaute && Alvo.Vida != null && Alvo.Vida.Nocauteado;
            if (!Alvo.isActiveAndEnabled || d.magnitude > raio + folgaSoltar || nocaute) Soltar();
        }

        /// <summary>Trava no lutador mais próximo do centro da câmera dentro do raio. Devolve false se não achou.</summary>
        public bool Travar()
        {
            var cam = Camera.main;
            Vector3 olho = cam != null ? cam.transform.position : transform.position + Vector3.up * 1.6f;
            Vector3 frente = cam != null ? cam.transform.forward : transform.forward;
            LutadorGTA melhor = null; float melhorNota = float.MaxValue;
            foreach (var l in LutadorGTA.Todos)
            {
                if (l == null || l.gameObject == gameObject || (l.Vida != null && l.Vida.Nocauteado)) continue;
                var p = l.transform.position + Vector3.up * 1.2f;
                float dist = Vector3.Distance(transform.position, l.transform.position);
                if (dist > raio) continue;
                float ang = Vector3.Angle(frente, p - olho);
                if (ang > coneCameraGraus) continue;
                float nota = ang + dist * 2f;     // centro da tela pesa mais; distância desempata
                if (nota < melhorNota) { melhorNota = nota; melhor = l; }
            }
            if (melhor == null) return false;
            Alvo = melhor; AoMudar?.Invoke(Alvo);
            return true;
        }

        public void Soltar() { if (Alvo == null) return; Alvo = null; AoMudar?.Invoke(null); }

        /// <summary>Trava direto num lutador (ex.: quem bateu no jogador).</summary>
        public void TravarEm(LutadorGTA l) { if (l != null && l.gameObject != gameObject) { Alvo = l; AoMudar?.Invoke(l); } }
    }
}

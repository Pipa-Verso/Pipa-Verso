using UnityEngine;
using UnityEngine.Events;

namespace PipaVerse.GTA4
{
    /// <summary>VEI-19: tipos de mobiliário urbano com os números dos fragments\*.tune e object.dat do GTA IV.</summary>
    public enum TipoQuebravel { Personalizado, Poste, Luminaria, Semaforo, Parquimetro, Placa, PontoOnibus, Banco, Grade, Barreira, CaixaDeLuz, Lixeira, Cavalete, Hidrante }

    /// <summary>
    /// VEI-19: objeto que solta/quebra. Fica cinemático (parado) até o impulso de um choque passar de strength × escalaImpulso
    /// (N·s; escala a calibrar), então vira dinâmico com a massa da tabela, leva o impulso e, se "some ao morrer", desaparece
    /// depois de N s. Partes leves (luminária, placa) são outro Quebravel no filho e soltam primeiro.
    /// minMoveForce: −1 = fixo até quebrar; 0 = sempre solto (voa com qualquer toque); &gt;0 = força para começar a mexer.
    /// Choques de Rigidbody dinâmico: automático. Trânsito cinemático: <see cref="TentarDerrubar"/> (ver importar/01_veiculos.md).
    /// </summary>
    public class Quebravel : MonoBehaviour
    {
        public TipoQuebravel tipo = TipoQuebravel.Personalizado;
        [Tooltip("Massa depois de solto (kg)")] public float massa = 20f;
        [Tooltip("strength: força para soltar (−1 = nunca)")] public float forcaSoltar = 60f;
        [Tooltip("minMoveForce: −1 fixo até quebrar, 0 sempre solto, >0 força para mexer")] public float forcaMexer = 20f;
        [Tooltip("disappearsWhenDead")] public bool someAoMorrer;
        public float tempoSumir = 8f;
        [Tooltip("N·s de impulso por unidade de strength (escala a calibrar)")] public float escalaImpulso = 50f;
        [Tooltip("Hidrante: liga aqui o jato d'água; outros: som/partícula")] public UnityEvent aoQuebrar;

        public bool Solto { get; private set; }
        /// <summary>Leve o bastante para o carro do trânsito passar por cima sem parar (cavalete, lixeira, barreira).</summary>
        public bool Leve => forcaMexer >= 0f && forcaMexer <= 20f && massa <= 40f;

        Rigidbody rb;

        void Reset() { AplicarTipo(); }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null) { rb = gameObject.AddComponent<Rigidbody>(); }
            rb.mass = massa;
            rb.isKinematic = forcaMexer != 0f;          // 0 = sempre dinâmico
            Solto = !rb.isKinematic;
        }

        /// <summary>Por código (AddComponent em tempo de jogo): aplica os números do tipo e prepara o Rigidbody.</summary>
        public void Configurar(TipoQuebravel t)
        {
            tipo = t; AplicarTipo();
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = massa; rb.isKinematic = forcaMexer != 0f; Solto = !rb.isKinematic;
        }

        void OnValidate() { if (tipo != ultimoTipo) { ultimoTipo = tipo; if (tipo != TipoQuebravel.Personalizado) AplicarTipo(); } }
        [SerializeField, HideInInspector] TipoQuebravel ultimoTipo;

        /// <summary>Números do GTA IV por tipo (tabela do VEI-19).</summary>
        public void AplicarTipo()
        {
            switch (tipo)
            {
                case TipoQuebravel.Poste:       massa = 200.8f; forcaSoltar = 100.5f; forcaMexer = -1f; break;   // bm_air_lamp01 poste
                case TipoQuebravel.Luminaria:   massa = 30.3f; forcaSoltar = 2.5f; forcaMexer = -1f; someAoMorrer = true; break;
                case TipoQuebravel.Semaforo:    massa = 150f; forcaSoltar = 200f; forcaMexer = -1f; break;       // base 110 + caixa 40; topo nunca solta
                case TipoQuebravel.Parquimetro: massa = 55.3f; forcaSoltar = 50f; forcaMexer = -1f; break;       // cabeça 50 / pé 300
                case TipoQuebravel.Placa:       massa = 35f; forcaSoltar = 25f; forcaMexer = 15f; someAoMorrer = true; break;
                case TipoQuebravel.PontoOnibus: massa = 1f; forcaSoltar = 14f; forcaMexer = 7f; break;
                case TipoQuebravel.Banco:       massa = 20f; forcaSoltar = 60f; forcaMexer = 20f; break;
                case TipoQuebravel.Grade:       massa = 6f; forcaSoltar = 800f; forcaMexer = 0f; break;           // sempre dinâmica, difícil de arrancar
                case TipoQuebravel.Barreira:    massa = 20f; forcaSoltar = 20f; forcaMexer = 0.5f; break;          // voa com qualquer toque
                case TipoQuebravel.CaixaDeLuz:  massa = 98f; forcaSoltar = 500f; forcaMexer = -1f; break;
                case TipoQuebravel.Lixeira:     massa = 31.5f; forcaSoltar = 100f; forcaMexer = 0f; break;         // 9 pedaços de 3,5 kg
                case TipoQuebravel.Cavalete:    massa = 18.9f; forcaSoltar = 3f; forcaMexer = 2f; break;
                case TipoQuebravel.Hidrante:    massa = 150f; forcaSoltar = 100f; forcaMexer = -1f; break;        // object.dat
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.rigidbody == null || c.rigidbody.isKinematic) return;
            TentarDerrubar(c.impulse.magnitude, -c.impulse, c.rigidbody.gameObject);
        }

        /// <summary>Choque com impulso (N·s). Devolve true se soltou/mexeu (o carro pode seguir).</summary>
        public bool TentarDerrubar(float impulso, Vector3 direcaoImpulso, GameObject autor)
        {
            if (Solto) { rb.AddForce(direcaoImpulso.normalized * impulso, ForceMode.Impulse); return true; }
            float mexer = forcaMexer < 0f ? float.MaxValue : forcaMexer * escalaImpulso;
            float soltar = forcaSoltar < 0f ? float.MaxValue : forcaSoltar * escalaImpulso;
            if (impulso < Mathf.Min(mexer, soltar)) return false;
            Solto = true;
            transform.SetParent(null, true);
            rb.isKinematic = false; rb.mass = massa;
            rb.AddForceAtPosition(direcaoImpulso.normalized * Mathf.Min(impulso, massa * 15f), transform.position + Vector3.up * 0.5f, ForceMode.Impulse);
            aoQuebrar?.Invoke();
            // 16/10: efeito sem asset — hidrante solta o jato d'água; o resto levanta poeira no pé
            if (tipo == TipoQuebravel.Hidrante) EfeitosGTA4.JatoHidrante(transform.position); else EfeitosGTA4.Poeira(transform.position);
            EventosUrbanos.Anunciar(TipoEvento.ObjetoQuebrado, transform.position, autor);
            if (someAoMorrer) Destroy(gameObject, tempoSumir);
            return true;
        }

        /// <summary>Para o trânsito cinemático: o carro (massa, velocidade) encostou neste colisor. true = derrubou, pode seguir.</summary>
        public static bool TentarDerrubar(Collider k, Vector3 velocidadeCarro, float massaCarro, GameObject carro)
        {
            if (k == null) return false;
            var q = k.GetComponentInParent<Quebravel>(); if (q == null) return false;
            // impulso ≈ massa reduzida × Δv (o objeto sai com a velocidade do carro)
            float mRed = massaCarro * q.massa / (massaCarro + q.massa);
            return q.TentarDerrubar(mRed * velocidadeCarro.magnitude * 2f, velocidadeCarro, carro);
        }
    }
}

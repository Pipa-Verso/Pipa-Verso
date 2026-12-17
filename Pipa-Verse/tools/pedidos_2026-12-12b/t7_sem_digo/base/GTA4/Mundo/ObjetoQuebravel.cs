using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // MUN-09 — Quebra em pedaços com números por objeto. Origem: GTA IV common\data\fragments\*.tune (1 052 arquivos):
    // amortecimento linear/angular 0.02 (C e V) e 0.01 (V²), minMoveForce (−1 nunca se move, 0 qualquer força),
    // strength por grupo (−1 não quebra; mediana 20), minDamageForce, damageHealth, massa por pedaço, latchStrength (trava).
    // Pedaços: se houver pedaços PRÉ-FRATURADOS (filho "pedacos", um objeto por pedaço), solta esses; senão, FRATURA PROCEDURAL
    // em tempo de jogo (FraturaProcedural: Voronoi por planos, MeshCollider convexo, massa por volume, cache por malha) — sem Blender.
    public enum PresetQuebravel
    {
        Personalizado, Garrafa, PlacaRua, Lixeira, SacoLixo, Banco, CercaMadeira, GradeMetal, Andaime, CadeiraPlastico, Varal, PlacaLoja
    }

    public class ObjetoQuebravel : MonoBehaviour, IRecebeImpacto
    {
        public PresetQuebravel preset = PresetQuebravel.Personalizado;
        [Header("Modelo")]
        [Tooltip("Modelo inteiro (escondido ao quebrar). Vazio = os próprios pedaços formam o objeto.")]
        public GameObject inteiro;
        [Tooltip("Pai dos pedaços pré-fraturados (cada filho com MeshRenderer vira um pedaço). Vazio = fratura procedural.")]
        public Transform pedacos;
        [Header(".tune")]
        [Tooltip("minMoveForce: −1 nunca se move; 0 qualquer força. (N·s ÷ escalaForca)")] public float forcaParaMover = 0f;
        [Tooltip("strength: −1 não quebra.")] public float resistencia = 1f;
        [Tooltip("minDamageForce: abaixo disto não tira vida.")] public float danoMinimo = 5f;
        [Tooltip("damageHealth.")] public float vida = 22f;
        [Tooltip("Massa total intacta (kg).")] public float massaTotal = 4f;
        [Tooltip("Massa por pedaço (kg). 0 = massaTotal ÷ nº de pedaços (procedural: proporcional ao volume).")] public float massaPorPedaco = 0f;
        [Tooltip("Amortecimento linear (C/V 0.02).")] public float amortecimentoLinear = 0.02f;
        [Tooltip("Amortecimento angular (C/V 0.02).")] public float amortecimentoAngular = 0.02f;
        [Tooltip("latchStrength: trava que segura o objeto inteiro preso até este impulso (0 = sem trava).")] public float trava = 0f;
        [Header("Conversão")]
        [Tooltip("N·s por unidade de força do .tune (mesma escala do ObjetoDeRua).")] public float escalaForca = 10f;
        [Tooltip("Some com os pedaços depois de N s (0 = ficam até o teto de pedaços vivos da tabela).")] public float sumirPedacosApos = 0f;
        [Tooltip("Espalhamento aleatório dos pedaços (m/s).")] public float espalhar = 1.2f;
        [Header("Fratura procedural (sem pedaços prontos)")]
        public bool fraturaProcedural = true;
        [Range(2, 16)] public int nPedacos = 6;
        [Tooltip("Sons da quebra (vazio = pancada genérica).")] public AudioClip[] somQuebra = new AudioClip[0];
        [Tooltip("Prefab de partícula na quebra (opcional).")] public GameObject particula;
        [Range(0.3f, 2f)] public float tomSom = 1f;

        public bool Quebrado { get; private set; }
        /// <summary>Disparado na quebra (posição, autor).</summary>
        public event System.Action<ObjetoQuebravel, GameObject> AoQuebrar;
        float vidaAtual; bool travado;

        void Reset() { AplicarPreset(); }
        void OnValidate() { if (preset != PresetQuebravel.Personalizado) AplicarPreset(); }

        /// <summary>Números medidos dos .tune do GTA IV (tabela MUN-09). Itens da favela por analogia (marcados).</summary>
        public void AplicarPreset()
        {
            switch (preset)
            {
                case PresetQuebravel.Garrafa:      massaTotal = 4f;    forcaParaMover = 0;  resistencia = 1;   danoMinimo = 5;   vida = 22;   break;   // garrafas 3–5 kg, vida 22
                case PresetQuebravel.PlacaRua:     massaTotal = 40f;   forcaParaMover = 0;  resistencia = 3;   danoMinimo = 10;  vida = 100;  break;   // gb_streetsign 20–63 kg, 1–5
                case PresetQuebravel.Lixeira:      massaTotal = 60f;   forcaParaMover = 0;  resistencia = 20;  danoMinimo = 10;  vida = 100;  break;   // cj_bin 30–200, 1–800 (mediana 20)
                case PresetQuebravel.SacoLixo:     massaTotal = 100f;  forcaParaMover = 0;  resistencia = 1;   danoMinimo = 200; vida = 200;  break;   // 65–165 kg
                case PresetQuebravel.Banco:        massaTotal = 120f;  forcaParaMover = 15; resistencia = 60;  danoMinimo = 100; vida = 1000; break;   // cj_bench 65–605, 10–20, 60
                case PresetQuebravel.CercaMadeira: massaTotal = 80f;   forcaParaMover = 20; resistencia = 25;  danoMinimo = 100; vida = 1000; break;   // cj_fence_5 40–125, 17–25, cede com ~25
                case PresetQuebravel.GradeMetal:   massaTotal = 400f;  forcaParaMover = 800;resistencia = 800; danoMinimo = 800; vida = 750;  break;   // cj_fence_4/6/7/8: só carro
                case PresetQuebravel.Andaime:      massaTotal = 1900f; forcaParaMover = 150;resistencia = 80;  danoMinimo = 10;  vida = 100;  break;   // cj_scaffold 1 900–7 600
                // favela (analogia): cadeira de bar ≈ garrafa grande; varal ≈ placa; placa de loja ≈ placa de rua
                case PresetQuebravel.CadeiraPlastico: massaTotal = 3f; forcaParaMover = 0;  resistencia = 5;   danoMinimo = 10;  vida = 60;   break;
                case PresetQuebravel.Varal:        massaTotal = 5f;    forcaParaMover = 0;  resistencia = 2;   danoMinimo = 5;   vida = 30;   break;
                case PresetQuebravel.PlacaLoja:    massaTotal = 30f;   forcaParaMover = 0;  resistencia = 3;   danoMinimo = 10;  vida = 100;  break;
            }
        }

        /// <summary>Aplica a ficha da tabela (instalação em tempo de jogo).</summary>
        public void Configurar(FichaObjetoRua f, TabelaObjetosRua tab)
        {
            preset = PresetQuebravel.Personalizado;
            massaTotal = f.massa; forcaParaMover = f.limiteArrancar; resistencia = f.quebra ? f.resistencia : -1f;
            danoMinimo = f.danoMinimo; vida = f.vida; nPedacos = Mathf.Max(2, f.pedacos); sumirPedacosApos = f.sumirPedacosApos;
            escalaForca = tab != null ? tab.escalaForca : 10f; somQuebra = f.somQuebra; particula = f.particulaQuebra; tomSom = f.tomSom;
            vidaAtual = vida;
        }

        void Awake()
        {
            vidaAtual = vida; travado = trava > 0f;
            if (pedacos == null) { pedacos = transform.Find("pedacos"); if (pedacos == null) pedacos = transform.Find("Pedacos"); }
            if (inteiro != null && pedacos != null) pedacos.gameObject.SetActive(false);
        }

        public void Impacto(float impulso, Vector3 ponto, Vector3 direcao, GameObject autor)
        {
            if (Quebrado || !isActiveAndEnabled) return;
            float f = impulso / Mathf.Max(0.001f, escalaForca);
            if (travado) { if (f < trava) return; travado = false; }
            if (f >= danoMinimo) vidaAtual -= f;
            bool quebra = resistencia >= 0f && (f >= resistencia || vidaAtual <= 0f);
            if (quebra) { Quebrar(impulso, ponto, direcao, autor); return; }
            if (ImpactoMundo.SemEmpurrao) return;
            // não quebrou: se pode se mover, empurra o objeto inteiro
            if (forcaParaMover >= 0f && f >= forcaParaMover && TryGetComponent<Rigidbody>(out var rb) && !rb.isKinematic)
                rb.AddForceAtPosition(direcao.normalized * impulso, ponto, ForceMode.Impulse);
        }

        /// <summary>Começa a fatiar a malha principal em segundo plano (chamado quando o objeto é arrancado).</summary>
        public void Preaquecer()
        {
            if (pedacos != null || !fraturaProcedural) return;
            var r = Principal(out _);
            if (r != null) FraturaProcedural.Preaquecer(FraturaProcedural.MalhaOriginal(r), nPedacos);
        }

        /// <summary>Renderers visíveis do objeto e o maior deles (o que é fatiado; os outros caem inteiros).</summary>
        Renderer Principal(out List<MeshRenderer> todos)
        {
            todos = new List<MeshRenderer>();
            MeshRenderer maior = null; float vMaior = -1f;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (pedacos != null && r.transform.IsChildOf(pedacos)) continue;
                todos.Add(r);
                var s = r.bounds.size; float v = s.x * s.y * s.z;
                if (v > vMaior) { vMaior = v; maior = r; }
            }
            return maior;
        }

        public void Quebrar(float impulso, Vector3 ponto, Vector3 direcao) => Quebrar(impulso, ponto, direcao, null);

        /// <summary>Solta os pedaços com o impulso dado.</summary>
        public void Quebrar(float impulso, Vector3 ponto, Vector3 direcao, GameObject autor)
        {
            if (Quebrado) return;
            Quebrado = true;
            Vector3 vel = direcao.normalized * (impulso / Mathf.Max(0.1f, massaTotal));
            vel = Vector3.ClampMagnitude(vel, 25f);
            if (TryGetComponent<Rigidbody>(out var rbPai) && !rbPai.isKinematic) vel += rbPai.linearVelocity;   // já estava voando
            SomObjetoRua.Tocar(ponto, somQuebra, tomSom, Mathf.Clamp01(0.4f + impulso / (massaTotal * 20f + 100f)));
            if (particula != null) Destroy(Instantiate(particula, ponto, Quaternion.identity), 6f);

            if (pedacos == null)
            {
                if (!fraturaProcedural) { Debug.LogWarning($"[MUN-09] {name}: sem pedaços pré-fraturados — só escondendo."); if (inteiro != null) inteiro.SetActive(false); }
                else QuebrarProcedural(vel, ponto);
                EventosUrbanos.Anunciar(TipoEvento.ObjetoQuebrado, transform.position, autor, gameObject);
                AoQuebrar?.Invoke(this, autor);
                gameObject.SetActive(false);              // o objeto da cena some; os pedaços ficam (GerentePedacos cuida deles)
                return;
            }
            pedacos.gameObject.SetActive(true);
            if (inteiro != null) inteiro.SetActive(false);
            var lista = new List<Transform>();
            foreach (Transform t in pedacos) if (t.GetComponent<Renderer>() != null) lista.Add(t);
            if (lista.Count == 0) return;
            float m = massaPorPedaco > 0f ? massaPorPedaco : massaTotal / lista.Count;
            // o corpo do próprio objeto (se tinha) deixa de colidir
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            if (rbPai != null) { rbPai.isKinematic = true; rbPai.detectCollisions = false; }
            foreach (var t in lista)
            {
                t.SetParent(GerentePedacos.Pasta(transform), true);
                if (t.GetComponent<Collider>() == null) { var mc = t.gameObject.AddComponent<MeshCollider>(); mc.convex = true; }
                var rb = t.GetComponent<Rigidbody>(); if (rb == null) rb = t.gameObject.AddComponent<Rigidbody>();
                rb.mass = m; rb.linearDamping = amortecimentoLinear; rb.angularDamping = amortecimentoAngular;
                rb.isKinematic = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
                float perto = 1f - Mathf.Clamp01(Vector3.Distance(t.position, ponto) / 2f);
                rb.linearVelocity = vel * (0.5f + perto) + Random.insideUnitSphere * espalhar;
                rb.angularVelocity = Random.insideUnitSphere * 4f;
                GerentePedacos.Registrar(t.gameObject, sumirPedacosApos);
            }
            EventosUrbanos.Anunciar(TipoEvento.ObjetoQuebrado, transform.position, autor, gameObject);
            AoQuebrar?.Invoke(this, autor);
        }

        void QuebrarProcedural(Vector3 vel, Vector3 ponto)
        {
            var maior = Principal(out var todos);
            if (maior == null) return;
            float vTotal = 0f; foreach (var r in todos) { var s = r.bounds.size; vTotal += s.x * s.y * s.z; }
            foreach (var r in todos)
            {
                var s = r.bounds.size; float frac = vTotal > 0f ? s.x * s.y * s.z / vTotal : 1f / todos.Count;
                float m = Mathf.Max(0.2f, massaTotal * frac);
                if (r == maior) FraturaProcedural.Soltar(r, nPedacos, m, vel, ponto, espalhar, amortecimentoLinear, amortecimentoAngular, sumirPedacosApos);
                else FraturaProcedural.SoltarInteiro(r, m, vel, ponto, espalhar, amortecimentoLinear, amortecimentoAngular, sumirPedacosApos);
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (Quebrado || GetComponent<ObjetoDeRua>() != null) return;   // com ObjetoDeRua, ele repassa
            bool antes = ImpactoMundo.SemEmpurrao; ImpactoMundo.SemEmpurrao = true;
            try { Impacto(c.impulse.magnitude, c.GetContact(0).point, -c.GetContact(0).normal, c.gameObject); }
            finally { ImpactoMundo.SemEmpurrao = antes; }
        }
    }

    /// <summary>
    /// MUN-08/09 — Vai no JOGADOR (CharacterController não gera OnCollisionEnter): cada encostada vira impacto
    /// = massa do jogador × velocidade contra a superfície. Com <see cref="SensorImpactoMundo"/> no mesmo objeto, fica quieto
    /// (o sensor já mede a chegada ANTES do contato, com a velocidade de verdade — o cc.velocity cai a zero quando bate).
    /// </summary>
    public class ToqueJogadorObjetos : MonoBehaviour
    {
        [Tooltip("Massa do jogador (kg).")] public float massa = 70f;
        [Tooltip("Ignora encostadas mais lentas que isso (m/s).")] public float velocidadeMinima = 0.8f;
        readonly Dictionary<int, float> ultimo = new Dictionary<int, float>();
        SensorImpactoMundo sensor; bool procurou;

        void OnControllerColliderHit(ControllerColliderHit h)
        {
            if (!procurou) { procurou = true; sensor = GetComponent<SensorImpactoMundo>(); }
            if (sensor != null && sensor.isActiveAndEnabled) return;
            if (h.collider == null || h.normal.y > 0.7f) return;                    // pisando em cima não conta
            float v = Vector3.Dot(h.controller.velocity, -h.normal);
            if (v < velocidadeMinima) return;
            int id = h.collider.GetInstanceID();
            if (ultimo.TryGetValue(id, out var t) && Time.time - t < 0.4f) return;   // um impacto por encostada
            ultimo[id] = Time.time;
            ImpactoMundo.Aplicar(h.collider, massa * v, h.point, -h.normal, gameObject);
        }
    }
}

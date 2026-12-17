using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Carro dirigível com física (Rigidbody + WheelCollider) montado a partir da FichaVeiculo (handling do GTA IV):
    ///  • VEI-01/03 massa e ficha; VEI-08 centro de massa (o ponto mais importante contra capotar à toa);
    ///  • VEI-04 força Tf·g·(1 − v/vMax) dividida pela tração (DriveBias), marchas com queda de 15% por 0,25 s na troca;
    ///  • VEI-05 suspensão por frequência (k = Sf·m·g/curso, viés Sb, damper 2ζ√(k·m/N), targetPosition 1 − 1/(Sf·N));
    ///  • VEI-06 curvas de atrito com pico/derrapagem e viés de aderência (Wh); VEI-09 aderência por superfície + chuva;
    ///  • VEI-07 freio Tb com 65% na frente, freio de mão atrás, esterço Ts; VEI-12 ABS, eixo rígido, esterço traseiro, fora de estrada;
    ///  • VEI-16 pneu que segura parado na ladeira (mola de Ws+ antes de escorregar); EXE-14 rolagem que zera sem inverter.
    /// Entradas (acelerador/freio/volante/freioMao) vêm de quem dirige: <see cref="lerTeclado"/> para teste, ou outro script.
    /// Rodas: usa as WheelCollider de <see cref="rodas"/>; se vazio, cria uma por roda do VeiculoRodas (o visual continua no VeiculoRodas).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarroDirigivel : MonoBehaviour
    {
        [System.Serializable]
        public class RodaFisica
        {
            public WheelCollider colisor;
            [Tooltip("Malha da roda (opcional; sem VeiculoRodas, segue a pose do WheelCollider)")] public Transform visual;
            public bool dianteira;
            [HideInInspector] public Quaternion baseVisual;
            [HideInInspector] public float aderenciaAtual = 1f;
            [HideInInspector] public int aspereza;
        }

        [Header("Ficha (VEI-01). Vazia: TabelaHandling pelo nome do objeto")]
        public FichaVeiculo ficha;
        public string modelo = "";
        public List<RodaFisica> rodas = new List<RodaFisica>();
        [Tooltip("Massa de cada roda (kg)")] public float massaRoda = 20f;

        [Header("Entradas (−1..1 / 0..1)")]
        [Range(-1, 1)] public float acelerador;
        [Range(0, 1)] public float freio;
        [Range(-1, 1)] public float volante;
        public bool freioMao;
        [Tooltip("Teste: W/S acelera/ré-freia, A/D volante, Espaço freio de mão")] public bool lerTeclado;

        [Header("Ajustes")]
        [Tooltip("Esterço cai com a velocidade até esta fração na vMax (GTA: volante mais curto rápido)")] [Range(0.1f, 1f)] public float estercoNaVMax = 0.35f;
        [Tooltip("VEI-04: queda de força na troca de marcha")] public float quedaTroca = 0.15f;
        [Tooltip("VEI-04: duração da queda (s)")] public float tempoTroca = 0.25f;
        [Tooltip("VEI-16: abaixo disto (m/s) o pneu segura como mola")] public float vSegurar = 0.5f;
        [Tooltip("Coeficiente de rolagem do pneu (EXE-14)")] public float coefRolagem = 0.015f;
        [Tooltip("Barra estabilizadora: fração da mola (eixo rígido usa 1)")] public float barraEstabilizadora = 0.3f;

        // estado público (som do motor, HUD, luzes)
        public float Velocidade { get; private set; }       // m/s, + = frente
        public int Marcha { get; private set; } = 1;
        public float Giro { get; private set; }             // 0..1 dentro da marcha
        public bool Freando => freio > 0.05f || freioMao;
        public bool Re => Velocidade < -0.3f;
        public int AsperezaChao { get; private set; }

        Rigidbody rb; DanoVeiculo dano;
        float fimTroca = -1f; Vector3 ancora; bool segurando;
        float proxAnuncio;

        public FichaVeiculo Ficha => ficha;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            dano = GetComponent<DanoVeiculo>();
            if (ficha == null) ficha = TabelaHandling.Ficha(string.IsNullOrEmpty(modelo) ? TabelaHandling.ModeloDoNome(name) : modelo);
            if (rodas.Count == 0) CriarRodas();
            Configurar();
        }

        /// <summary>Uma WheelCollider por roda do VeiculoRodas (dianteira = tem pivô de esterço).</summary>
        void CriarRodas()
        {
            var vr = GetComponent<PipaVerse.VeiculoRodas>();
            if (vr == null || vr.rodas == null) { Debug.LogWarning($"[CarroDirigivel] {name}: sem rodas configuradas"); return; }
            foreach (var r in vr.rodas)
            {
                if (r.roda == null) continue;
                var go = new GameObject("WC_" + r.roda.name);
                go.transform.SetParent(transform, false);
                go.transform.position = r.roda.position;
                go.transform.rotation = transform.rotation;
                var wc = go.AddComponent<WheelCollider>();
                wc.radius = Mathf.Max(0.1f, r.raio);
                rodas.Add(new RodaFisica { colisor = wc, dianteira = r.pivo != null });
            }
        }

        /// <summary>Aplica a ficha no Rigidbody e nas rodas (pode chamar de novo depois de trocar a ficha).</summary>
        public void Configurar()
        {
            rb.isKinematic = false;
            rb.mass = ficha.massa;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // VEI-08: CM = centro dos colisores da carroceria + deslocamento da ficha
            var b = new Bounds(); bool tem = false;
            foreach (var c in GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || c is WheelCollider) continue;
                var lb = new Bounds(transform.InverseTransformPoint(c.bounds.center), Vector3.zero);
                if (!tem) { b = lb; tem = true; } else b.Encapsulate(lb);
            }
            rb.centerOfMass = (tem ? b.center : Vector3.zero) + ficha.centroMassa;

            int n = Mathf.Max(1, rodas.Count);
            foreach (var r in rodas)
            {
                var wc = r.colisor; if (wc == null) continue;
                wc.mass = massaRoda;
                wc.suspensionDistance = ficha.Curso;                                         // VEI-05: Su − Sl
                wc.center = new Vector3(0f, ficha.cursoCima - ficha.suspensaoLevanta, 0f);   // roda parada no meio do curso; Sr levanta a carroceria
                var mola = wc.suspensionSpring;
                mola.spring = ficha.Mola(n, r.dianteira);
                mola.damper = ficha.Amortecedor(n, r.dianteira);
                mola.targetPosition = ficha.PosicaoAlvo(n);
                wc.suspensionSpring = mola;
                wc.forceAppPointDistance = 0.1f;                                             // força perto do cubo: menos capotagem
                if (r.visual != null) r.baseVisual = Quaternion.Inverse(transform.rotation) * r.visual.rotation;
                AplicarAtrito(r, 1f, 1f);
            }
        }

        void AplicarAtrito(RodaFisica r, float grip, float extraLateral)
        {
            // VEI-06: viés frente/trás 2·Wh e 2·(1−Wh)
            float vies = r.dianteira ? 2f * ficha.tracaoFrente : 2f * (1f - ficha.tracaoFrente);
            r.colisor.forwardFriction = ficha.AtritoLongitudinal(grip * vies);
            r.colisor.sidewaysFriction = ficha.AtritoLateral(grip * vies * extraLateral);
        }

        void Update()
        {
            if (lerTeclado) LerTeclado();
            // rodas visuais sem VeiculoRodas
            foreach (var r in rodas)
            {
                if (r.visual == null || r.colisor == null) continue;
                r.colisor.GetWorldPose(out var p, out var q);
                r.visual.SetPositionAndRotation(p, q * r.baseVisual);
            }
        }

        void LerTeclado()
        {
            // Input System por reflexão (o checador de staging não resolve o assembly dele; no Unity funciona igual)
            if (!TecladoTeste.Pronto) return;
            float w = TecladoTeste.Apertada("wKey") ? 1f : 0f, s = TecladoTeste.Apertada("sKey") ? 1f : 0f;
            volante = (TecladoTeste.Apertada("dKey") ? 1f : 0f) - (TecladoTeste.Apertada("aKey") ? 1f : 0f);
            freioMao = TecladoTeste.Apertada("spaceKey");
            // S freia andando para a frente; parado (ou já de ré) engata a ré
            if (s > 0f && Velocidade > 0.5f) { acelerador = w; freio = s; }
            else { acelerador = w - s; freio = 0f; }
        }

        void FixedUpdate()
        {
            if (ficha == null || rodas.Count == 0) return;
            float dt = Time.fixedDeltaTime;
            var vel = rb.linearVelocity;
            Velocidade = Vector3.Dot(vel, transform.forward);
            float vAbs = Mathf.Abs(Velocidade);
            float umid = ClimaVeiculos.Umidade;

            // VEI-04: marchas — troca em vMax·i/Tg, queda de força por 0,25 s
            int m = ficha.Marcha(vAbs);
            if (m != Marcha) { Marcha = m; fimTroca = Time.time + tempoTroca; }
            float faixa = ficha.VMax / Mathf.Max(1, ficha.marchas);
            Giro = Mathf.Clamp01((vAbs - faixa * (Marcha - 1)) / Mathf.Max(0.1f, faixa));
            float fatorTroca = Time.time < fimTroca ? 1f - quedaTroca : 1f;
            float fatorDano = dano != null ? dano.FatorForca : 1f;

            // VEI-04: força total = m·Tf·g·(1 − v/vMax); de ré, limitada a 1/3 da vMax
            float vLim = acelerador >= 0f ? ficha.VMax : ficha.VMax / 3f;
            float forca = ficha.massa * ficha.forcaMotor * FichaVeiculo.G * Mathf.Clamp01(1f - vAbs / Mathf.Max(1f, vLim)) * acelerador * fatorTroca * fatorDano;
            float esterco = ficha.esterco * Mathf.Lerp(1f, estercoNaVMax, Mathf.Clamp01(vAbs / ficha.VMax)) * volante;
            float forcaFreio = ficha.massa * ficha.DesacelFreio * freio;                  // VEI-07

            int nD = 0, nT = 0; foreach (var r in rodas) if (r.colisor != null) { if (r.dianteira) nD++; else nT++; }
            int aspMax = 0;
            foreach (var r in rodas)
            {
                var wc = r.colisor; if (wc == null) continue;
                // VEI-09: aderência da superfície embaixo da roda, com chuva
                float grip = 1f; bool noChao = wc.GetGroundHit(out var hit);
                if (noChao) { var sup = SuperficiesVeiculo.De(hit.collider); grip = sup.Grip(umid); r.aspereza = sup.aspereza; aspMax = Mathf.Max(aspMax, sup.aspereza);
                    if (!ficha.foraDeEstrada && sup.atritoCorpo < 1f) grip *= 0.9f; }   // VEI-12: sem OFFROAD perde mais na terra
                bool travaTras = freioMao && !r.dianteira;
                if (Mathf.Abs(grip - r.aderenciaAtual) > 0.01f || travaTras) { r.aderenciaAtual = grip; AplicarAtrito(r, grip, travaTras ? 0.5f : 1f); }

                // tração (DriveBias): fração dianteira Tt
                float parte = r.dianteira ? ficha.tracaoDianteira / Mathf.Max(1, nD) : (1f - ficha.tracaoDianteira) / Mathf.Max(1, nT);
                wc.motorTorque = forca * parte * wc.radius;

                // freio: 65% na frente (Tbb); freio de mão só atrás
                float fFreio = forcaFreio * (r.dianteira ? ficha.freioFrente / Mathf.Max(1, nD) : (1f - ficha.freioFrente) / Mathf.Max(1, nT));
                if (fFreio > 0f && noChao)
                {
                    // VEI-12: com ABS solta 50% quando a roda passa do pico de escorregamento; sem ABS a roda trava
                    if (ficha.abs && Mathf.Abs(hit.forwardSlip) > wc.forwardFriction.extremumSlip) fFreio *= 0.5f;
                    else if (!ficha.abs && freio > 0.8f) fFreio *= 3f;
                }
                if (travaTras) fFreio += ficha.massa * FichaVeiculo.G * ficha.freioMao / Mathf.Max(1, nT);
                // EXE-14: rolagem do pneu (sempre um pouco de freio, nunca empurra para trás)
                fFreio += FisicaRolagem.Forca(coefRolagem, ficha.massa / rodas.Count);
                wc.brakeTorque = fFreio * wc.radius;

                // esterço (VEI-07 Ts; VEI-12 esterça atrás)
                if (r.dianteira && !ficha.estercaTraseira) wc.steerAngle = esterco;
                else if (!r.dianteira && ficha.estercaTraseira) wc.steerAngle = -esterco;
            }
            AsperezaChao = aspMax;
            BarraEstabilizadora();

            // VEI-01 arrasto do ar
            if (vel.sqrMagnitude > 0.01f) rb.AddForce(-vel.normalized * ficha.ArrastoAr(vel.magnitude), ForceMode.Force);

            // VEI-16: parado sem acelerar, o pneu segura como mola até Ws+; depois solta (escorrega de verdade)
            SegurarNaLadeira(vel);

            // evento: carro em alta velocidade (perto da vMax) para os NPCs
            if (vAbs > 0.8f * ficha.VMax && Time.time > proxAnuncio) { EventosUrbanos.Anunciar(TipoEvento.CarroEmAltaVelocidade, transform.position, gameObject); proxAnuncio = Time.time + 3f; }
        }

        void SegurarNaLadeira(Vector3 vel)
        {
            var h = vel; h.y = 0f;
            bool podeSegurar = Mathf.Abs(acelerador) < 0.01f && h.magnitude < vSegurar && TodasNoChao();
            if (!podeSegurar) { segurando = false; return; }
            if (!segurando) { ancora = transform.position; segurando = true; }
            var dx = transform.position - ancora; dx.y = 0f;
            if (dx.magnitude > ficha.molaPneu) { segurando = false; return; }        // passou de Ws+: escorrega
            float k = ficha.MolaPneuParado(rodas.Count) * rodas.Count;
            float c = 2f * Mathf.Sqrt(k * ficha.massa);
            rb.AddForce(-k * dx - c * h, ForceMode.Force);
        }

        bool TodasNoChao() { foreach (var r in rodas) if (r.colisor != null && !r.colisor.isGrounded) return false; return true; }

        /// <summary>Barra estabilizadora por eixo; eixo rígido (VEI-12) = as duas rodas inclinam juntas (barra = mola).</summary>
        void BarraEstabilizadora()
        {
            for (int eixo = 0; eixo < 2; eixo++)
            {
                RodaFisica esq = null, dir = null;
                foreach (var r in rodas)
                {
                    if (r.colisor == null || r.dianteira != (eixo == 0)) continue;
                    if (transform.InverseTransformPoint(r.colisor.transform.position).x < 0f) esq = r; else dir = r;
                }
                if (esq == null || dir == null) continue;
                float cE = Curso(esq.colisor), cD = Curso(dir.colisor);
                float k = esq.colisor.suspensionSpring.spring * (ficha.eixoRigido ? 1f : barraEstabilizadora);
                float f = (cE - cD) * k;
                if (esq.colisor.isGrounded) rb.AddForceAtPosition(esq.colisor.transform.up * -f, esq.colisor.transform.position);
                if (dir.colisor.isGrounded) rb.AddForceAtPosition(dir.colisor.transform.up * f, dir.colisor.transform.position);
            }
        }

        /// <summary>Teclado do Input System por reflexão (só para o modo de teste lerTeclado).</summary>
        static class TecladoTeste
        {
            static System.Reflection.PropertyInfo atual; static bool procurou;
            static readonly Dictionary<string, System.Reflection.PropertyInfo> teclas = new Dictionary<string, System.Reflection.PropertyInfo>();
            static System.Reflection.PropertyInfo apertada;
            public static bool Pronto
            {
                get
                {
                    if (!procurou)
                    {
                        procurou = true;
                        var t = System.Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
                        atual = t?.GetProperty("current", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    }
                    return atual != null && atual.GetValue(null) != null;
                }
            }
            public static bool Apertada(string tecla)
            {
                var kb = atual.GetValue(null); if (kb == null) return false;
                if (!teclas.TryGetValue(tecla, out var p)) { p = kb.GetType().GetProperty(tecla); teclas[tecla] = p; }
                var ctrl = p?.GetValue(kb); if (ctrl == null) return false;
                apertada ??= ctrl.GetType().GetProperty("isPressed");
                return apertada != null && (bool)apertada.GetValue(ctrl);
            }
        }

        static float Curso(WheelCollider wc)
        {
            if (!wc.GetGroundHit(out var h)) return 1f;
            return (-wc.transform.InverseTransformPoint(h.point).y - wc.radius) / Mathf.Max(0.01f, wc.suspensionDistance);
        }
    }
}

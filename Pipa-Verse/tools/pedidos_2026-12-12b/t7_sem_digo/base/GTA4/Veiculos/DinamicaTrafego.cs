using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Adaptador de peso/frenagem/curva/inclinação para o trânsito CINEMÁTICO (TrafegoCidade/Motorista), lendo a FichaVeiculo:
    ///  • VEI-02/07: arrancada, freada normal, freada de emergência e lateral-alvo por classe (o Motorista pergunta aqui em vez
    ///    das constantes fixas ALong/AFreio/AEmerg/ALateral — ver importar/01_veiculos.md, seção 4);
    ///  • VEI-04: aMax = Tf·g·(1 − v/vMax) e queda de 15% por 0,25 s em cada troca de marcha (ônibus "dá tranco");
    ///  • VEI-07: raio mínimo R = L/tan(Ts) e distância de frenagem da classe (regra 2 s + d_frenagem);
    ///  • VEI-05/08: carroceria (só o visual, filho com a malha) com mola-massa de 1 grau por eixo — mergulho na freada,
    ///    agachar na arrancada, rolagem na curva (ônibus 3–4°, popular 1–2°) e quique na lombada, nas frequências da ficha;
    ///  • VEI-16: parado em rampa o carro cinemático já fica travado; aqui a carroceria também assenta e para de oscilar.
    /// Não move o veículo nem mexe no colisor.
    /// </summary>
    [DefaultExecutionOrder(200)]   // depois do Motorista (que posiciona o carro no Update)
    public class DinamicaTrafego : MonoBehaviour
    {
        public FichaVeiculo ficha;
        [Tooltip("Pivô visual da carroceria. Vazio + criarPivo: criado sozinho com as malhas que não são rodas")] public Transform carroceria;
        public bool criarPivo = true;
        [Tooltip("Altura do CM acima do chão (m); 0 = estimada pelo colisor")] public float alturaCM = 0f;
        [Tooltip("Limite visual de rolagem/arfagem (°)")] public float anguloMax = 6f;
        [Tooltip("Só anima a carroceria até esta distância da câmera (m)")] public float distanciaVisual = 80f;
        [Tooltip("Lateral-base atual do TrafegoCidade (m/s²)")] public float lateralBase = 2.5f;
        [Tooltip("Freada normal-base atual do TrafegoCidade (m/s²)")] public float freioBase = 3.0f;

        // estado lido por outros (luzes, som, motorista)
        public float Velocidade { get; private set; }
        public float AceleracaoLong { get; private set; }     // m/s² (+ acelerando)
        public float AceleracaoLat { get; private set; }      // m/s² (+ para a direita)
        public bool Freando => AceleracaoLong < -0.6f;
        public int Marcha { get; private set; } = 1;
        public float FatorTroca => Time.time < fimTroca ? 1f - 0.15f : 1f;                    // VEI-04
        public float EntreEixos { get; private set; } = 2.5f;
        public float Bitola { get; private set; } = 1.4f;

        PipaVerse.Motorista mot; DanoVeiculo dano;
        Vector3 posAnt; float yawAnt, vAnt, vyAnt; bool iniciado; float fimTroca = -1f;
        // osciladores: arfagem (rad), rolagem (rad), altura (m)
        float th, thV, ph, phV, z, zV;
        Vector3 baseLocalPos; Quaternion baseLocalRot;

        void Start()
        {
            mot = GetComponent<PipaVerse.Motorista>();
            dano = GetComponent<DanoVeiculo>();
            if (ficha == null) ficha = TabelaHandling.Ficha(TabelaHandling.ModeloDoNome(name));
            Medir();
            if (carroceria == null && criarPivo) CriarPivo();
            if (carroceria != null) { baseLocalPos = carroceria.localPosition; baseLocalRot = carroceria.localRotation; }
        }

        void Medir()
        {
            var vr = GetComponent<PipaVerse.VeiculoRodas>();
            if (vr != null && vr.rodas != null && vr.rodas.Length > 1)
            {
                float zmin = float.MaxValue, zmax = float.MinValue, xmin = float.MaxValue, xmax = float.MinValue;
                foreach (var w in vr.rodas) { if (w.roda == null) continue; var l = transform.InverseTransformPoint(w.roda.position); zmin = Mathf.Min(zmin, l.z); zmax = Mathf.Max(zmax, l.z); xmin = Mathf.Min(xmin, l.x); xmax = Mathf.Max(xmax, l.x); }
                if (zmax > zmin) EntreEixos = zmax - zmin;
                if (xmax > xmin) Bitola = xmax - xmin;
            }
            if (alturaCM <= 0f)
            {
                var bc = GetComponent<BoxCollider>();
                alturaCM = bc != null ? Mathf.Max(0.3f, (bc.center.y - bc.size.y * 0.5f) + bc.size.y * 0.4f) : 0.55f;
                alturaCM = Mathf.Max(0.3f, alturaCM + ficha.centroMassa.y);
            }
        }

        /// <summary>Move as malhas da carroceria (não rodas, não colisores) para um filho "Carroceria_GTA4" na origem.</summary>
        void CriarPivo()
        {
            var vr = GetComponent<PipaVerse.VeiculoRodas>();
            var piv = new GameObject("Carroceria_GTA4").transform;
            piv.SetParent(transform, false);
            var filhos = new System.Collections.Generic.List<Transform>();
            foreach (Transform c in transform) filhos.Add(c);
            foreach (var c in filhos)
            {
                if (c == piv) continue;
                if (c.GetComponentInChildren<Collider>(true) != null) continue;           // colisores ficam (a física não mexe)
                if (c.GetComponentInChildren<Light>(true) != null && c.name.StartsWith("Luz_")) continue;
                bool temRoda = false;
                if (vr != null && vr.rodas != null)
                    foreach (var w in vr.rodas) if ((w.roda != null && w.roda.IsChildOf(c)) || (w.pivo != null && w.pivo.IsChildOf(c))) { temRoda = true; break; }
                var n = c.name.ToLowerInvariant();
                if (temRoda || n.Contains("roda") || n.Contains("wheel") || n.Contains("pneu") || n.Contains("tire")) continue;
                if (c.GetComponentInChildren<Renderer>(true) == null) continue;
                c.SetParent(piv, true);
            }
            carroceria = piv.childCount > 0 ? piv : null;
            if (carroceria == null) Destroy(piv.gameObject);
        }

        // ------------------------------------------------------------------ números para o Motorista (VEI-02/04/07)

        /// <summary>Arrancada disponível a v (m/s²): Tf·g·(1 − v/vMax) × troca × dano. Piso de 0,4 para não travar em rampa.</summary>
        public float ALong(float v) => Mathf.Max(0.4f, ficha.Aceleracao(v) * FatorTroca * (dano != null ? Mathf.Max(0.2f, dano.FatorForca) : 1f));
        /// <summary>Freada normal da classe: base × (Tb/0,22), limitada a μ·g.</summary>
        public float AFreio => Mathf.Min(freioBase * ficha.freio / 0.22f, ficha.muPico * FichaVeiculo.G * 0.5f);
        /// <summary>Freada de emergência (VEI-07): 6,5·(Tb/0,22) limitada a μ·g; sem ABS, trava e perde 15%.</summary>
        public float AEmerg => ficha.DesacelFreio * (ficha.abs ? 1f : ficha.muDerrapando / ficha.muPico);
        /// <summary>Lateral-alvo nas curvas (VEI-07): 2,5·(μ/1,19).</summary>
        public float ALateral => ficha.LateralAlvo(lateralBase);
        /// <summary>Raio mínimo de curva (VEI-07): L/tan(Ts).</summary>
        public float RaioMinimo => ficha.RaioMinimo(EntreEixos);
        /// <summary>Distância de frenagem normal da classe a v (m) — para a regra "2 s + d_frenagem".</summary>
        public float DistFrenagem(float v) => v * v / (2f * AFreio);
        /// <summary>A curva de raio r cabe neste veículo? (ônibus não vira na esquina apertada da favela; VEI-12 "grande")</summary>
        public bool CabeNaCurva(float raio) => raio >= RaioMinimo * (ficha.grande ? 1.15f : 1f);

        /// <summary>Atalho estático para o TrafegoCidade: a dinâmica do carro, ou null (usa as constantes antigas).</summary>
        public static DinamicaTrafego De(Component c) => c != null ? c.GetComponent<DinamicaTrafego>() : null;

        // ------------------------------------------------------------------ medição + carroceria

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            var p = transform.position; float yaw = transform.eulerAngles.y;
            if (!iniciado) { posAnt = p; yawAnt = yaw; iniciado = true; return; }
            var d = p - posAnt; float vy = d.y / dt; d.y = 0f;
            if (d.sqrMagnitude > 25f) { posAnt = p; yawAnt = yaw; vAnt = 0f; vyAnt = 0f; return; }   // teleporte (reaparecer)
            float v = mot != null ? mot.v : Vector3.Dot(d, transform.forward) / dt;
            float yawRate = Mathf.DeltaAngle(yawAnt, yaw) * Mathf.Deg2Rad / dt;
            float aLong = (v - vAnt) / dt, aVert = (vy - vyAnt) / dt;
            AceleracaoLong = Mathf.Lerp(AceleracaoLong, aLong, 1f - Mathf.Exp(-dt / 0.12f));
            AceleracaoLat = Mathf.Lerp(AceleracaoLat, v * yawRate, 1f - Mathf.Exp(-dt / 0.12f));
            Velocidade = v; posAnt = p; yawAnt = yaw; vAnt = v; vyAnt = vy;
            int m = ficha.Marcha(v); if (m != Marcha) { if (m > Marcha) fimTroca = Time.time + 0.25f; Marcha = m; }

            if (carroceria == null) return;
            if ((p - PipaVerse.TrafegoCidade.Olho).sqrMagnitude > distanciaVisual * distanciaVisual && PipaVerse.TrafegoCidade.Olho != Vector3.zero) return;

            // VEI-05: ω = 2πf com f da ficha; ζ da ficha
            float w = 2f * Mathf.PI * Mathf.Max(0.5f, ficha.Frequencia(4)), zeta = ficha.Zeta;
            // VEI-08 alvos: arfagem θ ≈ m·a·h/kArf (kArf ≈ k·L²/2·2 eixos); rolagem φ ≈ m·aLat·h/kRol
            float kArf = (ficha.Mola(4, true) + ficha.Mola(4, false)) * EntreEixos * EntreEixos / 2f;
            float thAlvo = Mathf.Clamp(-ficha.massa * AceleracaoLong * alturaCM / Mathf.Max(1f, kArf), -anguloMax * Mathf.Deg2Rad, anguloMax * Mathf.Deg2Rad);
            float phAlvo = Mathf.Clamp(ficha.Rolagem(AceleracaoLat, alturaCM, Bitola), -anguloMax * Mathf.Deg2Rad, anguloMax * Mathf.Deg2Rad);
            Oscilar(ref th, ref thV, thAlvo, w, zeta, 0f, dt);
            Oscilar(ref ph, ref phV, phAlvo, w, zeta, 0f, dt);
            Oscilar(ref z, ref zV, 0f, w, zeta, -Mathf.Clamp(aVert, -30f, 30f), dt);          // lombada: a carroceria "atrasa" e quica
            z = Mathf.Clamp(z, ficha.cursoBaixo, ficha.cursoCima);

            // arfagem: nariz desce na freada (θ>0 em torno do eixo X); rolagem: corpo para fora da curva
            carroceria.localRotation = baseLocalRot * Quaternion.Euler(th * Mathf.Rad2Deg, 0f, ph * Mathf.Rad2Deg);
            carroceria.localPosition = baseLocalPos + Vector3.up * (z + ficha.suspensaoLevanta);
        }

        /// <summary>Mola-massa de 1 grau: x'' = ω²(alvo − x) − 2ζωx' + forçante.</summary>
        static void Oscilar(ref float x, ref float xv, float alvo, float w, float zeta, float forcante, float dt)
        {
            int passos = Mathf.CeilToInt(dt / 0.01f);                  // passo fixo pequeno (estável até 3 Hz)
            float h = dt / passos;
            for (int i = 0; i < passos; i++)
            {
                float a = w * w * (alvo - x) - 2f * zeta * w * xv + forcante;
                xv += a * h; x += xv * h;
            }
        }
    }
}

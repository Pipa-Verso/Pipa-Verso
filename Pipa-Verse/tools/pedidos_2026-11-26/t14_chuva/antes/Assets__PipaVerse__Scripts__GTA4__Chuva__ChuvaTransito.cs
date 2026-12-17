using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva etapa 4 — trânsito (GTA IV: faróis de dia na chuva, direção mais cuidadosa, spray das rodas no asfalto molhado).
    /// • Faróis: LuzesVeiculo.forcarFarol = true nos carros do trânsito enquanto chove (a API que já existia); volta ao automático
    ///   (noite) quando seca. Só solta o que ela mesma forçou.
    /// • Velocidade e distância: TrafegoCidade.FatorVelocidadeClima (limite dos trechos × até 0,82 na tempestade) e
    ///   FatorDistanciaClima (folga ao carro da frente "3 m + 1,2 s × v" × até 1,6), pela umidade do chão (ClimaVeiculos.Umidade:
    ///   o asfalto continua escorregadio um tempo depois que a chuva para).
    /// • Limpador de para-brisa: NÃO há malha de limpador em nenhum dos 14 veículos (procurado nos .glb e prefabs) — não foi
    ///   inventado. Fica o som em Assets/Vehicle_Essentials/Vehicle_Car/Vehicle_Car_Wiper para quando houver malha.
    /// • Spray: UM sistema de partículas no mundo (máx. <see cref="maxParticulas"/>), emitido à mão atrás das rodas traseiras dos
    ///   <see cref="maxCarros"/> carros mais perto da câmera (até <see cref="raioSpray"/> m), proporcional à velocidade e à umidade.
    /// </summary>
    public class ChuvaTransito : MonoBehaviour
    {
        [Range(0.5f, 1f)] public float velocidadeTempestade = 0.82f;
        [Range(1f, 2f)] public float distanciaTempestade = 1.6f;
        public float raioSpray = 32f;
        public int maxCarros = 8;
        public int maxParticulas = 360;
        [Tooltip("Velocidade mínima (m/s) para levantar água.")] public float vMinSpray = 3.5f;

        readonly HashSet<LuzesVeiculo> faroisForcados = new HashSet<LuzesVeiculo>();
        readonly Dictionary<Motorista, LuzesVeiculo> luzes = new Dictionary<Motorista, LuzesVeiculo>();
        float proximoFarol, proximaLista, acumEmitir;
        bool farolLigado;
        ParticleSystem spray; ParticleSystem.EmitParams ep;
        readonly List<VeiculoRodas> todasRodas = new List<VeiculoRodas>();
        readonly List<(VeiculoRodas r, float d2)> perto = new List<(VeiculoRodas, float)>();
        readonly Dictionary<VeiculoRodas, Vector3> posAnt = new Dictionary<VeiculoRodas, Vector3>();

        void OnDisable()
        {
            TrafegoCidade.FatorVelocidadeClima = 1f; TrafegoCidade.FatorDistanciaClima = 1f;
            foreach (var l in faroisForcados) if (l != null) l.forcarFarol = null;
            faroisForcados.Clear(); farolLigado = false;
        }

        void Update()
        {
            float umid = ClimaVeiculos.Umidade, c = ClimaHorario.Chuva;
            // direção: pela umidade do chão (sobe com a chuva, seca devagar) — também vale em missão (é física de pista)
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.9f, Mathf.Max(umid, c * 0.8f)));
            TrafegoCidade.FatorVelocidadeClima = Mathf.Lerp(1f, velocidadeTempestade, k);
            TrafegoCidade.FatorDistanciaClima = Mathf.Lerp(1f, distanciaTempestade, k);

            if (Time.time >= proximoFarol) { proximoFarol = Time.time + 1f; Farois(c); }
            Spray(umid, Time.deltaTime);
        }

        void Farois(float c)
        {
            bool ligar = farolLigado ? c > 0.06f : c > 0.15f;
            farolLigado = ligar;
            var tc = TrafegoCidade.Instancia;
            if (ligar && tc != null)
            {
                foreach (var mo in tc.Motoristas)
                {
                    if (mo == null) continue;
                    if (!luzes.TryGetValue(mo, out var l) || l == null) { l = mo.GetComponent<LuzesVeiculo>(); if (l == null) continue; luzes[mo] = l; }   // o VeiculoGTA põe no Start
                    if (l.forcarFarol == null) { l.forcarFarol = true; faroisForcados.Add(l); }
                }
            }
            else if (!ligar && faroisForcados.Count > 0)
            {
                foreach (var l in faroisForcados) if (l != null && l.forcarFarol == true) l.forcarFarol = null;
                faroisForcados.Clear();
            }
        }

        // ---------------------------------------------------------------- spray das rodas
        void CriarSpray()
        {
            var mat = EfeitosGTA4.Material(); if (mat == null) return;
            var go = new GameObject("SprayRodas_Chuva"); go.transform.SetParent(transform, false);
            spray = go.AddComponent<ParticleSystem>(); spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.sortingFudge = 2f;
            var m = spray.main; m.loop = true; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = maxParticulas; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); m.gravityModifier = 0.6f;
            m.startColor = new Color(0.86f, 0.89f, 0.93f, 0.22f);
            var e = spray.emission; e.enabled = false;                                      // emissão à mão (Emit)
            var sz = spray.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
            var col = spray.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            spray.Play();
        }

        void Spray(float umid, float dt)
        {
            if (umid < 0.2f) { if (spray != null && spray.particleCount == 0 && spray.isPlaying) spray.Pause(); return; }
            if (spray == null) { CriarSpray(); if (spray == null) return; }
            if (!spray.isPlaying) spray.Play();
            if (Time.time >= proximaLista)
            {
                proximaLista = Time.time + 2f;
                todasRodas.Clear(); todasRodas.AddRange(FindObjectsByType<VeiculoRodas>(FindObjectsSortMode.None));
            }
            var olho = VistaCamera.Olho;
            perto.Clear();
            foreach (var vr in todasRodas)
            {
                if (vr == null || !vr.isActiveAndEnabled || vr.rodas == null || vr.rodas.Length == 0) continue;
                float d2 = (vr.transform.position - olho).sqrMagnitude;
                if (d2 < raioSpray * raioSpray) perto.Add((vr, d2));
            }
            perto.Sort((a, b) => a.d2.CompareTo(b.d2));
            // ~60 partículas/s por carro a 15 m/s com chão encharcado; mais devagar, menos
            acumEmitir += dt;
            if (acumEmitir < 1f / 30f) return;
            float passo = acumEmitir; acumEmitir = 0f;
            int n = Mathf.Min(maxCarros, perto.Count);
            for (int i = 0; i < n; i++)
            {
                var vr = perto[i].r; var t = vr.transform;
                var pos = t.position;
                posAnt.TryGetValue(vr, out var pa); posAnt[vr] = pos;
                if (pa == Vector3.zero) continue;
                var vel = (pos - pa) / passo; vel.y = 0f; float v = vel.magnitude;
                if (v < vMinSpray || v > 60f) continue;
                var frente = vel / v;
                float taxa = Mathf.Clamp01((v - vMinSpray) / 12f) * Mathf.Clamp01((umid - 0.2f) / 0.6f) * 60f * passo;
                foreach (var rd in vr.rodas)
                {
                    if (rd == null || rd.roda == null) continue;
                    // só as de trás (atrás do centro do carro, no sentido em que anda)
                    if (Vector3.Dot(rd.roda.position - pos, frente) > 0f) continue;
                    int q = Mathf.FloorToInt(taxa) + (Random.value < taxa % 1f ? 1 : 0);
                    var contato = rd.roda.position - Vector3.up * (rd.raio * 0.9f) - frente * rd.raio;
                    for (int j = 0; j < q; j++)
                    {
                        ep.position = contato + Random.insideUnitSphere * 0.12f;
                        ep.velocity = -frente * (v * Random.Range(0.08f, 0.2f)) + Vector3.up * Random.Range(0.6f, 1.6f) + Random.insideUnitSphere * 0.4f + vel * 0.6f;
                        ep.startSize = Random.Range(0.18f, 0.45f);
                        ep.applyShapeToPosition = false;
                        spray.Emit(ep, 1);
                    }
                }
            }
        }
    }
}

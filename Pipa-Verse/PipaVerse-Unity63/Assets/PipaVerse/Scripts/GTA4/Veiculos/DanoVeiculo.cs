using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// VEI-11: dano de colisão, arma, deformação e motor (Dc/Dw/Dd/De do handling.dat).
    ///  • dano = Δv do impacto (impulso/massa, m/s) × Dc × pontosPorMS; motor −= dano × De (o motor "morre" antes da lataria);
    ///  • motor abaixo de 30%: fumaça e força × 0,6 (lida pelo CarroDirigivel/DinamicaTrafego em <see cref="FatorForca"/>);
    ///  • amassado barato: vértices perto do contato empurrados até Dd × 0,15 m no total (sem cortar a malha);
    ///  • anuncia BatidaCarro / Atropelamento no EventosUrbanos (núcleo comum).
    /// Carro com Rigidbody dinâmico: automático (OnCollisionEnter). Trânsito cinemático: o TrafegoCidade chama <see cref="RegistrarImpacto"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class DanoVeiculo : MonoBehaviour
    {
        public FichaVeiculo ficha;
        [Tooltip("Vida da carroceria (GTA IV: 1000)")] public float vidaMax = 1000f;
        [Tooltip("Vida do motor (GTA IV: 1000)")] public float motorMax = 1000f;
        [Tooltip("Pontos de dano por m/s de Δv no impacto (escala a calibrar)")] public float pontosPorMS = 40f;
        [Tooltip("Δv mínimo (m/s) para contar como batida")] public float dvMinimo = 1.5f;
        [Tooltip("VEI-11: abaixo desta fração do motor sai fumaça e a força cai")] [Range(0, 1)] public float limiteFumaca = 0.3f;
        [Tooltip("VEI-11: força com motor avariado (× 0,6)")] public float forcaAvariado = 0.6f;
        [Tooltip("VEI-11: amassado máximo = Dd × este valor (m)")] public float amassadoMax = 0.15f;
        [Tooltip("Raio do amassado em volta do contato (m)")] public float raioAmassado = 0.6f;
        [Tooltip("Fumaça do motor (opcional; liga abaixo de 30%)")] public ParticleSystem fumaca;
        public bool deformarMalha = true;

        public float Vida { get; private set; }
        public float Motor { get; private set; }
        public bool Destruido => Vida <= 0f;
        /// <summary>Multiplicador da força do motor: 1 inteiro, 0,6 avariado, 0 morto.</summary>
        public float FatorForca => Motor <= 0f ? 0f : Motor < motorMax * limiteFumaca ? forcaAvariado : 1f;

        class Malha { public MeshFilter mf; public Mesh mesh; public Vector3[] orig, atual; }
        readonly List<Malha> malhas = new List<Malha>();
        bool malhasProntas; float ultimoAnuncio = -9f;
        Rigidbody rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (ficha == null) { var cd = GetComponent<CarroDirigivel>(); ficha = cd != null && cd.ficha != null ? cd.ficha : TabelaHandling.Ficha(TabelaHandling.ModeloDoNome(name)); }
            Vida = vidaMax; Motor = motorMax;
            if (fumaca != null) fumaca.Stop();
        }

        void OnCollisionEnter(Collision c)
        {
            if (rb == null || rb.isKinematic) return;
            float dv = c.impulse.magnitude / Mathf.Max(1f, rb.mass);
            if (c.contactCount == 0) return;
            var ct = c.GetContact(0);
            var dentro = ct.normal;                                                       // sempre apontando para dentro do carro
            if (Vector3.Dot(rb.worldCenterOfMass - ct.point, dentro) < 0f) dentro = -dentro;
            RegistrarImpacto(ct.point, dentro * dv, c.collider != null ? c.collider.gameObject : null);
        }

        /// <summary>Impacto em ponto (mundo) com Δv (m/s, direção para dentro do carro). Também para o trânsito cinemático.</summary>
        public void RegistrarImpacto(Vector3 ponto, Vector3 deltaV, GameObject outro)
        {
            float dv = deltaV.magnitude;
            if (dv < dvMinimo) return;
            float d = dv * ficha.danoColisao * pontosPorMS;
            Vida = Mathf.Max(0f, Vida - d);
            Motor = Mathf.Max(0f, Motor - d * ficha.danoMotor);
            LigarFumaca();
            if (dv > 6f) EfeitosGTA4.Faisca(ponto, -deltaV);   // 16/10: faísca na batida forte (sem asset)
            if (deformarMalha) Amassar(ponto, deltaV.normalized, Mathf.Clamp01(dv / 15f));
            Anunciar(ponto, outro);
        }

        /// <summary>VEI-11 Dw: tiro/golpe de arma (carro-forte 0,3).</summary>
        public void TomarDanoArma(float pontos)
        {
            Vida = Mathf.Max(0f, Vida - pontos * ficha.danoArma);
            Motor = Mathf.Max(0f, Motor - pontos * ficha.danoArma * 0.5f);
            LigarFumaca();
        }

        // 16/10: VEI-11 sem asset — sem ParticleSystem arrastado no Inspector, a fumaça é montada aqui na 1ª vez que o motor fica
        // avariado (abaixo de limiteFumaca): no capô (frente/cima da caixa das malhas), cinza, sobe e se espalha com o vento do carro.
        // Material: Resources/GTA4/FumacaMotor (menu "Pipa Verse/GTA4/Criar material da fumaça"); sem ele, não há fumaça (aviso 1×).
        void LigarFumaca()
        {
            if (Motor >= motorMax * limiteFumaca) return;
            if (fumaca == null) fumaca = CriarFumaca();
            if (fumaca != null && !fumaca.isPlaying) fumaca.Play();
        }

        ParticleSystem CriarFumaca()
        {
            var matFumaca = EfeitosGTA4.Material(); if (matFumaca == null) return null;
            // capô: frente e topo da caixa das malhas do carro (no espaço local)
            var b = new Bounds(); bool tem = false;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                var lb = transform.InverseTransformPoint(r.bounds.center); var ext = transform.InverseTransformVector(r.bounds.extents);
                var bb = new Bounds(lb, new Vector3(Mathf.Abs(ext.x), Mathf.Abs(ext.y), Mathf.Abs(ext.z)) * 2f);
                if (!tem) { b = bb; tem = true; } else b.Encapsulate(bb);
            }
            var go = new GameObject("FumacaMotor_GTA4");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = tem ? new Vector3(b.center.x, b.max.y - 0.1f, b.max.z - b.size.z * 0.18f) : new Vector3(0f, 1f, 1.5f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); m.startColor = new Color(0.32f, 0.32f, 0.32f, 0.55f); m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 60; m.gravityModifier = -0.05f;
            var e = ps.emission; e.rateOverTime = 14f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f; sh.radius = 0.25f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.4f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(0.35f, 0.35f, 0.35f), 0f), new GradientColorKey(new Color(0.55f, 0.55f, 0.55f), 1f) },
                                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rnd = go.GetComponent<ParticleSystemRenderer>(); rnd.sharedMaterial = matFumaca; rnd.renderMode = ParticleSystemRenderMode.Billboard;
            rnd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rnd.receiveShadows = false;
            return ps;
        }

        public void Consertar() { Vida = vidaMax; Motor = motorMax; if (fumaca != null) fumaca.Stop(); foreach (var m in malhas) { m.orig.CopyTo(m.atual, 0); m.mesh.vertices = m.atual; m.mesh.RecalculateNormals(); } }

        void Anunciar(Vector3 ponto, GameObject outro)
        {
            if (Time.time - ultimoAnuncio < 0.5f) return;
            ultimoAnuncio = Time.time;
            bool gente = outro != null && (outro.layer == PipaVerse.Tri.CamadaMoradores || outro.layer == PipaVerse.Tri.CamadaJogador);
            if (gente) EventosUrbanos.Anunciar(TipoEvento.Atropelamento, ponto, gameObject, outro);
            else EventosUrbanos.Anunciar(TipoEvento.BatidaCarro, ponto, gameObject, outro != null && outro.GetComponentInParent<Rigidbody>() != null ? outro.GetComponentInParent<Rigidbody>().gameObject : outro);
        }

        void PrepararMalhas()
        {
            malhasProntas = true;
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                var n = mf.name.ToLowerInvariant();
                if (n.Contains("roda") || n.Contains("wheel") || n.Contains("pneu") || n.Contains("tire") || n.Contains("pedal")) continue;
                var sm = mf.sharedMesh;
                if (sm == null || !sm.isReadable || sm.vertexCount > 30000) continue;   // malha não legível ou pesada: sem amassado
                var r = mf.GetComponent<Renderer>(); if (r != null && r.isPartOfStaticBatch) continue;
                var copia = Instantiate(sm); copia.name = sm.name + "_amassado";
                mf.sharedMesh = copia;
                var v = copia.vertices;
                malhas.Add(new Malha { mf = mf, mesh = copia, orig = (Vector3[])v.Clone(), atual = v });
            }
        }

        void Amassar(Vector3 ponto, Vector3 dirMundo, float forca)
        {
            if (!malhasProntas) PrepararMalhas();
            float max = ficha.danoDeformacao * amassadoMax;
            foreach (var m in malhas)
            {
                var tf = m.mf.transform;
                var pL = tf.InverseTransformPoint(ponto);
                var dL = tf.InverseTransformVector(dirMundo * max * forca);
                float raioL = raioAmassado / Mathf.Max(0.001f, tf.lossyScale.x);
                float maxL = max / Mathf.Max(0.001f, tf.lossyScale.x);
                bool mudou = false;
                for (int i = 0; i < m.atual.Length; i++)
                {
                    float dist = (m.atual[i] - pL).magnitude; if (dist > raioL) continue;
                    float peso = 1f - dist / raioL; peso *= peso;
                    var novo = m.atual[i] + dL * peso;
                    var desloc = novo - m.orig[i];
                    if (desloc.magnitude > maxL) novo = m.orig[i] + desloc.normalized * maxL;   // VEI-11: nunca mais que Dd × 0,15 m
                    m.atual[i] = novo; mudou = true;
                }
                if (mudou) { m.mesh.vertices = m.atual; m.mesh.RecalculateNormals(); m.mesh.RecalculateBounds(); }
            }
        }

        void OnDestroy() { foreach (var m in malhas) if (m.mesh != null) Destroy(m.mesh); }
    }
}

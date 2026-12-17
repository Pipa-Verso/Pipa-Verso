using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.GTA4
{
    // CAM-01 / EXE-21 — Desfoque de movimento por situação. Origem: GTA IV common\data\visualSettings.dat
    // (cam.followped.blur.*, cam.followvehicle.blur.*, cam.aimweapon.blur.*, cam.game.blur.wasted/busted, cam.intermezzo.stuntjump.blur).
    // Usa o Volume GLOBAL que já existe na cena (perfil de execução, o asset não muda). Sem RenderTexture, sem câmera nova.
    public enum SituacaoDesfoque { DanoAPe, Queda, DanoMirando, VelocidadeVeiculo, BatidaVeiculo, Desmaio, Preso, SaltoDuble }

    [System.Serializable]
    public class EnvelopeDesfoque
    {
        public SituacaoDesfoque situacao;
        [Tooltip("Valor do blur no visualSettings.dat.")] public float valor = 0.025f;
        [Tooltip("Ataque (s) — tempo para chegar ao valor.")] public float ataque = 0.1f;
        [Tooltip("Sustentação (s) — tempo no valor (cam.*.blur.time).")] public float sustenta = 0.5f;
        [Tooltip("Decaimento (s).")] public float decai = 0.3f;
        [Tooltip("Teto (cap) desta situação.")] public float teto = 0.3f;
        public EnvelopeDesfoque() { }
        public EnvelopeDesfoque(SituacaoDesfoque s, float v, float a, float su, float d, float t) { situacao = s; valor = v; ataque = a; sustenta = su; decai = d; teto = t; }
    }

    [DefaultExecutionOrder(850)]
    public class DesfoqueSituacao : MonoBehaviour
    {
        [Header("Envelopes (visualSettings.dat do GTA IV)")]
        public List<EnvelopeDesfoque> envelopes = new List<EnvelopeDesfoque>
        {
            new EnvelopeDesfoque(SituacaoDesfoque.DanoAPe,      0.025f, 0.1f,  0.5f, 0.3f, 0.3f), // cam.followped.blur.damage 0.025, 500 ms, ataque 0.1, decai 0.3, cap 0.3
            new EnvelopeDesfoque(SituacaoDesfoque.DanoMirando,  0.1f,   0.05f, 1.0f, 0.3f, 1f),   // cam.aimweapon.blur.damage 0.1, 1000 ms, interp 0.05, cap 1
            new EnvelopeDesfoque(SituacaoDesfoque.BatidaVeiculo,0.03f,  0.05f, 0.5f, 0.3f, 0.3f), // cam.followvehicle.blur.damage 0.03 por 500 ms
            new EnvelopeDesfoque(SituacaoDesfoque.Desmaio,      0.1f,   1.0f,  9999f,0.5f, 0.3f), // cam.game.blur.wasted 0.1, entra em 1000 ms
            new EnvelopeDesfoque(SituacaoDesfoque.Preso,        0.1f,   1.0f,  9999f,0.5f, 0.3f), // cam.game.blur.busted 0.1, 1000 ms
            new EnvelopeDesfoque(SituacaoDesfoque.SaltoDuble,   0.02f,  0.2f,  1.0f, 0.5f, 0.3f), // cam.intermezzo.stuntjump.blur 0.02
        };

        [Header("Contínuos (dependem de velocidade)")]
        [Tooltip("cam.followped.blur.falling: 0.1, de 3 a 10 m/s de queda.")]
        public float quedaValor = 0.1f; public float quedaInicio = 3f, quedaFim = 10f;
        [Tooltip("cam.followvehicle.blur.speed: 0.2 começando a 25 m/s, máximo a 50 m/s, cap 0.3.")]
        public float velocidadeValor = 0.2f; public float velocidadeInicio = 25f, velocidadeFim = 50f, velocidadeTeto = 0.3f;

        [Header("Mapeamento para o MotionBlur do URP")]
        [Tooltip("O blur do GTA vai de 0 a ~0,3; o URP vai de 0 a 1. intensidade URP = blur × escala.")]
        public float escalaUrp = 3f;
        [Tooltip("Teto geral do desfoque (soma de tudo) no valor GTA.")]
        public float tetoGeral = 0.3f;

        MotionBlur blur; float blurBase; bool criouOverride;
        struct Ativo { public EnvelopeDesfoque e; public float t0, intensidade; public bool solto; public float tSolto; public float nivelAoSoltar; }
        readonly List<Ativo> ativos = new List<Ativo>();
        float alvoQueda, alvoVelocidade;
        static DesfoqueSituacao instancia;
        static float proximaBusca;
        public static DesfoqueSituacao Instancia { get { if (instancia == null && Time.unscaledTime >= proximaBusca) { proximaBusca = Time.unscaledTime + 2f; instancia = FindFirstObjectByType<DesfoqueSituacao>(); } return instancia; } }

        /// <summary>Valor atual (escala do GTA, 0–0,3).</summary>
        public float Atual { get; private set; }

        void Awake() { instancia = this; }

        void Start()
        {
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!v.isGlobal || v.sharedProfile == null) continue;
                var perfil = v.profile;                                  // instância de execução
                if (!perfil.TryGet(out blur)) { blur = perfil.Add<MotionBlur>(false); criouOverride = true; }
                blurBase = blur.intensity.overrideState ? blur.intensity.value : 0f;
                blur.active = true;
                blur.intensity.overrideState = true;
                // modo: o padrão do URP (CameraOnly) — só o movimento da câmera borra, igual ao GTA
                break;
            }
            if (blur == null) Debug.LogWarning("[DesfoqueSituacao] nenhum Volume global na cena — desfoque desligado.");
        }

        /// <summary>Dispara um envelope (dano, batida...). intensidade 0–1 escala o valor.</summary>
        public static void Disparar(SituacaoDesfoque s, float intensidade = 1f)
        {
            var d = Instancia; if (d == null) return;
            foreach (var e in d.envelopes) if (e.situacao == s) { d.ativos.Add(new Ativo { e = e, t0 = Time.time, intensidade = intensidade }); return; }
        }

        /// <summary>Solta os envelopes "presos" (desmaio/preso) para decair.</summary>
        public static void Soltar(SituacaoDesfoque s)
        {
            var d = Instancia; if (d == null) return;
            for (int i = 0; i < d.ativos.Count; i++)
            {
                var a = d.ativos[i]; if (a.e.situacao != s || a.solto) continue;
                a.nivelAoSoltar = d.Nivel(a, Time.time); a.solto = true; a.tSolto = Time.time; d.ativos[i] = a;
            }
        }

        /// <summary>Queda livre (m/s, positivo para baixo) — chamado todo quadro pelo CameraReage.</summary>
        public static void InformarQueda(float velocidadeQueda)
        {
            var d = Instancia; if (d == null) return;
            d.alvoQueda = d.quedaValor * Mathf.InverseLerp(d.quedaInicio, d.quedaFim, velocidadeQueda);
        }

        /// <summary>Velocidade do veículo (m/s) — chamado todo quadro pelo CameraReage.</summary>
        public static void InformarVelocidadeVeiculo(float ms)
        {
            var d = Instancia; if (d == null) return;
            d.alvoVelocidade = Mathf.Min(d.velocidadeTeto, d.velocidadeValor * Mathf.InverseLerp(d.velocidadeInicio, d.velocidadeFim, ms));
        }

        float Nivel(Ativo a, float t)
        {
            var e = a.e;
            if (a.solto) return a.nivelAoSoltar * (1f - Mathf.Clamp01((t - a.tSolto) / Mathf.Max(0.01f, e.decai)));
            float u = t - a.t0;
            float v;
            if (u < e.ataque) v = u / Mathf.Max(0.001f, e.ataque);
            else if (u < e.ataque + e.sustenta) v = 1f;
            else v = 1f - (u - e.ataque - e.sustenta) / Mathf.Max(0.01f, e.decai);
            return Mathf.Min(e.teto, e.valor * a.intensidade) * Mathf.Clamp01(v);
        }

        void LateUpdate()
        {
            float t = Time.time, total = 0f;
            for (int i = ativos.Count - 1; i >= 0; i--)
            {
                var a = ativos[i];
                float n = Nivel(a, t);
                bool acabou = a.solto ? t - a.tSolto > a.e.decai : t - a.t0 > a.e.ataque + a.e.sustenta + a.e.decai;
                if (acabou) { ativos.RemoveAt(i); continue; }
                total = Mathf.Max(total, n);
            }
            total = Mathf.Max(total, alvoQueda, alvoVelocidade);
            Atual = Mathf.Min(tetoGeral, total);
            alvoQueda = Mathf.MoveTowards(alvoQueda, 0f, Time.deltaTime * 0.5f);         // some se ninguém informar
            alvoVelocidade = Mathf.MoveTowards(alvoVelocidade, 0f, Time.deltaTime * 0.5f);
            if (blur != null) blur.intensity.value = Mathf.Clamp01(blurBase + Atual * escalaUrp);
        }

        void OnDisable()
        {
            if (blur == null) return;
            blur.intensity.value = blurBase;
            if (criouOverride) blur.active = false;
        }
    }
}

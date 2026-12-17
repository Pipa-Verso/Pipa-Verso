using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace PipaVerse.GTA4
{
    public enum FonteImpacto { Carro, Jogador, Npc }

    /// <summary>
    /// MUN-08/09 + VEI-19 — Sensor de choque com objetos de rua. Vai em carro (trânsito cinemático e carro com física), jogador e
    /// morador. A cada passo varre a caixa do corpo na direção do movimento (BoxCast até v·dt·2 + 15 cm) e, para cada objeto de rua
    /// registrado que vai ser tocado, entrega ImpactoMundo com J = m_reduzida × v_normal × (1 + e) ANTES do contato — assim o
    /// objeto já está solto quando o corpo chega (o carro não para seco num cone parado, como no GTA).
    /// Velocidade: Rigidbody dinâmico → linearVelocity (FixedUpdate); senão → variação da posição (LateUpdate), porque o trânsito
    /// e o CharacterController se movem no Update.
    /// </summary>
    [DisallowMultipleComponent]
    public class SensorImpactoMundo : MonoBehaviour
    {
        public FonteImpacto fonte = FonteImpacto.Carro;
        [Tooltip("Massa de quem bate (kg).")] public float massa = 1200f;
        [Tooltip("Abaixo desta velocidade não testa nada (m/s).")] public float velocidadeMinima = 1f;
        [Tooltip("Restituição do choque (J = m_red · v · (1 + e)).")] public float restituicao = 0.3f;
        [Tooltip("Mesmo objeto só recebe outro impacto deste corpo depois de N s.")] public float intervaloMesmoObjeto = 0.5f;

        Rigidbody rb; Vector3 centroLocal, meia = new Vector3(0.3f, 0.9f, 0.3f); Vector3 ultimaPos, vel; bool tem;
        readonly Dictionary<int, float> ultimo = new Dictionary<int, float>();
        static readonly RaycastHit[] hits = new RaycastHit[24];
        public Vector3 Velocidade => vel;
        bool Dinamico => rb != null && !rb.isKinematic;

        /// <summary>Massa e limiar padrão por fonte (carro: ficha do VEI-01 se houver; ônibus pelo tamanho).</summary>
        public void Configurar(FonteImpacto f)
        {
            fonte = f;
            rb = GetComponent<Rigidbody>();
            MedirCaixa();
            switch (f)
            {
                case FonteImpacto.Carro:
                    var din = GetComponent<DinamicaTrafego>();
                    if (din != null && din.ficha != null) massa = din.ficha.massa;
                    else if (Dinamico) massa = rb.mass;
                    else massa = Vector3.Scale(meia, transform.lossyScale).z * 2f > 7.5f ? 9000f : 1200f;   // ônibus × carro
                    velocidadeMinima = 1f; restituicao = TabelaObjetosRua.Atual.restituicaoCarro;
                    break;
                case FonteImpacto.Jogador: massa = 75f; velocidadeMinima = 1.2f; restituicao = 0.2f; break;
                case FonteImpacto.Npc: massa = 70f; velocidadeMinima = 2.5f; restituicao = 0.2f; break;   // empurrado/correndo; andando (1,4 m/s) não derruba nada
            }
        }

        void Start() { if (rb == null) rb = GetComponent<Rigidbody>(); if (centroLocal == Vector3.zero) MedirCaixa(); }

        void MedirCaixa()
        {
            if (TryGetComponent<BoxCollider>(out var bc) && !bc.isTrigger) { centroLocal = bc.center; meia = bc.size * 0.5f; return; }
            if (TryGetComponent<CharacterController>(out var cc)) { centroLocal = cc.center; meia = new Vector3(cc.radius, cc.height * 0.5f, cc.radius); return; }
            if (TryGetComponent<CapsuleCollider>(out var cap)) { centroLocal = cap.center; meia = new Vector3(cap.radius, cap.height * 0.5f, cap.radius); return; }
            // sem colisor próprio: caixa das malhas (no espaço local)
            var rs = GetComponentsInChildren<Renderer>();
            bool primeiro = true; Vector3 mn = Vector3.zero, mx = Vector3.zero;
            foreach (var r in rs)
            {
                if (r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = transform.InverseTransformPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                    if (primeiro) { mn = mx = p; primeiro = false; } else { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
                }
            }
            if (!primeiro) { centroLocal = (mn + mx) * 0.5f; meia = (mx - mn) * 0.5f; }
            else { centroLocal = new Vector3(0f, 0.9f, 0f); meia = new Vector3(0.3f, 0.9f, 0.3f); }
        }

        void FixedUpdate()
        {
            if (!Dinamico) return;
            vel = rb.linearVelocity;
            Passo(Time.fixedDeltaTime, vel);
        }

        void LateUpdate()
        {
            if (Dinamico) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            var p = transform.position;
            if (!tem) { ultimaPos = p; tem = true; return; }
            var v = (p - ultimaPos) / dt; ultimaPos = p;
            if (v.sqrMagnitude > 60f * 60f) { vel = Vector3.zero; return; }   // teleporte (reposicionado pelo trânsito/missão)
            vel = Vector3.Lerp(vel, v, 0.6f);
            Passo(dt, vel);
        }

        void Passo(float dt, Vector3 v)
        {
            float s = v.magnitude;
            if (s < velocidadeMinima) return;
            var esc = transform.lossyScale;
            var meiaM = new Vector3(Mathf.Abs(meia.x * esc.x), Mathf.Abs(meia.y * esc.y), Mathf.Abs(meia.z * esc.z)) * 0.98f;
            var c = transform.TransformPoint(centroLocal);
            float alcance = s * dt * 2f + 0.15f;
            if (!RegistroObjetosRua.TemPerto(c, meiaM.magnitude + alcance + 2f)) return;
            var dir = v / s;
            int n = Physics.BoxCastNonAlloc(c, meiaM, dir, hits, transform.rotation, alcance, ~0, QueryTriggerInteraction.Ignore);
            float agora = Time.time;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                var o = RegistroObjetosRua.Objeto(h.collider);
                if (o == null || o.transform.IsChildOf(transform)) continue;
                int id = o.GetInstanceID();
                if (ultimo.TryGetValue(id, out var t) && agora - t < intervaloMesmoObjeto) continue;
                ultimo[id] = agora;
                bool sobreposto = h.distance <= 0f && h.point == Vector3.zero;
                var ponto = sobreposto ? PipaVerse.Tri.PontoMaisPerto(h.collider, c) : h.point;
                var nrm = sobreposto ? -dir : h.normal;
                float vn = Mathf.Max(Vector3.Dot(v, -nrm), s * 0.35f);   // raspão ainda conta um pouco
                if (o.Solto && o.TryGetComponent<Rigidbody>(out var orb) && !orb.isKinematic) vn = Mathf.Max(0f, Vector3.Dot(v - orb.linearVelocity, dir));
                float J = ImpactoMundo.ImpulsoChoque(massa, o.massa, vn, restituicao);
                if (J <= 0f) continue;
                bool antes = ImpactoMundo.SemEmpurrao; ImpactoMundo.SemEmpurrao = Dinamico;   // carro com física: o contato de verdade empurra
                try { ImpactoMundo.Aplicar(h.collider, J, ponto, dir, gameObject); }
                finally { ImpactoMundo.SemEmpurrao = antes; }
            }
            if (ultimo.Count > 64) ultimo.Clear();
        }
    }

    /// <summary>
    /// Golpe do jogador (Golpes.cs: socos no clique esquerdo, chutes no direito) acertando objetos de rua: no quadro do impacto de
    /// cada golpe (o mesmo Golpes.Impacto, 30 q/s) entrega um impulso na frente do jogador, à altura da mão ou do pé.
    /// Lê o estado do Golpes por reflexão (campos privados clipe/t/ativo) — não muda nada no Golpes aprovado.
    /// Impulso: soco 60 N·s (≈ 3 kg efetivos a 10 m/s, ida e volta), chute 120 N·s (≈ 8 kg de perna a 12 m/s × 1,25).
    /// </summary>
    public class GolpeObjetosRua : MonoBehaviour
    {
        public float impulsoSoco = 60f, impulsoChute = 120f, raio = 0.55f;
        Component golpes; Jogador jog;
        static FieldInfo fAtivo, fClipe, fT; static MethodInfo mImpacto, mAlcance; static bool refl;
        string ultimoClipe; float ultimoT; bool disparado;
        readonly object[] arg = new object[1];

        void Start()
        {
            golpes = GetComponent<Golpes>(); jog = GetComponent<Jogador>();
            if (!refl)
            {
                refl = true;
                var tp = typeof(Golpes); const BindingFlags I = BindingFlags.Instance | BindingFlags.NonPublic, S = BindingFlags.Static | BindingFlags.NonPublic;
                fAtivo = tp.GetField("ativo", I); fClipe = tp.GetField("clipe", I); fT = tp.GetField("t", I);
                mImpacto = tp.GetMethod("Impacto", S, null, new[] { typeof(string) }, null); mAlcance = tp.GetMethod("Alcance", S, null, new[] { typeof(string) }, null);
            }
            if (golpes == null || fAtivo == null || fClipe == null || fT == null || mImpacto == null) { Debug.LogWarning("[MUN-08] GolpeObjetosRua: Golpes mudou (campos não achados) — golpe em objeto desligado."); enabled = false; }
        }

        void Update()
        {
            bool ativo = (bool)fAtivo.GetValue(golpes);
            if (!ativo) { ultimoClipe = null; disparado = false; return; }
            var clipe = (string)fClipe.GetValue(golpes); float t = (float)fT.GetValue(golpes);
            if (clipe != ultimoClipe || t < ultimoT) { ultimoClipe = clipe; disparado = false; }
            ultimoT = t;
            if (disparado || clipe == null) return;
            arg[0] = clipe;
            float imp = (float)mImpacto.Invoke(null, arg);
            if (t * 30f < imp) return;
            disparado = true;
            float alcance = mAlcance != null ? (float)mAlcance.Invoke(null, arg) : 1.1f;
            bool chute = clipe.Contains("circular") || clipe.Contains("teep") || clipe.Contains("joelhada");
            var frente = jog != null ? Tri.Frente(jog.facing) : transform.forward;
            float altura = clipe.Contains("joelhada") ? 0.8f : chute ? 0.55f : 1.2f;
            var centro = transform.position + frente * (alcance * 0.85f) + Vector3.up * altura;
            ImpactoMundo.Golpe(centro, raio, chute ? impulsoChute : impulsoSoco, frente + Vector3.up * 0.15f, gameObject);
        }
    }
}

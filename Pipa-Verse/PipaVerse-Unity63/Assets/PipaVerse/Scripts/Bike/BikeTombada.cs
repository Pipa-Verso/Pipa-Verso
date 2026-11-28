using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 03/11/2026 (vídeo Bike_caiu, Eduardo: "bati a bicicleta e ela fica em pé, tinha que estar caída"): na batida a bike
    /// deixa de ser estacionada em pé (Pedalar.Soltar → Bicicleta.Estacionar) e vira um corpo físico que tomba de lado e
    /// repousa no chão de verdade. Colisão: uma caixa por peça (quadro, rodas, guidão, pedais… pela localBounds de cada
    /// renderer, no espaço da bike), então ela deita apoiada na ponta do guidão, no pedal e na lateral das rodas — nunca
    /// dentro do chão nem da rampa (o PhysX resolve o contato contra MeshCollider também). A caixa grande da bike (Bicicleta)
    /// fica como gatilho enquanto ela está deitada e volta ao normal quando alguém monta (ou <see cref="Levantar"/>).
    /// Parada, a bike vira estática (sem Rigidbody) e fica deitada até alguém montar.
    /// </summary>
    [DisallowMultipleComponent]
    public class BikeTombada : MonoBehaviour
    {
        /// <summary>Bike deitada (física ou já parada).</summary>
        public bool Deitada { get; private set; }
        /// <summary>Ainda caindo (Rigidbody dinâmico).</summary>
        public bool Caindo => rb != null && !rb.isKinematic;

        Bicicleta bike; Rigidbody rb; Transform caixas; BoxCollider caixaBike;
        bool caixaEraGatilho; float tParada, tInicio; Vector3 posInicio; Quaternion rotInicio;
        readonly List<Collider> ignorados = new List<Collider>();
        readonly List<Collider> pecas = new List<Collider>();
        static PhysicsMaterial materialPeca;

        ParametrosBikeQueda P => ParametrosBikeQueda.Padrao;

        /// <summary>
        /// Derruba a bike (chamar logo depois de tirar o ciclista: a bike já foi estacionada em pé onde ele estava).
        /// <paramref name="velocidade"/> = velocidade do ciclista na batida (m/s, mundo); <paramref name="corpo"/> = colisores do
        /// ciclista (ignorados até a bike parar — os dois começam no mesmo lugar e o PhysX os separaria com um tranco).
        /// </summary>
        public static BikeTombada Derrubar(Bicicleta b, Vector3 velocidade, IList<Collider> corpo = null)
        {
            if (b == null || b.Montada) return null;
            var t = b.GetComponent<BikeTombada>(); if (t == null) t = b.gameObject.AddComponent<BikeTombada>();
            t.Comecar(velocidade, corpo);
            return t;
        }

        /// <summary>Põe a bike de volta em pé (sem física) — recuperação, garagem, montar. Não move a bike.</summary>
        public static void Levantar(Bicicleta b)
        {
            if (b == null) return;
            var t = b.GetComponent<BikeTombada>(); if (t != null) t.Encerrar();
        }

        void Comecar(Vector3 velocidade, IList<Collider> corpo)
        {
            Encerrar();
            bike = GetComponent<Bicicleta>();
            caixaBike = GetComponent<BoxCollider>();
            if (caixaBike != null) { caixaEraGatilho = caixaBike.isTrigger; caixaBike.isTrigger = true; }
            CriarCaixasDasPecas();
            if (pecas.Count == 0) { Encerrar(); return; }
            if (corpo != null) foreach (var c in corpo) { if (c == null) continue; foreach (var p in pecas) Physics.IgnoreCollision(c, p, true); ignorados.Add(c); }

            rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = P.massaBike;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            // lado do tombo: para onde o ciclista ia de lado; sem componente lateral, para a esquerda (a bike parada já pende 2° para lá)
            var f = transform.forward; var dir = transform.right;
            float lateral = Vector3.Dot(velocidade, dir);
            float lado = lateral > 0.3f ? -1f : 1f;      // giro + em volta da frente = topo vai para a esquerda
            var v = velocidade * P.fracaoVelocidade; v = Vector3.ClampMagnitude(v, P.velocidadeMaxBike);
            rb.linearVelocity = v;
            rb.angularVelocity = f * (P.giroInicial * lado);
            Deitada = true; tParada = 0f; tInicio = Time.time; posInicio = transform.position; rotInicio = transform.rotation;
        }

        void CriarCaixasDasPecas()
        {
            if (materialPeca == null)
                materialPeca = new PhysicsMaterial("bike_peca") { dynamicFriction = P.atrito, staticFriction = P.atrito, bounciness = 0f,
                    frictionCombine = PhysicsMaterialCombine.Maximum, bounceCombine = PhysicsMaterialCombine.Minimum };
            var g = new GameObject("queda_colisores"); g.layer = gameObject.layer;
            caixas = g.transform; caixas.SetParent(transform, false);
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || r.transform == caixas) continue;
                var lb = r.localBounds;
                Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                for (int i = 0; i < 8; i++)
                {
                    var c = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var q = transform.InverseTransformPoint(r.transform.TransformPoint(c));
                    min = Vector3.Min(min, q); max = Vector3.Max(max, q);
                }
                var tam = max - min;
                if (tam.x < P.pecaMinima && tam.y < P.pecaMinima && tam.z < P.pecaMinima) continue;
                var bc = g.AddComponent<BoxCollider>();
                bc.center = (min + max) * 0.5f; bc.size = Vector3.Max(tam, Vector3.one * 0.005f);
                bc.sharedMaterial = materialPeca;
                pecas.Add(bc);
            }
        }

        void FixedUpdate()
        {
            if (!Deitada) return;
            if (bike != null && bike.Montada) { Encerrar(); return; }   // montaram: o Pedalar manda na bike (sem Rigidbody brigando)
            if (rb == null || rb.isKinematic) return;
            if (transform.position.y < posInicio.y - P.quedaMaxAbaixo)    // atravessou o chão: volta em pé onde caiu
            {
                Encerrar(); transform.SetPositionAndRotation(posInicio, rotInicio); return;
            }
            bool parada = rb.linearVelocity.magnitude < P.repousoVel && rb.angularVelocity.magnitude < P.repousoGiro;
            tParada = parada ? tParada + Time.fixedDeltaTime : 0f;
            if (tParada >= P.repousoTempo || Time.time - tInicio > P.tempoMax || rb.IsSleeping()) Assentar();
        }

        void Update()
        {
            if (Deitada && bike != null && bike.Montada) Encerrar();
        }

        // parou: vira estática (as caixas das peças ficam como colisor da bike deitada)
        void Assentar()
        {
            if (rb != null) { rb.isKinematic = true; Destroy(rb); rb = null; }
            SoltarIgnorados();
        }

        void SoltarIgnorados()
        {
            foreach (var c in ignorados) { if (c == null) continue; foreach (var p in pecas) if (p != null) Physics.IgnoreCollision(c, p, false); }
            ignorados.Clear();
        }

        void Encerrar()
        {
            if (rb != null) { rb.isKinematic = true; Destroy(rb); rb = null; }
            SoltarIgnorados();
            if (caixas != null) { caixas.gameObject.SetActive(false); Destroy(caixas.gameObject); caixas = null; }
            pecas.Clear();
            if (caixaBike != null && Deitada) caixaBike.isTrigger = caixaEraGatilho;
            Deitada = false;
        }

        void OnDestroy() => Encerrar();
    }
}

using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// VEI-17: carro que cai no lago boia e afunda (nPercentSubmerged) e barco que plana (bloco "%").
    /// Empuxo total = m·g·(fração submersa / (D/100)): o carro só equilibra o peso com 85% dentro d'água e afunda devagar;
    /// distribuído por 4–8 pontos do casco (cantos do colisor), com o CM da ficha à frente o motor desce primeiro.
    /// Arrasto linear MoveResXY·v e angular forte. Barco (forcaPlaneio > 0): planeio = AqPlaneForce·v² para cima na proa.
    /// Água: AguaMundo.Nivel (lagos do mapa). Precisa de Rigidbody dinâmico (CarroDirigivel ou carro solto).
    /// Para o carro afundar de vez, a "entrada de água" aumenta o D com o tempo (D sobe até 100+ em tempoAfundar s).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FlutuacaoVeiculo : MonoBehaviour
    {
        public FichaVeiculo ficha;
        [Tooltip("Pontos do casco (local). Vazio: 8 cantos do BoxCollider")] public Vector3[] pontos;
        [Tooltip("Tempo (s) até o carro encher d'água e afundar (5–15 s no relatório)")] public float tempoAfundar = 10f;
        [Tooltip("D final ao encher (>100 afunda)")] public float percentCheio = 115f;
        [Tooltip("Arrasto angular dentro d'água")] public float arrastoAngularAgua = 2.5f;
        [Tooltip("Altura do casco abaixo do ponto (m) considerada para a fração submersa")] public float alturaCasco = 1.2f;

        Rigidbody rb; float tempoNaAgua; float dragAng0; bool naAgua;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (ficha == null) { var cd = GetComponent<CarroDirigivel>(); ficha = cd != null && cd.ficha != null ? cd.ficha : TabelaHandling.Ficha(TabelaHandling.ModeloDoNome(name)); }
            if (pontos == null || pontos.Length == 0)
            {
                var bc = GetComponent<BoxCollider>();
                Vector3 c = bc != null ? bc.center : Vector3.up * 0.7f, h = bc != null ? bc.size * 0.5f : new Vector3(0.85f, 0.7f, 2f);
                alturaCasco = h.y * 2f;
                pontos = new Vector3[8]; int i = 0;
                for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) { pontos[i++] = c + new Vector3(x * h.x, -h.y, z * h.z); pontos[i++] = c + new Vector3(x * h.x * 0.5f, -h.y, z * h.z * 0.5f); }
            }
            dragAng0 = rb.angularDamping;
        }

        void FixedUpdate()
        {
            if (rb.isKinematic) return;
            float subTot = 0f; int dentro = 0;
            float D = ficha.percentSubmerso;
            if (ficha.forcaPlaneio <= 0f) D = Mathf.Lerp(ficha.percentSubmerso, percentCheio, Mathf.Clamp01(tempoNaAgua / Mathf.Max(0.1f, tempoAfundar)));
            float pesoPorPonto = rb.mass * FichaVeiculo.G / pontos.Length;
            foreach (var pl in pontos)
            {
                var p = transform.TransformPoint(pl);
                if (!NivelAgua(p, out float nivel)) continue;
                float prof = nivel - p.y; if (prof <= 0f) continue;
                float frac = Mathf.Clamp01(prof / alturaCasco);
                subTot += frac; dentro++;
                // VEI-17: empuxo = m·g·fração/(D/100), por ponto
                rb.AddForceAtPosition(Vector3.up * pesoPorPonto * frac / (D / 100f), p, ForceMode.Force);
                // arrasto linear MoveResXY (× massa: é resistência por kg no IV)
                var vp = rb.GetPointVelocity(p);
                rb.AddForceAtPosition(-vp * ficha.resistenciaAgua * rb.mass * 10f * frac / pontos.Length, p, ForceMode.Force);
            }
            naAgua = dentro > 0;
            if (naAgua)
            {
                tempoNaAgua += Time.fixedDeltaTime;
                rb.angularDamping = arrastoAngularAgua + ficha.resistenciaGiroAgua;
                // barco: planeio AqPlaneForce·v² na proa
                if (ficha.forcaPlaneio > 0f)
                {
                    float v = Mathf.Max(0f, Vector3.Dot(rb.linearVelocity, transform.forward));
                    var proa = transform.TransformPoint(rb.centerOfMass + Vector3.forward * 2f);
                    rb.AddForceAtPosition(Vector3.up * ficha.forcaPlaneio * v * v * rb.mass * 0.01f, proa, ForceMode.Force);
                }
            }
            else { rb.angularDamping = dragAng0; if (tempoNaAgua > 0f) tempoNaAgua = Mathf.Max(0f, tempoNaAgua - Time.fixedDeltaTime * 0.2f); }
        }

        /// <summary>Algum ponto do casco está dentro d'água agora.</summary>
        public bool NaAgua => naAgua;

        static readonly System.Reflection.MethodInfo metNivel = typeof(PipaVerse.AguaMundo).GetMethod("Nivel");
        static readonly object[] arg = new object[1];
        /// <summary>AguaMundo.Nivel(p) — por reflexão porque o checador de staging não resolve float? do Assembly-CSharp.</summary>
        public static bool NivelAgua(Vector3 p, out float nivel)
        {
            nivel = 0f; if (metNivel == null) return false;
            arg[0] = p; var r = metNivel.Invoke(null, arg);
            if (r == null) return false;
            nivel = (float)r; return true;
        }
    }
}

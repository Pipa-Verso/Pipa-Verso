using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 (missão "Onde bate o vento", M02): fita num cabo curto, fincada no chão, que aponta para onde o vento puxa. O vento
    /// é o que a pipa recebe de verdade: amostrado (<see cref="Vento.Amostra"/>) na altura de voo acima da fita, não no chão. Vento
    /// fraco = a fita cai um pouco; forte = fica esticada e tremula mais.
    /// </summary>
    public class FitaVento : MonoBehaviour
    {
        public Vento vento;
        /// <summary>Altura (m) acima da fita onde o vento é lido (onde a pipa fica no teste de voo).</summary>
        public float alturaAmostra = 12f;
        public Color cor = new Color(1f, 0.32f, 0.18f);

        Transform pivo;
        float fase;
        static Material matCabo;

        void Start()
        {
            fase = Random.value * 10f;
            if (matCabo == null) matCabo = MateriaisBase.Unlit(new Color(0.85f, 0.82f, 0.75f), false);
            var cabo = Peca(PrimitiveType.Cylinder, transform, new Vector3(0.05f, 0.8f, 0.05f), new Vector3(0f, 0.8f, 0f), matCabo);
            cabo.name = "Cabo";
            pivo = new GameObject("Fita").transform;
            pivo.SetParent(transform, false);
            pivo.localPosition = new Vector3(0f, 1.55f, 0f);
            var mat = MateriaisBase.Unlit(cor, false);
            Peca(PrimitiveType.Cube, pivo, new Vector3(0.04f, 0.14f, 1.1f), new Vector3(0f, 0f, 0.55f), mat);
        }

        static GameObject Peca(PrimitiveType t, Transform pai, Vector3 escala, Vector3 local, Material mat)
        {
            var p = GameObject.CreatePrimitive(t);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(pai, false);
            p.transform.localScale = escala; p.transform.localPosition = local;
            var r = p.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        /// <summary>Direção (no plano) para onde o vento puxa neste ponto, na altura de voo.</summary>
        public Vector3 Direcao()
        {
            if (vento == null) return transform.forward;
            var w = vento.Amostra(transform.position + Vector3.up * alturaAmostra); w.y = 0f;
            return w.sqrMagnitude > 1e-4f ? w.normalized : transform.forward;
        }

        void LateUpdate()
        {
            if (pivo == null || vento == null) return;
            var w = vento.Amostra(transform.position + Vector3.up * alturaAmostra);
            var plano = new Vector3(w.x, 0f, w.z);
            if (plano.sqrMagnitude < 1e-4f) return;
            float forca = Mathf.Clamp01(plano.magnitude / 7f);
            float tremula = Mathf.Sin(Time.time * (5f + 6f * forca) + fase) * (4f + 10f * forca);
            float cai = Mathf.Lerp(55f, 6f, forca);   // vento fraco: a fita pende
            var alvo = Quaternion.LookRotation(plano.normalized, Vector3.up) * Quaternion.Euler(cai, tremula, 0f);
            pivo.rotation = Quaternion.Slerp(pivo.rotation, alvo, Mathf.Clamp01(Time.deltaTime * 5f));
        }
    }
}

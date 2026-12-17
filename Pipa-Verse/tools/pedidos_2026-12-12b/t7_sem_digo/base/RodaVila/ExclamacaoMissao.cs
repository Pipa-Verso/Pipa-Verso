using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 (documento "Tutorial e Missões do Otávio", Progresso): o ponto de exclamação "!" em cima da cabeça do NPC que tem
    /// missão para o jogador. Feito de duas peças sem luz (traço e ponto, laranja com contorno escuro), segue a cabeça, sempre de
    /// frente para a câmera, com um balanço leve. Some durante a conversa (Dialogo.EmConversa) e quando <see cref="mostrar"/> = false.
    /// </summary>
    public class ExclamacaoMissao : MonoBehaviour
    {
        /// <summary>Mostra o "!" (quem tem a missão liga e desliga).</summary>
        public bool mostrar = true;
        /// <summary>Altura acima da cabeça (m).</summary>
        public float acima = 0.55f;

        Transform cabeca, sinal;
        float proximaBusca;
        static Material laranja, contorno;

        void Start()
        {
            cabeca = UI.BalaoCartoon.Cabeca(transform);
            if (laranja == null) laranja = MateriaisBase.Unlit(new Color(1f, 0.55f, 0.08f), false);
            if (contorno == null) contorno = MateriaisBase.Unlit(new Color(0.15f, 0.14f, 0.23f), false);
            sinal = new GameObject("Exclamacao").transform;
            sinal.SetParent(transform, false);
            Peca(PrimitiveType.Cube, new Vector3(0.13f, 0.38f, 0.06f), new Vector3(0f, 0.3f, 0f), laranja);
            Peca(PrimitiveType.Cube, new Vector3(0.13f, 0.13f, 0.06f), new Vector3(0f, 0f, 0f), laranja);
            Peca(PrimitiveType.Cube, new Vector3(0.19f, 0.44f, 0.04f), new Vector3(0f, 0.3f, 0.015f), contorno);
            Peca(PrimitiveType.Cube, new Vector3(0.19f, 0.19f, 0.04f), new Vector3(0f, 0f, 0.015f), contorno);
        }

        void Peca(PrimitiveType t, Vector3 escala, Vector3 local, Material mat)
        {
            var p = GameObject.CreatePrimitive(t);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(sinal, false);
            p.transform.localScale = escala; p.transform.localPosition = local;
            var r = p.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        void LateUpdate()
        {
            if (sinal == null) return;
            bool ver = mostrar && !Demo.Dialogo.EmConversa;
            if (sinal.gameObject.activeSelf != ver) sinal.gameObject.SetActive(ver);
            if (!ver) return;
            if (cabeca == null && Time.time >= proximaBusca) { proximaBusca = Time.time + 1f; cabeca = UI.BalaoCartoon.Cabeca(transform); }   // avatar montado depois
            var topo =cabeca != null ? cabeca.position + Vector3.up * 0.25f : transform.position + Vector3.up * 1.9f;
            sinal.position = topo + Vector3.up * (acima + Mathf.Sin(Time.time * 3f) * 0.06f);
            var cam = Camera.main;
            if (cam != null)
            {
                var para = sinal.position - cam.transform.position; para.y = 0f;
                if (para.sqrMagnitude > 1e-4f) sinal.rotation = Quaternion.LookRotation(para.normalized, Vector3.up);
            }
            // de longe fica um pouco maior (legível a 40 m)
            float d = cam != null ? Vector3.Distance(cam.transform.position, sinal.position) : 10f;
            sinal.localScale = Vector3.one * Mathf.Clamp(d / 12f, 1f, 3f) / Mathf.Max(0.01f, transform.lossyScale.y);
        }
    }
}

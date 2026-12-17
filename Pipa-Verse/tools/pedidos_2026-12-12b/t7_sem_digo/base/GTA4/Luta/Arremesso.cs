using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse.GTA4
{
    public enum TipoArremessavel { Lata, Tijolo, Copo, Cafe, Hamburguer, Garrafa, GarrafaDeitada, Generico }

    /// <summary>
    /// ARM-04: pegar um objeto do chão e arremessar (J pega / J arremessa; controle: botão Y segurado). Sem animação de
    /// pegar/arremessar ainda (precisa de animação): o objeto vai direto para a mão direita e sai na direção da mira.
    /// </summary>
    public class Arremesso : MonoBehaviour
    {
        [SerializeField] string tecla = "j";            // nome do controle no Input System
        [SerializeField] float raioPegar = 1.5f;
        [SerializeField] float alcanceMira = 30f;     // targetrange 30
        [SerializeField] float forcaFisica = 20f;     // physics force 20 (impulso, N·s)
        [SerializeField] float alturaArco = 0.15f;

        ObjetoArremessavel naMao; Transform mao; LutadorGTA eu;
        public bool Segurando => naMao != null;

        void Awake() { eu = GetComponent<LutadorGTA>(); }

        void Update()
        {
            // 20/10/2026: de bike, de skate ou empinando não pega objeto (o J era a vaga 1; desde 22/11 as vagas são Q E R T, a guarda ficou)
            var kb = PipaVerse.Entrada.Digitando || PipaVerse.EsporteTeclas.Manobras ? null : Keyboard.current;
            var k = kb != null ? kb.TryGetChildControl<UnityEngine.InputSystem.Controls.KeyControl>(tecla) : null;
            if (k == null || !k.wasPressedThisFrame) return;
            if (naMao == null) Pegar(); else Arremessar();
        }

        public bool Pegar()
        {
            ObjetoArremessavel melhor = null; float md = raioPegar;
            foreach (var o in FindObjectsByType<ObjetoArremessavel>(FindObjectsSortMode.None))
            {
                if (o.NoAr || o.Dono != null) continue;
                float d = Vector3.Distance(o.transform.position, transform.position);
                if (d < md) { md = d; melhor = o; }
            }
            if (melhor == null) return false;
            var an = eu != null ? eu.Animator : GetComponentInChildren<Animator>();
            mao = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightHand) : transform;
            var rb = melhor.GetComponent<Rigidbody>(); rb.isKinematic = true;
            foreach (var c in melhor.GetComponentsInChildren<Collider>()) c.enabled = false;
            melhor.transform.SetParent(mao, false);
            melhor.PegaFinal(out var off, out var rot);
            melhor.transform.localPosition = off; melhor.transform.localRotation = Quaternion.Euler(rot);
            melhor.Dono = gameObject; naMao = melhor;
            return true;
        }

        public void Arremessar()
        {
            if (naMao == null) return;
            var o = naMao; naMao = null;
            o.transform.SetParent(null, true);
            var rb = o.GetComponent<Rigidbody>(); rb.isKinematic = false;
            foreach (var c in o.GetComponentsInChildren<Collider>()) { c.enabled = true; foreach (var meu in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, meu); }
            Vector3 alvo;
            if (eu != null && eu.Trava != null && eu.Trava.Travado && Vector3.Distance(eu.Trava.Alvo.transform.position, transform.position) <= alcanceMira)
                alvo = eu.Trava.Alvo.transform.position + Vector3.up * 1.3f;
            else { var cam = Camera.main; var f = cam != null ? cam.transform.forward : transform.forward; alvo = o.transform.position + f * alcanceMira; }
            var dir = (alvo - o.transform.position).normalized + Vector3.up * alturaArco;
            rb.AddForce(dir.normalized * forcaFisica, ForceMode.Impulse);
            rb.angularVelocity = Random.onUnitSphere * 8f;
            o.NoAr = true;
            EventosUrbanos.Anunciar(TipoEvento.GolpeVisto, transform.position, gameObject);
        }
    }
}

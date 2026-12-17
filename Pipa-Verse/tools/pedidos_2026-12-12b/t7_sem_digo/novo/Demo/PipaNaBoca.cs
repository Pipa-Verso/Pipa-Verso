using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// 21/10/2026 (bug do mandado: "o cachorro não pega a pipa, a pipa some"): a pipa abocanhada fica presa na BOCA do cão
    /// (osso "Jaw" do cachorro_animado.gltf; sem ele, "Head"; sem nenhum, um ponto fixo na frente do focinho) e acompanha a
    /// cabeça a cada quadro (LateUpdate, depois da animação). Antes ela era filha do objeto raiz do cão num ponto fixo
    /// (0; 0,42; 0,45), que não acompanhava a cabeça.
    /// Um MonoBehaviour só neste arquivo.
    /// </summary>
    public class PipaNaBoca : MonoBehaviour
    {
        Transform cao, boca;
        Vector3 offsetLocalCao;
        Quaternion giroLocalCao = Quaternion.Euler(70f, 0f, 90f);

        /// <summary>Prende esta pipa na boca do cão (raiz do cão = quem anda/gira).</summary>
        public void Prender(Transform raizCao)
        {
            cao = raizCao;
            boca = Tri.Achar(raizCao, "Jaw"); if (boca == null) boca = Tri.Achar(raizCao, "Head");
            transform.SetParent(null, true);
            // folga para fora do focinho: a pipa não entra na cabeça (objetos sólidos)
            offsetLocalCao = boca != null ? new Vector3(0f, -0.02f, 0.10f) : new Vector3(0f, 0.42f, 0.45f);
            LateUpdate();
        }

        /// <summary>Solta a pipa onde ela está (quem chama põe no chão).</summary>
        public void Soltar()
        {
            cao = null; boca = null;
            Destroy(this);
        }

        void LateUpdate()
        {
            if (cao == null) return;
            var rot = cao.rotation;
            var base_ = boca != null ? boca.position : cao.position;
            transform.position = base_ + rot * offsetLocalCao;
            transform.rotation = rot * giroLocalCao;
        }
    }
}

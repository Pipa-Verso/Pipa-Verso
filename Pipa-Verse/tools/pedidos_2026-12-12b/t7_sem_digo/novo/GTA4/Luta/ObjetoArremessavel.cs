using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// ARM-04: objeto da rua que pode virar arma (arma "OBJECT" do WeaponInfo: COLLISION, dano 5, mira 30 m, força 20).
    /// O "ponto de pega" na mão direita vem do ThrownWeaponInfo.xml (offset e rotação por objeto).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ObjetoArremessavel : MonoBehaviour
    {
        public TipoArremessavel tipo = TipoArremessavel.Lata;
        public bool usarPegaDaTabela = true;
        public Vector3 pegaOffset;
        public Vector3 pegaRotacao;
        [SerializeField] float dano = 5f;          // OBJECT damage 5
        [SerializeField] float velocidadeMinimaDano = 4f;
        public GameObject Dono { get; set; }
        public bool NoAr { get; set; }

        /// <summary>ThrownWeaponInfo.xml: offset (m) e rotação (graus) na mão.</summary>
        public static void Pega(TipoArremessavel t, out Vector3 offset, out Vector3 rot)
        {
            switch (t)
            {
                case TipoArremessavel.Lata: offset = new Vector3(0.11f, 0.04f, 0f); rot = new Vector3(0f, 90f, 0f); break;
                case TipoArremessavel.Tijolo: offset = new Vector3(0.11f, 0.04f, 0f); rot = new Vector3(90f, 90f, 0f); break;
                case TipoArremessavel.Copo: offset = new Vector3(0.105f, 0.07f, 0f); rot = new Vector3(12.5f, -78f, 180f); break;
                case TipoArremessavel.Cafe: offset = new Vector3(0.12f, 0.05f, 0f); rot = new Vector3(96f, -135f, 47f); break;
                case TipoArremessavel.Garrafa: offset = new Vector3(0.11f, 0.063f, 0f); rot = new Vector3(-52.5f, 87.75f, -53f); break;
                case TipoArremessavel.GarrafaDeitada: offset = new Vector3(0.105f, 0.038f, 0f); rot = new Vector3(99f, 0f, 0f); break;
                case TipoArremessavel.Hamburguer: offset = new Vector3(0.11f, 0.04f, 0f); rot = new Vector3(0f, 90f, 0f); break;
                default: offset = new Vector3(0.11f, 0.04f, 0f); rot = Vector3.zero; break;
            }
        }

        public void PegaFinal(out Vector3 off, out Vector3 rot)
        {
            if (usarPegaDaTabela) Pega(tipo, out off, out rot); else { off = pegaOffset; rot = pegaRotacao; }
        }

        void OnCollisionEnter(Collision c)
        {
            if (!NoAr) return;
            if (c.relativeVelocity.magnitude < velocidadeMinimaDano) { NoAr = false; return; }
            var l = c.collider.GetComponentInParent<LutadorGTA>();
            if (l != null && l.gameObject != Dono)
            {
                var r = new ResultadoLuta { nome = "Objeto_" + tipo, dano = dano, empurrao = 0.3f, som = SomGolpe.Empurrao, clipe = "" };
                PonteLuta.AcertoDeObjeto(Dono, l, r, c.GetContact(0).point);
            }
            EventosUrbanos.Anunciar(TipoEvento.ObjetoQuebrado, transform.position, Dono, l != null ? l.gameObject : null);
            NoAr = false;
        }
    }
}

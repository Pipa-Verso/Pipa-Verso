using UnityEngine;

namespace PipaVerse.GTA4
{
    public enum ReacaoPlateia { Nada, Assistir, Aproximar, Xingar, Fugir, Encolher }

    /// <summary>
    /// LUT-24: quem está em volta de uma briga (ShockingEvents.dat: SeenMeleeAction / SeenGangFight). Alcance 20 m de vista e
    /// 10 m de som, assiste 5–10 s depois do último golpe. Sorteia 1/3 assistir (head-look), 1/3 chegar perto (roda a 3–4 m),
    /// 1/3 xingar (balão de fala). Briga de mão NÃO faz ninguém fugir; só tiro (GunshotFired: F8). Quem leva esbarrão faz
    /// flinch de 0,2–0,9 s virando o rosto (NMFlinch MELEE_PASIVE) — gancho, precisa de animação.
    /// Vai em cada morador (VidaNpc). Não move o NPC sozinho: pede pelo evento <see cref="AoQuererIrPara"/>.
    /// </summary>
    public class PlateiaBriga : MonoBehaviour
    {
        [SerializeField] float alcanceVisao = 20f, alcanceSom = 10f;      // SeenMeleeAction
        [SerializeField] Vector2 tempoAssistindo = new Vector2(5f, 10f);   // Assistir 5–10 s
        [SerializeField] Vector2 distanciaRoda = new Vector2(3f, 4f);
        [SerializeField] float campoVisao = 200f;
        [SerializeField] float coragemMinimaParaChegar = 0.4f;            // ficha.cor (medroso só olha de longe)
        [SerializeField] Vector2 flinch = new Vector2(0.2f, 0.9f);        // NMFlinch MELEE_PASIVE 200–900 ms

        public ReacaoPlateia Reacao { get; private set; }
        public Vector3 Foco { get; private set; }
        /// <summary>Destino pedido (roda da briga ou fuga). Quem move o NPC (VidaNpc/NavMesh) escuta.</summary>
        public event System.Action<Vector3, ReacaoPlateia> AoQuererIrPara;
        public event System.Action<float, Vector3> AoFlinch;   // duração, de onde veio (precisa de animação)

        float fim; PipaVerse.VidaNpc vida; Vector3? olharAntes; bool olhando;

        void Awake() { vida = GetComponent<PipaVerse.VidaNpc>(); }
        void OnEnable() { EventosUrbanos.AoAnunciar += Ouvir; }
        void OnDisable() { EventosUrbanos.AoAnunciar -= Ouvir; Soltar(); }

        void Ouvir(EventoUrbano e)
        {
            if (e.autor == gameObject || e.vitima == gameObject) return;
            bool tiro = e.tipo == TipoEvento.Tiro || e.tipo == TipoEvento.CorrendoArmado || e.tipo == TipoEvento.ArmaApontada;
            bool briga = e.tipo == TipoEvento.Briga || e.tipo == TipoEvento.GolpeVisto;
            if (!tiro && !briga) return;
            var d = e.posicao - transform.position; float dist = d.magnitude;
            bool ouviu = dist <= (tiro ? 100f : alcanceSom);
            bool viu = dist <= (tiro ? 45f : alcanceVisao) && Vector3.Angle(transform.forward, d) <= campoVisao * 0.5f;
            if (!ouviu && !viu) return;
            Foco = e.posicao;
            if (tiro) { Mudar(ReacaoPlateia.Fugir); AoQuererIrPara?.Invoke(transform.position - d.normalized * 25f, ReacaoPlateia.Fugir); return; }
            // esbarrão: muito perto da briga
            if (dist < 1.0f) { float s = Random.Range(flinch.x, flinch.y); AoFlinch?.Invoke(s, e.posicao); }
            fim = Time.time + Random.Range(tempoAssistindo.x, tempoAssistindo.y);   // renova a cada golpe
            if (Reacao == ReacaoPlateia.Nada || Reacao == ReacaoPlateia.Encolher)
            {
                float sorteio = Random.value;
                float cor = vida != null && vida.ficha != null ? vida.ficha.cor : 0.5f;
                if (sorteio < 1f / 3f) Mudar(ReacaoPlateia.Assistir);
                else if (sorteio < 2f / 3f && cor >= coragemMinimaParaChegar)
                {
                    Mudar(ReacaoPlateia.Aproximar);
                    var fora = -d; fora.y = 0f; fora = fora.sqrMagnitude > 1e-4f ? fora.normalized : -transform.forward;
                    AoQuererIrPara?.Invoke(e.posicao + fora * Random.Range(distanciaRoda.x, distanciaRoda.y), ReacaoPlateia.Aproximar);
                }
                else { Mudar(ReacaoPlateia.Xingar); Xingar(); }
            }
            Olhar(e.posicao);
        }

        void Mudar(ReacaoPlateia r) { Reacao = r; }

        void Xingar()
        {
            if (vida == null || vida.ficha == null || vida.ficha.falas == null) return;
            var l = Random.value < 0.5f ? vida.ficha.falas.xingar : vida.ficha.falas.reclamar;
            if (l != null && l.Length > 0) vida.Falar(l[Random.Range(0, l.Length)], false, 3f);
        }

        void Olhar(Vector3 p)
        {
            if (vida == null) return;
            if (!olhando) { olharAntes = vida.olharPadrao; olhando = true; }
            vida.olharPadrao = p + Vector3.up * 1.4f;   // head-look (H) pelo olhar do VidaNpc
        }

        void Soltar()
        {
            if (olhando && vida != null) vida.olharPadrao = olharAntes;
            olhando = false; Reacao = ReacaoPlateia.Nada;
        }

        void Update()
        {
            if (Reacao == ReacaoPlateia.Nada) return;
            if (Time.time > fim && Reacao != ReacaoPlateia.Fugir) Soltar();
            else if (Reacao == ReacaoPlateia.Fugir && Time.time > fim + 10f) Soltar();
            else if (olhando && vida != null) vida.olharPadrao = Foco + Vector3.up * 1.4f;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 30/10/2026: as pipas que enroscaram em poste ou cabo (<see cref="Pipa.AoEnroscar"/>) ficam lá, penduradas e balançando no
    /// vento, como nos fios de verdade. Até <see cref="MAXIMO"/> ao mesmo tempo (passou, a mais velha some); longe da câmera não são
    /// calculadas (paradas onde estavam).
    /// </summary>
    public class PipasEnroscadas : MonoBehaviour
    {
        public const int MAXIMO = 40;
        const float LONGE = 160f;
        static PipasEnroscadas instancia;
        readonly List<Pipa> presas = new List<Pipa>();

        /// <summary>Quantas estão penduradas agora (para a medição).</summary>
        public static int Quantas => instancia != null ? instancia.presas.Count : 0;

        /// <summary>11/11/2026 (réu): as penduradas agora (o jogo procura para qual o jogador está olhando).</summary>
        public static IReadOnlyList<Pipa> Todas => instancia != null ? (IReadOnlyList<Pipa>)instancia.presas : System.Array.Empty<Pipa>();

        /// <summary>Uma pipa que acabou de enroscar passa a ficar pendurada no mundo.</summary>
        public static void Adicionar(Pipa p)
        {
            if (instancia == null) instancia = new GameObject("PipasEnroscadas").AddComponent<PipasEnroscadas>();
            var l = instancia.presas;
            l.Add(p);
            while (l.Count > MAXIMO) { l[0].Destruir(); l.RemoveAt(0); }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            var cam = Camera.main;
            for (int i = presas.Count - 1; i >= 0; i--)
            {
                var p = presas[i];
                if (!p.Enroscada) { p.Destruir(); presas.RemoveAt(i); continue; }
                float d2 = cam != null ? (cam.transform.position - p.position).sqrMagnitude : 0f;
                // 18/11/2026 (T1): longe da vista a pendurada sai do mundo (linha e corpo fora do desenho); volta ao chegar a LONGE m
                if (!PipaVerse.Demo.Missao.DescarregarLonge) p.Descarregar(false);
                else if (p.Descarregada) { if (d2 < LONGE * LONGE) p.Descarregar(false); }
                else if (d2 > (LONGE + PipaVerse.Demo.Missao.HISTERESE_PIPAS) * (LONGE + PipaVerse.Demo.Missao.HISTERESE_PIPAS)) p.Descarregar(true);
                if (d2 > LONGE * LONGE) continue;
                p.Update(dt, p.position, null);
            }
        }

        void OnDestroy()
        {
            if (instancia == this) instancia = null;
        }
    }
}

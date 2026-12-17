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
        /// <summary>23/11/2026 (P07): era 40 (o maço da foto do Eduardo). Agora a de NPC só existe enquanto o dono a tira do fio
        /// (Rival.PassoDesenroscar, ~5–15 s), então 8 no total sobra: até MAXIMO_NPC de NPC + as do jogador esperando resgate.</summary>
        public const int MAXIMO = 8;
        /// <summary>23/11/2026 (P07): limite duro de pipas de NPC presas ao mesmo tempo; passou, a mais velha sai do fio (o dono vê
        /// e volta a empinar a mesma pipa).</summary>
        public const int MAXIMO_NPC = 4;
        /// <summary>23/11/2026 (P07): a de NPC que o dono não puxa há tanto (s) sai do fio (dono longe, na chuva, foi para casa).</summary>
        const float ABANDONADA = 45f;
        /// <summary>23/11/2026 (P07), medição: quantas ficaram presas desde o começo, o maior número ao mesmo tempo, quantas o
        /// limite tirou e quantas saíram abandonadas.</summary>
        public static int TotalPresas { get; private set; }
        public static int MaiorNumero { get; private set; }
        public static int TiradasPeloLimite { get; private set; }
        public static int TiradasAbandonadas { get; private set; }
        static readonly Unity.Profiling.ProfilerMarker PM = new Unity.Profiling.ProfilerMarker("PV.PipasEnroscadas");
        const float LONGE = 160f;
        static PipasEnroscadas instancia;
        readonly List<Pipa> presas = new List<Pipa>();
        /// <summary>26/11/2026 (t03_pipas_setor): último instante em que a célula de cada pendurada estava na regra do anel perto.</summary>
        readonly Dictionary<Pipa, float> setorEm = new Dictionary<Pipa, float>();

        /// <summary>Quantas estão penduradas agora (para a medição).</summary>
        public static int Quantas => instancia != null ? instancia.presas.Count : 0;

        /// <summary>11/11/2026 (réu): as penduradas agora (o jogo procura para qual o jogador está olhando).</summary>
        public static IReadOnlyList<Pipa> Todas => instancia != null ? (IReadOnlyList<Pipa>)instancia.presas : System.Array.Empty<Pipa>();

        /// <summary>Uma pipa que acabou de enroscar passa a ficar pendurada no mundo.</summary>
        public static void Adicionar(Pipa p)
        {
            if (instancia == null) instancia = new GameObject("PipasEnroscadas").AddComponent<PipasEnroscadas>();
            var l = instancia.presas;
            p.PresaDesde = Time.time;
            l.Add(p);
            TotalPresas++;
            if (p.donoNpc)
            {
                // 23/11/2026 (P07): no máximo MAXIMO_NPC de NPC no fio: a mais velha sai (Resgatar; o dono vê e volta a empinar)
                int n = 0;
                for (int i = 0; i < l.Count; i++) if (l[i].donoNpc && l[i].Enroscada) n++;
                for (int i = 0; i < l.Count && n > MAXIMO_NPC; i++)
                    if (l[i] != p && l[i].donoNpc && l[i].Enroscada) { l[i].Resgatar(); n--; TiradasPeloLimite++; }
            }
            // 11/12/2026 (item 4): o limite só tira as de NPC (a mais velha primeiro); a do jogador fica no fio até ele jogar o réu
            while (l.Count > MAXIMO)
            {
                int i = l.FindIndex(x => x.donoNpc);
                if (i < 0) break;
                instancia.setorEm.Remove(l[i]); l[i].Destruir(); l.RemoveAt(i);
            }
            if (l.Count > MaiorNumero) MaiorNumero = l.Count;
        }

        void Update()
        {
            using var _pm = PM.Auto();
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            var cam = Camera.main;
            for (int i = presas.Count - 1; i >= 0; i--)
            {
                var p = presas[i];
                // 23/11/2026 (P07): de NPC sem ninguém puxando há ABANDONADA s: sai do fio (nunca acumula)
                if (p.donoNpc && p.Enroscada && Time.time - Mathf.Max(p.PresaDesde, p.PuxadaEm) > ABANDONADA) { p.Resgatar(); TiradasAbandonadas++; }
                if (!p.Enroscada) { setorEm.Remove(p); p.Destruir(); presas.RemoveAt(i); continue; }
                float d2 = cam != null ? (cam.transform.position - p.position).sqrMagnitude : 0f;
                // 26/11/2026 (t03_pipas_setor, Eduardo: "as pipas só carregam nos seus setores"): a pendurada pertence à célula onde
                // enroscou (o poste/cabo é cenário dessa célula) e só existe enquanto essa célula está com o anel perto carregado
                // (StreamingSetores.SetorPertoCarregado); antes era um raio de LONGE + 30 m da câmera (18/11, T1)
                if (!setorEm.TryGetValue(p, out var em)) em = -999f;
                bool noSetor = PipaVerse.Mundo.StreamingSetores.SetorPertoCarregado(p.position, ref em);
                setorEm[p] = em;
                if (!PipaVerse.Demo.Missao.DescarregarLonge) p.Descarregar(false);
                else p.Descarregar(!noSetor);
                if (p.Descarregada || d2 > LONGE * LONGE) continue;   // longe da câmera: no mundo, mas parada (como antes)
                p.Update(dt, p.position, null);
            }
        }

        void OnDestroy()
        {
            if (instancia == this) instancia = null;
        }
    }
}

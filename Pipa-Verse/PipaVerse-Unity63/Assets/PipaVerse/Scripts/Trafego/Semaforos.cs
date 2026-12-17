using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Semáforos dos cruzamentos (06/10/2026; posição refeita em 07/10/2026 — Eduardo: "semáforos em posições erradas, altura
    /// errada, dois do mesmo lado, não é assim que são distribuídos no trânsito de verdade"). Postes calculados por
    /// tools/malha/rede_trafego.py (rede_trafego.json "postes"), como nas ruas brasileiras: por aproximação, o grupo focal fica na
    /// esquina da DIREITA de quem chega, na calçada, na altura da linha de retenção, virado para quem chega; avenida com canteiro
    /// ganha o repetidor no nariz do canteiro. O poste é assentado na calçada (raio no chão, o mais alto embaixo dele).
    /// Fases: as aproximações na mesma linha (grupo 0) e as transversais (grupo 1) se revezam: verde 12 s, amarelo 3 s, todos
    /// vermelhos 1,5 s; cada cruzamento começa num ponto do ciclo. O Motorista pergunta <see cref="Estado"/>.
    /// </summary>
    public class Semaforos : MonoBehaviour
    {
        public enum Cor { Verde, Amarelo, Vermelho }
        // GTA4 TRA-14: tempos em GTA4.RegrasTransito (proposta 20 / 3 / 2 s; antes 12 / 3 / 1,5)
        public static float TVerde => GTA4.RegrasTransito.TVerde;
        public static float TAmarelo => GTA4.RegrasTransito.TAmarelo;
        public static float TVermelhoTotal => GTA4.RegrasTransito.TVermelhoTotal;
        static float Ciclo => GTA4.RegrasTransito.Ciclo;

        internal class Luz { public Renderer verm, amar, verde; public int no, grupo; public Cor atual = (Cor)(-1); }
        public static Semaforos Instancia;
        readonly Dictionary<int, float> fase = new Dictionary<int, float>();
        readonly List<Luz> luzes = new List<Luz>();
        Material[] acesos, apagados;            // vermelho, amarelo, verde

        /// <summary>06/12/2026: false = não instancia o poste do semáforo (pedido "todos os postes, sem exceção"); a regra das fases continua.</summary>
        public static bool Visual = false;

        void Awake() { Instancia = this; }

        public void Carregar(TrafegoCidade.NoJ[] nos, TrafegoCidade.PosteJ[] postes)
        {
            var rnd = new System.Random(5);
            foreach (var n in nos) if (n.semaforo) fase[n.id] = (float)rnd.NextDouble() * Ciclo;
            // 06/12/2026 (Eduardo: "pode tirar todos os postes, sem exceção"): o semáforo não cria mais o poste (nem a caixa dos
            // focos presa nele). Fica só a regra — as fases acima, que o TrafegoCidade/RegrasTransito/VeiculosGTA4 perguntam em
            // Estado() para os carros pararem. Sem visual, Update() e LuzesVeiculo.Coletar() não acham focos e não fazem nada.
            if (!Visual) { Debug.Log($"[Semaforos] {fase.Count} cruzamentos, sem poste (só a regra)"); return; }
            var pf = Resources.Load<GameObject>("Trafego/Semaforo");
            if (pf == null || postes == null) return;
            int i = 0;
            foreach (var pz in postes)
            {
                var p = new Vector3(pz.p[0], 0f, pz.p[1]);
                // assenta na calçada / canteiro: a superfície mais alta logo abaixo (até 1,5 m acima do asfalto)
                float y = float.MinValue;
                foreach (var h in Physics.RaycastAll(p + Vector3.up * 50f, Vector3.down, 100f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                    if (h.normal.y > 0.8f && h.point.y < 30f && h.collider.attachedRigidbody == null && h.point.y > y) y = h.point.y;
                if (y == float.MinValue) continue;
                p.y = y;
                var olha = new Vector3(pz.olha[0], 0f, pz.olha[1]);
                var go = Instantiate(pf, p, Quaternion.LookRotation(olha, Vector3.up), transform);   // no glb os focos olham para +Z
                go.name = $"Semaforo_{pz.no}_{pz.tipo}_{i++}";
                var luz = new Luz { no = pz.no, grupo = pz.grupo };
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.Contains("Foco_Vermelho")) luz.verm = r;
                    else if (r.name.Contains("Foco_Amarelo")) luz.amar = r;
                    else if (r.name.Contains("Foco_Verde")) luz.verde = r;
                }
                luzes.Add(luz);
                if (acesos == null && luz.verm && luz.amar && luz.verde) Materiais(luz);
            }
            Debug.Log($"[Semaforos] {fase.Count} cruzamentos, {transform.childCount} postes");
        }

        void Materiais(Luz l)
        {
            var cores = new[] { new Color(1f, 0.08f, 0.05f), new Color(1f, 0.62f, 0.05f), new Color(0.1f, 1f, 0.45f) };
            var rs = new[] { l.verm, l.amar, l.verde };
            acesos = new Material[3]; apagados = new Material[3];
            for (int k = 0; k < 3; k++)
            {
                apagados[k] = new Material(rs[k].sharedMaterial) { name = "Foco_apagado_" + k };
                acesos[k] = new Material(rs[k].sharedMaterial) { name = "Foco_aceso_" + k };
                foreach (var (m, cor, emi) in new[] { (apagados[k], cores[k] * 0.22f, Color.black), (acesos[k], cores[k], cores[k] * 6f) })
                {
                    if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", cor);
                    if (m.HasProperty("emissiveFactor")) m.SetColor("emissiveFactor", emi);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
                    if (m.HasProperty("_EmissionColor")) { m.SetColor("_EmissionColor", emi); m.EnableKeyword("_EMISSION"); }
                }
                acesos[k].globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }

        /// <summary>
        /// 16/10/2026 (cruzamentos colados, ex.: 20/21, 43/59): faz o grupo <paramref name="grupoB"/> do cruzamento B abrir JUNTO com o
        /// grupo <paramref name="grupoA"/> do A (onda verde de quem sai do A e entra na faixa curta até o B). Devolve false se algum dos
        /// dois não tem semáforo.
        /// </summary>
        public bool Alinhar(int noA, int grupoA, int noB, int grupoB)
        {
            if (!fase.TryGetValue(noA, out var fA) || !fase.ContainsKey(noB)) return false;
            float off(int g) => g == 1 ? TVerde + TAmarelo + TVermelhoTotal : 0f;
            fase[noB] = Mathf.Repeat(fA + off(grupoA) - off(grupoB), Ciclo);   // Estado(B, gB) == Estado(A, gA) a todo instante
            return true;
        }

        /// <summary>Cor do semáforo do grupo (direção) no cruzamento, agora. Cruzamento sem semáforo: verde.</summary>
        public Cor Estado(int no, int grupo)
        {
            if (!fase.TryGetValue(no, out var f)) return Cor.Verde;
            float t = Mathf.Repeat(Time.time + f + (grupo == 1 ? TVerde + TAmarelo + TVermelhoTotal : 0f), Ciclo);
            return t < TVerde ? Cor.Verde : t < TVerde + TAmarelo ? Cor.Amarelo : Cor.Vermelho;
        }

        void Update()
        {
            if (acesos == null) return;
            foreach (var l in luzes)
            {
                var cor = Estado(l.no, l.grupo); if (cor == l.atual) continue;
                l.atual = cor;
                if (l.verm) l.verm.sharedMaterial = cor == Cor.Vermelho ? acesos[0] : apagados[0];
                if (l.amar) l.amar.sharedMaterial = cor == Cor.Amarelo ? acesos[1] : apagados[1];
                if (l.verde) l.verde.sharedMaterial = cor == Cor.Verde ? acesos[2] : apagados[2];
            }
        }
    }
}

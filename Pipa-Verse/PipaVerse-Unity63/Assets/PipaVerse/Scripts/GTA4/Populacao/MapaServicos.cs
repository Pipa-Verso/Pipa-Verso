using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // POP-15: as 3 camadas do precincts.dat (delegacia, bombeiro, hospital) + mototáxi (serviço da favela).
    public enum Servico { Policia, Bombeiro, Hospital, Mototaxi }

    /// <summary>
    /// POP-15 (a) precincts.dat: grade de células (~100 m no GTA; aqui <see cref="celula"/>) → de QUAL base sai a viatura, o caminhão,
    /// a ambulância ou o mototáxi que atende ali. O veículo de serviço nasce na rua da base e anda pela rede, em vez de surgir do nada.
    /// Bases: objetos "BaseServico" na cena (componente BaseServico) — sem nenhuma, usa o centro de cada bairro como base provisória.
    /// (b) worldblanket.dat: mapa de altura grosso (GTA: células de ~50 m; aqui 16 m), medido uma vez em segundo plano por raios,
    /// para pôr coisas distantes (multidão VAT, LuzesDistantes) sem raycast por quadro.
    /// </summary>
    public class MapaServicos : MonoBehaviour
    {
        public static MapaServicos Instancia { get; private set; }
        public float celula = 100f;                                // precincts: 60 × 60 células de ~100 m
        public float celulaAltura = 16f;                           // worldblanket: grosso
        public Rect area = new Rect(-250f, -300f, 1300f, 900f);    // cobre os 6 bairros (x, z, largura, profundidade)

        readonly List<BaseServico>[] bases = { new List<BaseServico>(), new List<BaseServico>(), new List<BaseServico>(), new List<BaseServico>() };
        readonly Dictionary<long, Vector3>[] celulaBase = { new Dictionary<long, Vector3>(), new Dictionary<long, Vector3>(), new Dictionary<long, Vector3>(), new Dictionary<long, Vector3>() };
        float[,] altura; public bool AlturaPronta { get; private set; }

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        void Awake() { Instancia = this; }

        System.Collections.IEnumerator Start()
        {
            yield return null; yield return null;
            foreach (var b in FindObjectsByType<BaseServico>(FindObjectsSortMode.None)) bases[(int)b.servico].Add(b);
            for (int s = 0; s < 4; s++)
                if (bases[s].Count == 0)
                    foreach (var z in ZonasCidade.zonas)
                    {
                        var go = new GameObject($"BaseProvisoria_{(Servico)s}_{z.bairro}"); go.transform.SetParent(transform, false);
                        go.transform.position = new Vector3(z.Caixa.center.x, 0f, z.Caixa.center.z);
                        var bs = go.AddComponent<BaseServico>(); bs.servico = (Servico)s; bases[s].Add(bs);
                    }
            // precincts: base mais perto de cada célula (calculado uma vez)
            int nx = Mathf.CeilToInt(area.width / celula), nz = Mathf.CeilToInt(area.height / celula);
            for (int s = 0; s < 4; s++)
                for (int x = 0; x < nx; x++)
                    for (int z = 0; z < nz; z++)
                    {
                        var c = new Vector3(area.x + (x + 0.5f) * celula, 0f, area.y + (z + 0.5f) * celula);
                        float melhor = float.MaxValue; Vector3 pb = c;
                        foreach (var b in bases[s]) { var q = b.transform.position; float d = (q.x - c.x) * (q.x - c.x) + (q.z - c.z) * (q.z - c.z); if (d < melhor) { melhor = d; pb = q; } }
                        celulaBase[s][Chave(x, z)] = pb;
                    }
            // worldblanket: altura grossa, 400 raios por quadro
            int ax = Mathf.CeilToInt(area.width / celulaAltura), az = Mathf.CeilToInt(area.height / celulaAltura);
            altura = new float[ax, az]; int k = 0;
            for (int x = 0; x < ax; x++)
                for (int z = 0; z < az; z++)
                {
                    var o = new Vector3(area.x + (x + 0.5f) * celulaAltura, 300f, area.y + (z + 0.5f) * celulaAltura);
                    altura[x, z] = Physics.Raycast(o, Vector3.down, out var h, 600f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
                    if (++k % 400 == 0) yield return null;
                }
            AlturaPronta = true;
            Debug.Log($"[GTA4/Serviços] {nx}×{nz} células de serviço, altura grossa {ax}×{az}");
        }

        /// <summary>De onde sai o serviço que atende o ponto p (precincts.dat).</summary>
        public Vector3 BaseDe(Servico s, Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - area.x) / celula), z = Mathf.FloorToInt((p.z - area.y) / celula);
            return celulaBase[(int)s].TryGetValue(Chave(x, z), out var b) ? b : p;
        }

        /// <summary>Altura aproximada do chão (worldblanket), interpolada; antes de pronta devolve <paramref name="padrao"/>.</summary>
        public float Altura(float x, float z, float padrao = 0f)
        {
            if (!AlturaPronta) return padrao;
            float fx = (x - area.x) / celulaAltura - 0.5f, fz = (z - area.y) / celulaAltura - 0.5f;
            int ax = altura.GetLength(0), az = altura.GetLength(1);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, ax - 1), z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, az - 1);
            int x1 = Mathf.Min(x0 + 1, ax - 1), z1 = Mathf.Min(z0 + 1, az - 1);
            float tx = Mathf.Clamp01(fx - x0), tz = Mathf.Clamp01(fz - z0);
            return Mathf.Lerp(Mathf.Lerp(altura[x0, z0], altura[x1, z0], tx), Mathf.Lerp(altura[x0, z1], altura[x1, z1], tx), tz);
        }
    }

}

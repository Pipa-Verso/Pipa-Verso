using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// TRA-01 / TRA-02 / TRA-03 / TRA-05: atributos de cada faixa da rede do TrafegoCidade que o GTA IV guarda no nó (vnod):
    /// classe de velocidade 0–3, faixas no mesmo sentido e na contramão (link "faixasA→B / faixasB→A"), mão única, nome da rua.
    /// Lido uma vez depois que o TrafegoCidade monta a rede; o GPS (RotaRuas), o HUD (PlacaRua), a troca de faixa (RegrasTransito)
    /// e o regulador leem daqui — a mesma rede para todos.
    /// TRA-03: aplica o teto de velocidade da classe (0 = 4, 1 = 9, 2 = 14, 3 = 20 m/s), mantendo a lateral de 2,5 m/s² que o
    /// TrafegoCidade já usa nas conversões (estas são recalculadas para não passar do teto da faixa seguinte).
    /// TRA-01: granularidade de 5–18 m por ponto (link mediano do GTA 8,4 m) — conferida e registrada no log (o reamostrador do
    /// TrafegoCidade já põe um ponto a cada 3 m).
    /// </summary>
    public class RedeViariaInfo : MonoBehaviour
    {
        public static RedeViariaInfo Instancia { get; private set; }

        public class Info
        {
            public TrafegoCidade.Trecho trecho;
            public int classeVel;                // TRA-03: 0 viela/estacionamento, 1 rua, 2 avenida, 3 via expressa
            public int faixasMesmoSentido = 1;   // TRA-02 (contando esta)
            public int faixasContra;             // TRA-02
            public bool maoUnica;                // TRA-02
            public string rua;                   // TRA-05
            public BairroPop bairro;
            public readonly List<TrafegoCidade.Trecho> paralelas = new List<TrafegoCidade.Trecho>();   // mesmo sentido, lado a lado
        }

        [Tooltip("TRA-03: teto por classe (m/s). GTA: classes 0/1/2/3. Proposta do relatório: 4 / 9 / 14 / 20.")]
        public float[] tetoClasse = { 4f, 9f, 14f, 20f };
        public bool aplicarTetos = true;

        public readonly Dictionary<TrafegoCidade.Trecho, Info> info = new Dictionary<TrafegoCidade.Trecho, Info>();
        public bool Pronto { get; private set; }

        [System.Serializable] class NomeJ { public int faixa; public string rua; }
        [System.Serializable] class NomesJ { public NomeJ[] nomes; }

        void Awake() { Instancia = this; }

        /// <summary>Classe de velocidade pela classe da faixa do rede_trafego.json.</summary>
        public static int ClasseDe(string classe)
        {
            switch (classe)
            {
                case "viela": case "beco": case "ladeira": case "estacionamento": return 0;
                case "avenida": return 2;
                case "expressa": case "perimetral": return 3;
                default: return 1;                     // local, coletora, coletora2, mao_unica
            }
        }

        System.Collections.IEnumerator Start()
        {
            float t = 0f;
            while ((TrafegoCidade.Instancia == null || TrafegoCidade.Instancia.Motoristas.Count == 0) && t < 120f) { t += Time.deltaTime; yield return null; }
            var tr = TrafegoCidade.Instancia; if (tr == null) yield break;
            // nomes de rua (opcional): Resources/Trafego/nomes_ruas.json {"nomes":[{"faixa":12,"rua":"Rua do Vento"}]}
            var nomes = new Dictionary<int, string>();
            var ta = Resources.Load<TextAsset>("Trafego/nomes_ruas");
            if (ta != null) { var nj = JsonUtility.FromJson<NomesJ>(ta.text); if (nj?.nomes != null) foreach (var n in nj.nomes) nomes[n.faixa] = n.rua; }

            float somaPassos = 0f; int passos = 0;
            foreach (var f in tr.faixas)
            {
                var i = new Info { trecho = f, classeVel = ClasseDe(f.classe), bairro = ZonasCidade.BairroEm(f.Ponto(f.L * 0.5f)) };
                nomes.TryGetValue(f.id, out i.rua);
                info[f] = i;
                for (int k = 1; k < f.p.Length; k++) { somaPassos += Vector3.Distance(f.p[k - 1], f.p[k]); passos++; }
            }
            // TRA-02: faixas paralelas (mesmo sentido a 2,5–4,5 m) e contramão (sentido oposto a até 12 m)
            foreach (var a in tr.faixas)
            {
                var ia = info[a]; if (a.L < 10f) continue;
                var ma = a.Ponto(a.L * 0.5f); var da = (a.Ponto(a.L * 0.5f + 1f) - a.Ponto(a.L * 0.5f - 1f)); da.y = 0f; da.Normalize();
                foreach (var b in tr.faixas)
                {
                    if (b == a || b.L < 10f) continue;
                    var mb = b.Ponto(b.L * 0.5f); var d = mb - ma; d.y = 0f;
                    if (d.sqrMagnitude > 40f * 40f) continue;
                    // ponto de b mais perto do meio de a
                    float melhor = float.MaxValue; Vector3 pb = mb, db = Vector3.forward;
                    for (int k = 1; k < b.p.Length; k++)
                    {
                        var p0 = b.p[k - 1]; var ab = b.p[k] - p0; ab.y = 0f; if (ab.sqrMagnitude < 1e-4f) continue;
                        float u = Mathf.Clamp01(Vector3.Dot(ma - p0, ab) / ab.sqrMagnitude); var q = p0 + ab * u; var e = q - ma; e.y = 0f;
                        if (e.sqrMagnitude < melhor) { melhor = e.sqrMagnitude; pb = q; db = ab.normalized; }
                    }
                    float lat = Mathf.Sqrt(melhor), dot = Vector3.Dot(da, db);
                    if (dot > 0.95f && lat >= 2.5f && lat <= 4.5f) { ia.paralelas.Add(b); ia.faixasMesmoSentido++; }
                    else if (dot < -0.95f && lat <= 12f) ia.faixasContra++;
                }
                ia.maoUnica = ia.faixasContra == 0;
                if (aplicarTetos) a.vmax = Mathf.Min(a.vmax, tetoClasse[Mathf.Clamp(ia.classeVel, 0, 3)]);
            }
            if (aplicarTetos)
                foreach (var c in tr.conexoes) if (c.saidas.Count > 0) c.vmax = Mathf.Min(c.vmax, c.saidas[0].vmax);
            Pronto = true;
            int mu = 0, duplas = 0; foreach (var i in info.Values) { if (i.maoUnica) mu++; if (i.faixasMesmoSentido >= 2) duplas++; }
            Debug.Log($"[GTA4/Rede] {info.Count} faixas: {mu} mão única, {duplas} com ≥ 2 faixas no sentido (troca possível), passo médio {(passos > 0 ? somaPassos / passos : 0f):0.0} m, {nomes.Count} nomes de rua");
        }

        public Info De(TrafegoCidade.Trecho t) => t != null && info.TryGetValue(t, out var i) ? i : null;

        /// <summary>Faixa mais perto de p (até <paramref name="raio"/> m) — HUD e GPS.</summary>
        public Info MaisPerto(Vector3 p, float raio = 8f)
        {
            Info melhor = null; float d2 = raio * raio;
            foreach (var i in info.Values)
            {
                var f = i.trecho;
                for (int k = 1; k < f.p.Length; k++)
                {
                    var a = f.p[k - 1]; var ab = f.p[k] - a;
                    if ((a - p).sqrMagnitude > (ab.magnitude + raio) * (ab.magnitude + raio)) continue;
                    float u = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    float d = (a + ab * u - p).sqrMagnitude;
                    if (d < d2) { d2 = d; melhor = i; }
                }
            }
            return melhor;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva etapa 4: lugares de abrigo (GoToShelterAndWait 959 do GTA IV). Monta, uma vez, vagas embaixo de
    /// (1) as marquises das lojas de Resources/Clima/marquises_chuva.json (as mesmas caixas que já param as gotas) e
    /// (2) os toldos/marquises/coberturas que já têm colisor na cena — uma vaga a cada 0,9 m ao longo do lado comprido, no chão
    /// (NavMesh) e com o próprio toldo logo acima (conferido por raio de cima para baixo: colisor de malha só tem a face de cima).
    /// Cada vaga é um PontoCenario do tipo Abrigo (o AmbienteNpc já leva o morador para o abrigo mais perto quando chove):
    /// as vagas só ficam LIGADAS na tempestade — na garoa e na chuva o povo segue andando de guarda-chuva / gola.
    /// Empinadores e o Digo reservam vaga direto (<see cref="Reservar"/>), em qualquer chuva.
    /// </summary>
    public class AbrigosChuva : MonoBehaviour
    {
        public static AbrigosChuva Instancia { get; private set; }

        [Tooltip("Distância entre vagas embaixo do mesmo toldo (m).")] public float passoVaga = 0.9f;
        [Tooltip("Máximo de vagas na cidade (desempenho do PontoCenario.Achar, que varre todas).")] public int maxVagas = 360;
        [Tooltip("Tempo no abrigo, em minutos do jogo (×2,5 s).")] public Vector2 minutosNoAbrigo = new Vector2(24f, 60f);

        class Vaga { public Vector3 pos, olhar; public PontoCenario ponto; public object dono; }
        readonly List<Vaga> vagas = new List<Vaga>();
        readonly Dictionary<object, Vaga> reservas = new Dictionary<object, Vaga>();

        [System.Serializable] class CaixaJson { public string loja; public string raiz; public float[] min; public float[] max; public string material; }
        [System.Serializable] class ListaJson { public CaixaJson[] caixas; }
        CaixaJson[] caixas; readonly HashSet<string> lojasFeitas = new HashSet<string>();
        bool toldosFeitos, ligadas; float proximo, proximaLoja;
        Transform pasta;

        /// <summary>Vagas achadas (teste).</summary>
        public static int Vagas => Instancia != null ? Instancia.vagas.Count : 0;
        /// <summary>Vagas ligadas para os moradores (tempestade).</summary>
        public static bool Ligadas => Instancia != null && Instancia.ligadas;

        void Awake() { Instancia = this; }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Start()
        {
            pasta = new GameObject("AbrigosChuva_vagas").transform; pasta.SetParent(transform, false);
            var ta = Resources.Load<TextAsset>("Clima/marquises_chuva");
            caixas = ta != null ? JsonUtility.FromJson<ListaJson>(ta.text)?.caixas : null;
            if (caixas == null) caixas = new CaixaJson[0];
            proximo = Time.time + 8f;                       // a cidade termina de montar antes
        }

        void Update()
        {
            if (Time.time >= proximaLoja && lojasFeitas.Count < caixas.Length && Time.time > 8f) { proximaLoja = Time.time + 5f; Lojas(); }
            if (!toldosFeitos && Time.time >= proximo) { toldosFeitos = true; Toldos(); }
            // liga/desliga as vagas dos moradores pela tempestade (com folga para não piscar)
            float c = ChuvaPopulacao.Chuva; bool bloq = ChuvaPopulacao.Bloqueado;
            bool querer = !bloq && (ligadas ? c > ChuvaPopulacao.LIMIAR_TEMPESTADE - 0.08f : c >= ChuvaPopulacao.LIMIAR_TEMPESTADE);
            if (querer != ligadas)
            {
                ligadas = querer;
                foreach (var v in vagas) if (v.ponto != null) v.ponto.gameObject.SetActive(ligadas);
                Debug.Log($"[Chuva etapa 4] abrigos {(ligadas ? "LIGADOS (tempestade)" : "desligados")}: {vagas.Count} vagas");
            }
        }

        // ---------------------------------------------------------------- montar

        void Lojas()
        {
            foreach (var j in caixas)
            {
                if (j == null || lojasFeitas.Contains(j.loja) || j.min == null || j.max == null) continue;
                var r = GameObject.Find(j.raiz); if (r == null) continue;
                lojasFeitas.Add(j.loja);
                var t = r.transform;
                float zMeio = (j.min[2] + j.max[2]) * 0.5f;
                for (float x = j.min[0] + 0.45f; x <= j.max[0] - 0.45f + 1e-3f; x += passoVaga)
                {
                    var alto = t.TransformPoint(new Vector3(x, j.min[1], zMeio));
                    if (!Chao(alto, 3.2f, out var p)) continue;
                    Adicionar(p, p + t.TransformDirection(Vector3.forward) * 3f);
                }
            }
        }

        static readonly System.Collections.Generic.List<string> nomesMat = new System.Collections.Generic.List<string>();
        static bool Chao(Vector3 deCima, float maxQueda, out Vector3 p)
        {
            p = default;
            if (!Physics.Raycast(deCima + Vector3.down * 0.05f, Vector3.down, out var h, maxQueda, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (deCima.y - h.point.y < 1.9f) return false;                                   // teto baixo demais para ficar de pé
            if (!NavMesh.SamplePosition(h.point, out var n, 0.6f, NavMesh.AllAreas)) return false;
            // 19/10/2026 (teste final): abrigo nunca no meio da rua — o chão tem de ser calçada/piso, não asfalto
            if (Physics.Raycast(n.position + Vector3.up * 0.5f, Vector3.down, out var hc, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                PipaVerse.Mundo.ColisorSetor.NomesMateriais(hc.collider, nomesMat);   // 06/11 (SS): também do colisor separado do visual
                foreach (var m in nomesMat) if (m.IndexOf("asfalt", System.StringComparison.OrdinalIgnoreCase) >= 0 || m.StartsWith("Faixa", System.StringComparison.OrdinalIgnoreCase)) return false;
            }
            p = n.position; return true;
        }

        void Toldos()
        {
            int achados = 0;
            foreach (var col in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (col == null || col.isTrigger || !col.enabled) continue;
                var n = col.name.ToLowerInvariant();
                if (!(n.Contains("toldo") || n.Contains("marquise") || n.Contains("cobertura"))) continue;
                var b = col.bounds;
                if (b.size.y > 1.6f || b.size.x < 0.8f && b.size.z < 0.8f) continue;          // não é uma cobertura fina
                bool emX = b.size.x >= b.size.z;
                float comp = emX ? b.size.x : b.size.z;
                int nv = Mathf.Max(1, Mathf.FloorToInt((comp - 0.5f) / passoVaga) + 1);
                for (int i = 0; i < nv && vagas.Count < maxVagas; i++)
                {
                    float u = nv == 1 ? 0.5f : (0.25f + i * passoVaga) / comp;
                    var alto = new Vector3(emX ? Mathf.Lerp(b.min.x, b.max.x, u) : b.center.x, b.min.y, emX ? b.center.z : Mathf.Lerp(b.min.z, b.max.z, u));
                    if (!Chao(alto, 4f, out var p)) continue;
                    // o toldo é mesmo o que está em cima (raio de cima para baixo bate nele antes do chão)
                    if (!Physics.Raycast(new Vector3(p.x, b.max.y + 2f, p.z), Vector3.down, out var hc, b.max.y + 2f - p.y - 1.0f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hc.collider != col) continue;
                    // olha para fora (para o lado aberto mais perto): o lado curto do toldo aponta para a rua
                    var fora = emX ? new Vector3(0f, 0f, Mathf.Sign(p.z - b.center.z + 1e-4f)) : new Vector3(Mathf.Sign(p.x - b.center.x + 1e-4f), 0f, 0f);
                    if (Adicionar(p, p + fora * 3f)) achados++;
                }
            }
            Debug.Log($"[Chuva etapa 4] abrigos: {vagas.Count} vagas ({lojasFeitas.Count} lojas do marquises_chuva.json + {achados} sob toldos com colisor)");
        }

        bool Adicionar(Vector3 p, Vector3 olhar)
        {
            if (vagas.Count >= maxVagas) return false;
            foreach (var v in vagas) if ((v.pos - p).sqrMagnitude < 0.75f * 0.75f) return false;
            var go = new GameObject("Abrigo_" + vagas.Count); go.transform.SetParent(pasta, false); go.transform.position = p;
            go.SetActive(false);                                                                     // ligadas só na tempestade
            var alvo = new GameObject("olhar").transform; alvo.SetParent(go.transform, false); alvo.position = olhar + Vector3.up * 1.4f;
            var pc = go.AddComponent<PontoCenario>();
            pc.tipo = PontoCenario.Tipo.Abrigo; pc.maxNoRaio = 1; pc.raioLotacao = 0.6f; pc.atraiPassantes = true; pc.raioAtracao = 25f;
            pc.minutosAteSair = minutosNoAbrigo; pc.probabilidade = 1f; pc.olharPara = alvo;
            go.SetActive(ligadas);
            vagas.Add(new Vaga { pos = p, olhar = olhar, ponto = pc });
            return true;
        }

        // ---------------------------------------------------------------- empinadores / Digo

        /// <summary>Reserva a vaga livre mais perto de <paramref name="de"/> (até <paramref name="raio"/> m). A vaga sai da lista
        /// dos moradores enquanto estiver reservada.</summary>
        public static bool Reservar(object quem, Vector3 de, float raio, out Vector3 ponto, out Vector3 olhar)
        {
            ponto = olhar = default;
            var a = Instancia; if (a == null || quem == null) return false;
            if (a.reservas.TryGetValue(quem, out var ja)) { ponto = ja.pos; olhar = ja.olhar; return true; }
            Vaga melhor = null; float md = raio * raio;
            foreach (var v in a.vagas)
            {
                if (v.dono != null || (v.ponto != null && v.ponto.isActiveAndEnabled && v.ponto.Lotacao > 0)) continue;
                float d = (v.pos - de).sqrMagnitude; if (d >= md) continue;
                md = d; melhor = v;
            }
            if (melhor == null) return false;
            melhor.dono = quem; a.reservas[quem] = melhor;
            if (melhor.ponto != null) melhor.ponto.enabled = false;
            ponto = melhor.pos; olhar = melhor.olhar; return true;
        }

        /// <summary>Devolve a vaga reservada.</summary>
        public static void Liberar(object quem)
        {
            var a = Instancia; if (a == null || quem == null) return;
            if (!a.reservas.TryGetValue(quem, out var v)) return;
            a.reservas.Remove(quem); v.dono = null;
            if (v.ponto != null) v.ponto.enabled = true;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 12/11/2026 (o12c, otimização para o PC de 4 GB; TT mediu 706 MB sempre vivos com os 13 modelos de carro estacionado): os
    /// carros estacionados do <see cref="PovoarCidade"/> só têm modelo (malha, texturas, colisão) a até <see cref="Aparece"/> m do
    /// jogador, num pool limitado (<see cref="Limite"/>). Longe fica só o lugar (<see cref="CarroEstacionado"/>: posição, giro, caixa,
    /// NavMeshObstacle), que o trânsito, as vagas e os cenários continuam usando como antes.
    ///  • o modelo é pedido com Resources.LoadAsync quando o 1º carro dele vai aparecer (sem travar o quadro);
    ///  • carro que se afasta além de <see cref="Some"/> m (ou é desligado pelo ReguladorTransito) volta ao pool do modelo;
    ///  • modelo sem nenhum carro posto há <see cref="SOLTAR_S"/> s sai do cache; a memória volta no próximo Resources.UnloadUnusedAssets
    ///    (o do StreamingSetores na build; no editor, um nosso, no máximo 1 a cada <see cref="LIMPEZA_S"/> s e só se algo saiu — nunca por quadro).
    /// </summary>
    public class EstacionadosPerto : MonoBehaviour
    {
        /// <summary>Raio (m) em que o modelo aparece e em que ele sai (folga para não ficar pondo e tirando).</summary>
        public static float Aparece => Mundo.OrcamentoVideo.Minimo ? 90f : 150f;
        public static float Some => Mundo.OrcamentoVideo.Minimo ? 110f : 180f;
        /// <summary>Quantos carros estacionados com modelo ao mesmo tempo.</summary>
        public static int Limite => Mundo.OrcamentoVideo.Minimo ? 12 : 30;
        const float INTERVALO = 0.25f, SOLTAR_S = 20f, LIMPEZA_S = 60f;
        const int POR_VOLTA = 2, LIVRES_POR_MODELO = 2;

        /// <summary>Medição (teste): lugares, modelos postos agora, modelos carregados, quantas vezes cada coisa aconteceu.</summary>
        public static int Lugares, Postos, ModelosCarregados, Cargas, Solturas, Limpezas;

        static readonly List<CarroEstacionado> lugares = new List<CarroEstacionado>();
        class Cache { public GameObject prefab; public ResourceRequest pedido; public int usos, contados; public float semUsoDesde; public readonly Stack<GameObject> livres = new Stack<GameObject>(); }
        static readonly Dictionary<string, Cache> cache = new Dictionary<string, Cache>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { lugares.Clear(); cache.Clear(); Lugares = Postos = ModelosCarregados = Cargas = Solturas = Limpezas = 0; }

        /// <summary>O PovoarCidade criou um lugar de carro estacionado.</summary>
        public static void Registrar(CarroEstacionado c) { if (c != null) lugares.Add(c); }

        float proximo, ultimaLimpeza = -999f; bool soltouAlgo, temStreaming;
        Transform guarda;
        readonly List<CarroEstacionado> cand = new List<CarroEstacionado>();

        void Start()
        {
            // fora do PovoamentoCidade (quem varre os carro_ de lá não vê o pool); desligado: modelo guardado não aparece nem colide
            guarda = new GameObject("EstacionadosPool").transform;
            guarda.gameObject.SetActive(false);
            temStreaming = FindFirstObjectByType<Mundo.StreamingSetores>() != null;
            // NavMeshObstacle de cada lugar pela caixa do modelo (o ObstaculosNpc punha o mesmo a partir dos Renderers, que agora só existem perto)
            foreach (var c in lugares) if (c != null) Obstaculo(c);
        }

        void OnDestroy() { cache.Clear(); lugares.Clear(); if (guarda != null) Destroy(guarda.gameObject); }

        void Update()
        {
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + INTERVALO;
            // sem jogador (tela de carregamento) não põe nem tira nada: no 1º Play a câmera ainda na origem carregou 10 modelos
            // de carros da Vila que o TrafegoCidade apagaria logo depois (TirarEstacionadosDasFaixas); com o jogador já na Vila e o trânsito
            // ainda montando, foram 5 — por isso espera também o TrafegoCidade.EstacionadosArrumados
            var j = Jogador.Atual; if (j == null) return;
            if (TrafegoCidade.Ativo && TrafegoCidade.Instancia != null && !TrafegoCidade.EstacionadosArrumados) return;   // o trânsito ainda vai apagar/desligar lugares
            lugares.RemoveAll(x => x == null);   // TrafegoCidade.TirarEstacionadosDasFaixas apaga os que ficam em cima de uma faixa
            Lugares = lugares.Count;
            var o = j.transform.position;
            float ap2 = Aparece * Aparece, so2 = Some * Some;
            int postos = 0;
            cand.Clear();
            foreach (var c in lugares)
            {
                float d2 = (c.transform.position - o).sqrMagnitude;
                bool ligado = c.gameObject.activeInHierarchy;
                if (c.visual != null)
                {
                    if (!ligado || d2 > so2) Devolver(c); else postos++;
                }
                else if (ligado && d2 < ap2) cand.Add(c);
            }
            // usos de cada modelo recontados (um lugar apagado com o modelo dentro leva o modelo junto e não pode segurar o cache)
            foreach (var e in cache.Values) e.contados = 0;
            foreach (var c in lugares) if (c.visual != null && cache.TryGetValue(c.modelo, out var ec)) ec.contados++;
            foreach (var e in cache.Values) { if (e.usos > 0 && e.contados == 0) e.semUsoDesde = Time.unscaledTime; e.usos = e.contados; }
            if (cand.Count > 0)
            {
                cand.Sort((a, b) => (a.transform.position - o).sqrMagnitude.CompareTo((b.transform.position - o).sqrMagnitude));
                int feitos = 0;
                foreach (var c in cand)
                {
                    if (postos >= Limite || feitos >= POR_VOLTA) break;
                    if (Por(c)) { postos++; feitos++; }
                }
            }
            Postos = postos;
            // modelos sem uso
            int carregados = 0; float agora = Time.unscaledTime;
            foreach (var kv in cache)
            {
                var e = kv.Value;
                if (e.prefab == null)
                {
                    // pedido que chegou do disco depois que o carro já tinha saído do raio: o ResourceRequest segura o modelo
                    if (e.pedido != null && e.pedido.isDone && agora - e.semUsoDesde > SOLTAR_S) { e.pedido = null; soltouAlgo = true; Solturas++; }
                    continue;
                }
                if (e.usos > 0) { carregados++; continue; }
                if (agora - e.semUsoDesde < SOLTAR_S) { carregados++; continue; }
                while (e.livres.Count > 0) { var g = e.livres.Pop(); if (g != null) Destroy(g); }
                e.prefab = null; e.pedido = null; soltouAlgo = true; Solturas++;
            }
            ModelosCarregados = carregados;
            if (soltouAlgo)
            {
                if (!temStreaming) temStreaming = FindFirstObjectByType<Mundo.StreamingSetores>() != null;   // raro: só quando algo saiu
                if (temStreaming) { Mundo.StreamingSetores.PedirLimpeza(); soltouAlgo = false; }
                else if (agora - ultimaLimpeza > LIMPEZA_S) { ultimaLimpeza = agora; soltouAlgo = false; Limpezas++; Resources.UnloadUnusedAssets(); }
            }
        }

        /// <summary>Põe o modelo no lugar (false = o modelo ainda está chegando do disco).</summary>
        bool Por(CarroEstacionado c)
        {
            if (string.IsNullOrEmpty(c.modelo)) return false;
            if (!cache.TryGetValue(c.modelo, out var e)) { e = new Cache(); cache[c.modelo] = e; }
            if (e.prefab == null)
            {
                if (e.pedido == null) { e.pedido = Resources.LoadAsync<GameObject>("Povoamento/Carros/" + c.modelo); e.semUsoDesde = Time.unscaledTime; Cargas++; return false; }
                if (!e.pedido.isDone) return false;
                e.prefab = e.pedido.asset as GameObject; e.pedido = null;
                if (e.prefab == null) { Debug.LogWarning($"[Estacionados] modelo {c.modelo} não encontrado em Resources/Povoamento/Carros"); return false; }
            }
            GameObject g = null;
            while (e.livres.Count > 0 && g == null) g = e.livres.Pop();
            if (g == null)
            {
                g = Instantiate(e.prefab, c.transform, false);
                // a mesma colisão no formato real que o TrafegoCidade.ColisaoEstacionados dava a todos na partida
                if (g.GetComponentInChildren<Collider>() == null) TrafegoCidade.ColisaoUm(g.transform);
            }
            else g.transform.SetParent(c.transform, false);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
            g.SetActive(true);
            c.visual = g; e.usos++;
            return true;
        }

        void Devolver(CarroEstacionado c)
        {
            var g = c.visual; c.visual = null;
            if (!cache.TryGetValue(c.modelo, out var e)) { if (g != null) Destroy(g); return; }
            e.usos = Mathf.Max(0, e.usos - 1);
            if (e.usos == 0) e.semUsoDesde = Time.unscaledTime;
            if (g == null) return;
            if (e.livres.Count < LIVRES_POR_MODELO) { g.transform.SetParent(guarda, false); e.livres.Push(g); }
            else Destroy(g);
        }

        /// <summary>O mesmo NavMeshObstacle que o ObstaculosNpc.Garantir dava ao carro (caixa do carro, recortando o NavMesh parado).</summary>
        static void Obstaculo(CarroEstacionado c)
        {
            var go = c.gameObject;
            if (go.GetComponent<NavMeshObstacle>() != null || !CarroEstacionado.Limites(c.transform, out var b)) return;
            var ob = go.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Box;
            ob.center = go.transform.InverseTransformPoint(b.center);
            var s = go.transform.lossyScale;
            var tam = Quaternion.Inverse(go.transform.rotation) * b.size;
            ob.size = new Vector3(Mathf.Abs(tam.x) / Mathf.Max(0.01f, s.x), Mathf.Abs(tam.y) / Mathf.Max(0.01f, s.y), Mathf.Abs(tam.z) / Mathf.Max(0.01f, s.z));
            ob.carving = true; ob.carveOnlyStationary = true; ob.carvingMoveThreshold = 0.2f; ob.carvingTimeToStationary = 0.5f;
        }
    }
}

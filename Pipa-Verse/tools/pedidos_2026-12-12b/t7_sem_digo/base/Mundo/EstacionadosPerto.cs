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
        /// <summary>13/11 (o12c): lugares que estavam em cima de uma faixa e já ganharam vaga fora dela / que não tinham vaga (apagados).</summary>
        public static int VagasAchadas, SemVaga;

        static readonly List<CarroEstacionado> lugares = new List<CarroEstacionado>();
        /// <summary>23/11/2026 (P06): os lugares, para o OrcamentoVistaCarros contar a cada quadro o modelo que acabou de ser posto.</summary>
        public static List<CarroEstacionado> LugaresAtuais => lugares;
        class Cache { public GameObject prefab; public ResourceRequest pedido; public int usos, contados; public float semUsoDesde; public readonly Stack<GameObject> livres = new Stack<GameObject>(); }
        static readonly Dictionary<string, Cache> cache = new Dictionary<string, Cache>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { conferidos.Clear(); lugares.Clear(); cache.Clear(); Lugares = Postos = ModelosCarregados = Cargas = Solturas = Limpezas = VagasAchadas = SemVaga = 0; }

        /// <summary>O PovoarCidade criou um lugar de carro estacionado.</summary>
        public static void Registrar(CarroEstacionado c) { if (c != null) lugares.Add(c); }

        float proximo, ultimaLimpeza = -999f; bool soltouAlgo, temStreaming;
        Transform guarda;
        readonly List<CarroEstacionado> cand = new List<CarroEstacionado>(), semVagaAinda = new List<CarroEstacionado>();
        readonly List<VagasEstacionados.Caixa> ocupadas = new List<VagasEstacionados.Caixa>();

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
            cand.Clear(); semVagaAinda.Clear();
            // 13/11 (o12c): a vaga de quem estava em cima da faixa é escolhida perto do jogador, com o cenário de lá carregado (na build
            // as casas/postes chegam com as cenas de setor a ≥ 110 m; aqui 30 m antes disso e sem carga de setor em andamento)
            float rv = temStreaming ? Mathf.Min(Aparece, Mundo.StreamingSetores.RaioEntra - 30f) : Aparece;
            bool quieto = !temStreaming || Mundo.CenasSetores.EmAndamento == 0;
            foreach (var c in lugares)
            {
                float d2 = (c.transform.position - o).sqrMagnitude;
                bool ligado = c.gameObject.activeInHierarchy;
                if (c.precisaVaga) { if (ligado && quieto && d2 < rv * rv) semVagaAinda.Add(c); continue; }
                if (c.visual != null)
                {
                    // 16/11/2026 (o12l): posto antes de o cenário de lá chegar — confere (de 2 em 2 s) com a célula carregada
                    if (ligado && quieto && d2 < rv * rv && Hora(c) && Encosta(c)) { Devolver(c); c.precisaVaga = true; continue; }
                    if (!ligado || d2 > so2) Devolver(c); else postos++;
                }
                else if (ligado && d2 < ap2)
                {
                    // 16/11/2026 (o12l): o lugar foi sorteado na carga, quando o prédio/casa daquela célula ainda não tinha chegado com a
                    // cena de setor (picape entrava 0,38 m no LP_Predio_Q25_101). Com o cenário de lá carregado, se a caixa do carro
                    // encosta em algo sólido, o lugar vai procurar vaga (VagasEstacionados) em vez de pôr o modelo ali.
                    if (quieto && d2 < rv * rv && Hora(c) && Encosta(c)) { c.precisaVaga = true; continue; }
                    cand.Add(c);
                }
            }
            if (semVagaAinda.Count > 0) { semVagaAinda.Sort((a, b) => (a.transform.position - o).sqrMagnitude.CompareTo((b.transform.position - o).sqrMagnitude)); Vaga(semVagaAinda[0]); }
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

        /// <summary>13/11 (o12c): leva o lugar para a vaga fora das faixas (VagasEstacionados) ou apaga, se não houver (como antes).</summary>
        void Vaga(CarroEstacionado c) => VagaAgora(c);

        /// <summary>16/11/2026 (o12l): a caixa do carro (medidas do modelo, +10 cm, de 25 cm a 1,65 m do chão) encosta em algo sólido do
        /// cenário (prédio, casa, muro, poste)? O próprio lugar ainda não tem colisor (o modelo não foi posto).</summary>
        static readonly Collider[] bufEncosta = new Collider[128];   // o modelo do próprio carro já tem ~30 colisores
        // cada lugar é conferido de 2 em 2 s enquanto está perto (o prédio da célula pode chegar depois com a cena de setor)
        static readonly Dictionary<CarroEstacionado, float> conferidos = new Dictionary<CarroEstacionado, float>();
        static bool Hora(CarroEstacionado c) { float t = Time.unscaledTime; if (conferidos.TryGetValue(c, out var p) && t < p) return false; conferidos[c] = t + 2f; return true; }
        static bool Encosta(CarroEstacionado c)
        {
            if (!VagasEstacionados.CaixaDe(c.transform, out var cx)) return false;
            var centro = new Vector3(cx.c.x, c.transform.position.y + 0.95f, cx.c.y);
            var giro = Quaternion.LookRotation(new Vector3(cx.u.x, 0f, cx.u.y));
            int n = Physics.OverlapBoxNonAlloc(centro, new Vector3(cx.hw + 0.1f, 0.7f, cx.hl + 0.1f), bufEncosta, giro, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!bufEncosta[i].transform.IsChildOf(c.transform)) return true;   // o próprio modelo não conta
            return false;
        }

        void VagaAgora(CarroEstacionado c)
        {
            ocupadas.Clear();
            foreach (var o in lugares)
                if (o != null && o != c && !o.precisaVaga && VagasEstacionados.CaixaDe(o.transform, out var cx)) ocupadas.Add(cx);
            var t = c.transform; var antes = t.position;
            if (!VagasEstacionados.Achar(c, ocupadas, out var pos, out var giro, out var porque))
            {
                SemVaga++;
                Debug.Log($"[Estacionados] {c.name} ({c.modelo}) {porque}: apagado (como antes)");
                lugares.Remove(c); Destroy(c.gameObject);
                return;
            }
            // os cenários de veículo (GerenteCenarios: CarroQuebrado/PortaMalas) deste carro vão junto
            var velho = t.localToWorldMatrix;
            t.SetPositionAndRotation(pos, giro);
            var novo = t.localToWorldMatrix * velho.inverse;
            foreach (var pc in GTA4.PontoCenarioPop.todos)
                if (pc != null && pc.carro == t)
                {
                    var pt = pc.transform; var r = novo.rotation * pt.rotation;
                    pt.SetPositionAndRotation(novo.MultiplyPoint3x4(pt.position), Quaternion.LookRotation(Vector3.ProjectOnPlane(r * Vector3.forward, Vector3.up).normalized, Vector3.up));
                }
            c.precisaVaga = false; VagasAchadas++;
            var ob = c.GetComponent<NavMeshObstacle>(); if (ob != null) ob.enabled = true; else Obstaculo(c);
            Debug.Log($"[Estacionados] {c.name} ({c.modelo}) foi para a vaga: {antes:F1} → {pos:F1} ({Vector3.Distance(antes, pos):F1} m)");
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
            ob.enabled = !c.precisaVaga;   // 13/11 (o12c): em cima da faixa, sem vaga ainda: não recorta o NavMesh da rua
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// Cachorros de rua (kit Bublisher, 05/10): espalha os cães pelas calçadas/asfalto/grama da cidade
    /// e cada um passeia, corre, senta, cheira o chão e abana o rabo (CaoDeRua). Prefabs em Resources/Animais/Caes.
    /// </summary>
    public class AnimaisCidade : MonoBehaviour
    {
        /// <summary>Velocidade do pé no apoio (m/s, escala 1) medida nos clipes (tools/ue/rs/animais_passada.cs).</summary>
        public struct Raca { public string nome; public int qtd; public float escMin, escMax, vAndar, vTrote, vCorrer; }

        static readonly Raca[] RACAS =
        {
            new Raca { nome = "cur",            qtd = 6, escMin = 1.00f, escMax = 1.20f, vAndar = 0.11f, vTrote = 0.37f,  vCorrer = 0.38f },
            new Raca { nome = "germanshepherd", qtd = 4, escMin = 0.92f, escMax = 1.05f, vAndar = 0.37f, vTrote = 0.735f, vCorrer = 0.96f },
            new Raca { nome = "pug",            qtd = 3, escMin = 0.92f, escMax = 1.05f, vAndar = 0.16f, vTrote = 0.46f,  vCorrer = 0.77f },
            new Raca { nome = "chihuahua",      qtd = 3, escMin = 0.95f, escMax = 1.10f, vAndar = 0.13f, vTrote = 0.34f,  vCorrer = 0.38f },
            new Raca { nome = "corgi",          qtd = 2, escMin = 0.95f, escMax = 1.05f, vAndar = 0.17f, vTrote = 0.49f,  vCorrer = 0.84f },
        };

        public static readonly List<Vector3> pontosRua = new List<Vector3>();
        public static readonly List<CaoDeRua> caes = new List<CaoDeRua>();
        /// <summary>Os pontos de rua DESTA carga da cidade já foram coletados (os cães dos bairros esperam por isto).</summary>
        public static bool Prontos { get; private set; }

        // 04/11/2026: as listas são estáticas — sem zerar, a recarga da cidade somava os cães destruídos da carga anterior
        // ("[Animais] 76 cães" em vez de 18) e segurava os objetos na memória.
        static void Zerar() { caes.Clear(); pontosRua.Clear(); Prontos = false; montando = false; }
        void Awake() { Zerar(); montando = true; tMontar = Time.realtimeSinceStartup; }
        void OnDestroy() => Zerar();

        // 05/11/2026 (agente K, ativação travada): o Start lia os 5 prefabs dos cães (Instantiate com leitura síncrona do disco) e
        // sondava o NavMesh em todas as calçadas num quadro só — dentro do quadro da ativação da cidade (editor 5,7 s; build
        // ~0,4 s). Agora é uma corrotina por baixo da tela de carregamento (JogoDemo.Carregamento espera Montando = false):
        // prefabs com Resources.LoadAsync, sondagem e cães em fatias de FATIA_MS. Mesmos sorteios: a sequência do
        // Random 4051 é guardada entre os quadros (Random.state) e devolvida aos outros sistemas; os cães dos bairros
        // (CaesDosBairros, que acrescenta pontos) só começam com Prontos, no fim — os 18 escolhem destino na mesma lista de antes.
        static bool montando; static float tMontar; static int nPisos;
        const float FATIA_MS = 8f;
        /// <summary>Os cães da cidade ainda estão nascendo (guarda de 30 s).</summary>
        public static bool Montando => montando && Time.realtimeSinceStartup - tMontar < 30f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarMontagem() { montando = false; }

        Random.State meuRandom, outroRandom;
        void Meu() { outroRandom = Random.state; Random.state = meuRandom; }
        void Devolve() { meuRandom = Random.state; Random.state = outroRandom; }

        System.Collections.IEnumerator Start()
        {
            float t0 = Time.realtimeSinceStartup;
            // prefabs em segundo plano (antes: o 1º Instantiate de cada raça lia o disco no meio do quadro)
            var pedidos = new ResourceRequest[RACAS.Length];
            for (int k = 0; k < RACAS.Length; k++) pedidos[k] = Resources.LoadAsync<GameObject>("Animais/Caes/" + RACAS[k].nome);

            outroRandom = Random.state;
            Random.InitState(4051);
            meuRandom = Random.state; Random.state = outroRandom;

            // pontos de rua: o NavMesh é sondado aos poucos, na mesma ordem.
            // 05/11/2026 (agente HH): a escolha dos pisos (FindObjectsByType + nome de ~77 mil MeshRenderers, ~250 ms no editor) saiu
            // do quadro da ativação da cidade: vai pela FilaCarga (quadros seguintes, por baixo da barra). O que conta ligado/ativo é
            // lido no 1º pedaço, de uma vez (mesma lista de antes); os nomes e tamanhos, em fatias.
            pontosRua.Clear();
            var pisos = new List<Bounds>();
            bool pisosProntos = false;
            FilaCarga.Pedir(this, "AnimaisCidade.Pisos", EscolherPisos(pisos, () => pisosProntos = true));
            while (!pisosProntos) yield return null;
            int ir = 0;
            while (ir < pisos.Count)
            {
                float ti = Time.realtimeSinceStartup;
                Meu();
                while (ir < pisos.Count && (Time.realtimeSinceStartup - ti) * 1000f < FATIA_MS) ColetarPontos(pisos[ir++]);
                Devolve();
                if (ir < pisos.Count) yield return null;
            }
            nPisos = pisos.Count;
            if (pontosRua.Count < 10) { Debug.LogWarning("[Animais] poucos pontos de rua: " + pontosRua.Count); Prontos = true; montando = false; yield break; }
            foreach (var rq in pedidos) while (!rq.isDone) yield return null;

            var raiz = new GameObject("AnimaisCidade").transform;
            for (int k = 0; k < RACAS.Length; k++)
            {
                var r = RACAS[k];
                var pf = pedidos[k].asset as GameObject;
                if (pf == null) { Debug.LogWarning("[Animais] prefab faltando: " + r.nome); continue; }
                for (int i = 0; i < r.qtd; i++)
                {
                    Meu();
                    var p = pontosRua[Random.Range(0, pontosRua.Count)];
                    var go = new GameObject("Cao_" + r.nome + "_" + i);
                    go.transform.SetParent(raiz);
                    go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                    var visual = Instantiate(pf, go.transform);
                    visual.name = "visual";
                    float esc = Random.Range(r.escMin, r.escMax);
                    go.transform.localScale = Vector3.one * esc;
                    var cao = go.AddComponent<CaoDeRua>();
                    cao.Configurar(r, esc, visual.GetComponent<Animator>());
                    caes.Add(cao);
                    Devolve();
                    yield return null;   // um cão por quadro
                }
            }
            Prontos = true;
            montando = false;
            Debug.Log($"[Animais] {caes.Count} cães, {pontosRua.Count} pontos de rua em {nPisos} pisos (montados em {Time.realtimeSinceStartup - t0:F1}s, por baixo da tela de carregamento)");
        }

        /// <summary>
        /// 05/11/2026 (agente HH): os pisos de <see cref="Piso"/> em fatias de <see cref="FATIA_MS"/> pela <see cref="FilaCarga"/>.
        /// 1º pedaço: todos os MeshRenderers e quem está ligado e ativo (como o Start de antes via, num quadro só); depois os nomes.
        /// </summary>
        static System.Collections.IEnumerator EscolherPisos(List<Bounds> pisos, System.Action pronto)
        {
            try
            {
                // 06/11/2026 (agente SS): cidade por partes. Os pisos que o pipeline das cenas de setor já mediu (o visual pode estar
                // numa cena de setor descarregada; o NavMesh e o chão ficam no núcleo) vêm do pacote, na ordem da varredura dele; a
                // varredura só olha o que ficou fora do pacote (DadosSetoresCidade.Ignorar)
                var pacote = PipaVerse.Mundo.DadosSetoresCidade.Atual;
                if (pacote != null && pacote.pisos != null) pisos.AddRange(pacote.pisos);
                var todos = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
                var ligados = new List<MeshRenderer>(todos.Length / 2);
                foreach (var mr in todos) if (mr.enabled && mr.gameObject.activeInHierarchy) ligados.Add(mr);
                yield return null;
                float ti = Time.realtimeSinceStartup;
                for (int i = 0; i < ligados.Count; i++)
                {
                    var mr = ligados[i];
                    if (mr != null && PisoNome(mr, out var bp) && !PipaVerse.Mundo.DadosSetoresCidade.Ignorar(mr.transform)) pisos.Add(bp);
                    if ((Time.realtimeSinceStartup - ti) * 1000f >= FATIA_MS) { yield return null; ti = Time.realtimeSinceStartup; }
                }
            }
            finally { pronto(); }
        }

        /// <summary>Calçada, asfalto ou gramado da cidade (fora da mata) que entra na coleta de pontos.</summary>
        static bool Piso(MeshRenderer mr, out Bounds b)
        {
            b = default;
            if (!mr.enabled || !mr.gameObject.activeInHierarchy) return false;
            return PisoNome(mr, out b);
        }

        /// <summary>A parte de <see cref="Piso"/> que não depende de ligado/ativo: nome e tamanho.</summary>
        public static bool PisoNome(MeshRenderer mr, out Bounds b)
        {
            b = default;
            string n = mr.name.ToLowerInvariant();
            if (!(n.StartsWith("calcada") || n.StartsWith("asfalto") || n.StartsWith("grama_") || n.StartsWith("rua") || n.StartsWith("beco") || n.StartsWith("viela"))) return false;
            b = mr.bounds;
            return !(b.size.x > 200f || b.size.z > 200f);
        }

        /// <summary>Pontos no NavMesh em cima de um piso (mesmas amostras de antes).</summary>
        static void ColetarPontos(Bounds b)
        {
            int amostras = Mathf.Clamp(Mathf.RoundToInt(b.size.x * b.size.z / 40f), 1, 12);
            for (int i = 0; i < amostras; i++)
            {
                var q = new Vector3(Random.Range(b.min.x, b.max.x), b.max.y + 0.5f, Random.Range(b.min.z, b.max.z));
                if (NavMesh.SamplePosition(q, out var hit, 1.2f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - b.max.y) < 0.6f)
                    pontosRua.Add(hit.position);
            }
        }
    }

    /// <summary>
    /// Um cachorro: NavMeshAgent move a raiz; o visual (filho) assenta no chão real por raio e inclina com a rampa.
    /// A velocidade do clipe acompanha a velocidade real do corpo (pé não escorrega).
    /// </summary>
    public class CaoDeRua : MonoBehaviour
    {
        enum Fase { Parado, Rabo, Passeio, Corrida, Sentado, Cheirando }

        AnimaisCidade.Raca raca;
        float esc;
        Animator anim;
        Transform visual;
        NavMeshAgent agente;
        Fase fase;
        float fimFase, travado, ySuave, ultimaDist;
        string estadoAtual, clipeLoc;
        float vClipe = 1f;
        Quaternion inclinacao = Quaternion.identity;
        Vector3 raioDe, chaoNormal = Vector3.up; float chaoY; bool temChao; int raioQuadro = -999;
        static Transform jogador;

        public void Configurar(AnimaisCidade.Raca r, float escala, Animator a)
        {
            raca = r; esc = escala; anim = a; visual = a.transform;
            gameObject.layer = Tri.CamadaMoradores;
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaMoradores;
            agente = gameObject.AddComponent<NavMeshAgent>();
            agente.agentTypeID = 0;
            agente.radius = 0.25f;
            agente.height = 0.6f;
            agente.baseOffset = 0f;
            agente.angularSpeed = 300f;
            agente.acceleration = 6f;
            agente.stoppingDistance = 0.4f;
            agente.autoBraking = true;
            agente.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agente.avoidancePriority = Random.Range(40, 60);
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.direction = 2; col.radius = 0.12f; col.height = 0.7f; col.center = new Vector3(0, 0.2f, 0.05f);
            ySuave = transform.position.y;
            anim.Play("Parado", 0, Random.value);
            IniciarFase(Random.value < 0.6f ? Fase.Passeio : Fase.Parado);
        }

        void Tocar(string estado, float transicao = 0.25f)
        {
            if (estadoAtual == estado) return;
            estadoAtual = estado;
            anim.CrossFadeInFixedTime(estado, transicao, 0);
        }

        void IniciarFase(Fase f)
        {
            if (fase == Fase.Sentado && f != Fase.Sentado) { Tocar("Levantar", 0.15f); }
            if (fase == Fase.Cheirando && f != Fase.Cheirando) { Tocar("CheirarFim", 0.15f); }
            fase = f; travado = 0f; ultimaDist = float.MaxValue;
            switch (f)
            {
                case Fase.Parado:
                    agente.isStopped = true; fimFase = Time.time + Random.Range(2f, 6f);
                    if (estadoAtual != "Levantar" && estadoAtual != "CheirarFim") Tocar("Parado");
                    break;
                case Fase.Rabo:
                    agente.isStopped = true; fimFase = Time.time + Random.Range(2f, 4f); Tocar("Rabo");
                    break;
                case Fase.Sentado:
                    agente.isStopped = true; fimFase = Time.time + Random.Range(6f, 14f); Tocar("SentarIni", 0.2f);
                    break;
                case Fase.Cheirando:
                    agente.isStopped = true; fimFase = Time.time + Random.Range(3f, 7f); Tocar("CheirarIni", 0.2f);
                    break;
                case Fase.Passeio:
                case Fase.Corrida:
                    bool corre = f == Fase.Corrida;
                    bool trote = !corre && Random.value < 0.6f;
                    clipeLoc = corre ? "Correr" : trote ? "Trote" : "Andar";
                    // velocidade do clipe na escala do cão; correr toca o ciclo mais rápido (galope de verdade tem cadência maior)
                    float mult = corre ? 1.7f : trote ? 1.1f : 1f;
                    vClipe = (corre ? raca.vCorrer : trote ? raca.vTrote : raca.vAndar) * esc;
                    agente.speed = vClipe * mult;
                    if (!EscolherDestino(corre ? 25f : 8f, corre ? 70f : 35f)) { IniciarFase(Fase.Parado); return; }
                    agente.isStopped = false;
                    fimFase = Time.time + 90f;
                    break;
            }
        }

        bool EscolherDestino(float dMin, float dMax)
        {
            var pts = AnimaisCidade.pontosRua;
            for (int k = 0; k < 24; k++)
            {
                var p = pts[Random.Range(0, pts.Count)];
                float d = Vector3.Distance(p, transform.position);
                if (d < dMin || d > dMax) continue;
                if (agente.SetDestination(p)) return true;
            }
            return false;
        }

        float proxFora; int tentativasFora;

        void Update()
        {
            if (anim == null) return;
            if (!agente.isOnNavMesh)
            {
                // 16/11/2026 (o12l): fora do NavMesh o cão ficava parado onde nasceu — às vezes dentro de um prédio (pastor no 93,
                // chihuahua no Q20_113). Vai para o NavMesh mais perto (até 3 m); se não houver, some (não fica dentro de nada).
                if (Time.time >= proxFora)
                {
                    proxFora = Time.time + 1f;
                    if (NavMesh.SamplePosition(transform.position, out var hf, 3f, NavMesh.AllAreas)) agente.Warp(hf.position);
                    else if (++tentativasFora >= 3) gameObject.SetActive(false);
                }
                return;
            }
            if (jogador == null) { var j = GameObject.Find("Jogador"); if (j) jogador = j.transform; }
            bool andando = fase == Fase.Passeio || fase == Fase.Corrida;

            if (andando)
            {
                float v = agente.velocity.magnitude;
                if (v > 0.03f)
                {
                    Tocar(clipeLoc, 0.3f);
                    anim.speed = Mathf.Clamp(v / Mathf.Max(0.01f, vClipe), 0.5f, 2.4f);
                }
                else if (agente.pathPending == false) { Tocar("Parado", 0.3f); anim.speed = 1f; }

                if (!agente.pathPending)
                {
                    float rest = agente.remainingDistance;
                    if (rest <= agente.stoppingDistance + 0.1f) { anim.speed = 1f; IniciarFase(SortearParada()); return; }
                    if (rest > ultimaDist - 0.05f * Time.deltaTime) travado += Time.deltaTime; else travado = 0f;
                    ultimaDist = rest;
                    if (travado > 3f) { anim.speed = 1f; IniciarFase(Fase.Parado); return; }
                }
            }
            else
            {
                anim.speed = 1f;
                if ((estadoAtual == "Levantar" || estadoAtual == "CheirarFim") && anim.GetCurrentAnimatorStateInfo(0).normalizedTime <= 0.02f && !anim.IsInTransition(0))
                    Tocar(fase == Fase.Rabo ? "Rabo" : "Parado", 0.2f);
                // jogador perto: vira para ele e abana o rabo
                if (jogador != null && fase == Fase.Parado)
                {
                    var dj = jogador.position - transform.position; dj.y = 0;
                    if (dj.magnitude < 4f)
                    {
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dj), 120f * Time.deltaTime);
                        if (estadoAtual == "Parado") { fase = Fase.Rabo; fimFase = Time.time + 3f; Tocar("Rabo"); }
                    }
                }
                if (Time.time > fimFase) IniciarFase(Random.value < 0.45f ? Fase.Corrida : Fase.Passeio);
            }
            if (andando && Time.time > fimFase) IniciarFase(Fase.Parado);
        }

        Fase SortearParada()
        {
            float r = Random.value;
            return r < 0.35f ? Fase.Parado : r < 0.6f ? Fase.Cheirando : r < 0.85f ? Fase.Sentado : Fase.Rabo;
        }

        void LateUpdate()
        {
            if (visual == null) return;
            // assenta o visual no chão de verdade (o NavMesh é aproximado) e inclina com a rampa, limitado a 20°
            // 31/10/2026 (60 fps: 38 raios por quadro): o chão é fixo; o raio só é refeito quando o cão anda mais de 1 cm ou a cada 30 quadros
            var pos = transform.position;
            if (Time.frameCount - raioQuadro > 30 || (pos - raioDe).sqrMagnitude > 0.0001f)
            {
                raioDe = pos; raioQuadro = Time.frameCount;
                temChao = Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out var h, 1.4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                if (temChao) { chaoY = h.point.y; chaoNormal = h.normal; }
            }
            float alvoY = temChao ? chaoY : pos.y; Vector3 normal = temChao ? chaoNormal : Vector3.up;
            ySuave = Mathf.Lerp(ySuave, alvoY, 1f - Mathf.Exp(-14f * Time.deltaTime));
            if (Vector3.Angle(normal, Vector3.up) > 20f) normal = Vector3.RotateTowards(Vector3.up, normal, 20f * Mathf.Deg2Rad, 0f);
            var alvoInc = Quaternion.FromToRotation(Vector3.up, transform.InverseTransformDirection(normal));
            inclinacao = Quaternion.Slerp(inclinacao, alvoInc, 1f - Mathf.Exp(-8f * Time.deltaTime));
            visual.localRotation = inclinacao;
            visual.localPosition = new Vector3(0, (ySuave - transform.position.y) / esc, 0);
        }
    }
}

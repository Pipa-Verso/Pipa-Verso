using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// POP-06 / POP-07 / POP-08 / POP-09: gerente dos pontos de cenário.
    /// • Pontos: os colocados na cena (PontoCenarioPop) + os gerados sozinhos uma vez (POP-07): bancos → SentarBanco, vitrines → Vitrine,
    ///   barracas → Banca, portas de térreo → FumarNaPorta / Encostado / Carteiro / RodaConversa (aglomerados de 2–5 m, como no GTA),
    ///   carros estacionados → CarroQuebrado / PortaMalas (POP-09, sorteados 2,5 % / 5 % quando o carro chega perto).
    /// • A cada 1 s avalia os pontos a até 75 m da câmera (anel POP-12): horário (StartEnd), lotação (MaxInRange), intervalo,
    ///   Prob, bloqueios de modelo e grupo específico.
    /// • Orçamento separado (POP-08): no bairro, os parados (cenário + agenda ocupada) não passam de
    ///   moradores-na-rua × (#Scenario/#Peds) × <see cref="fatorOrcamento"/> — ~metade da gente visível fica parada.
    /// • WillAttractPeds: chama quem passa a até <see cref="raioAtracao"/> m; senão "nasce" no ponto (só se o ponto está fora da vista):
    ///   um morador recolhido do bairro ou um livre escondido a mais de 40 m.
    /// </summary>
    public class GerenteCenarios : MonoBehaviour
    {
        public float intervalo = 1f;
        public float raioAvaliar = 75f;           // POP-12: anel externo
        public float raioAtracao = 15f;
        [Range(0f, 1f)] public float fatorOrcamento = 0.6f;
        public bool gerarPontos = true;
        public static int Ocupantes, Pontos;      // para teste

        readonly System.Random rnd = new System.Random(777);
        float proximo;
        Transform raizPontos;
        readonly List<AgendaNpc> cand = new List<AgendaNpc>();

        System.Collections.IEnumerator Start()
        {
            float t = 0f;
            while ((LugaresCidade.Instancia == null || !LugaresCidade.Instancia.Pronto) && t < 90f) { t += Time.deltaTime; yield return null; }
            yield return null;
            if (gerarPontos)
            {
                Gerar();
                // 06/11/2026 (agente QQ, streaming): cenários de veículo dos carros parados que chegam/saem com as cenas de setor
                TrafegoCidade.CarrosProntos += CenariosDaCena;
                Mundo.StreamingSetores.CenaMudou += SaiuCena;
            }
        }

        void OnDestroy() { TrafegoCidade.CarrosProntos -= CenariosDaCena; Mundo.StreamingSetores.CenaMudou -= SaiuCena; }

        void CenariosDaCena(UnityEngine.SceneManagement.Scene s)
        {
            if (this == null || raizPontos == null) return;
            foreach (var c in TrafegoCidade.CarrosParadosDe(s)) if (c != null && c.gameObject.activeInHierarchy) PontosDoCarro(c);
            Pontos = PontoCenarioPop.todos.Count;
        }

        void SaiuCena(string endereco, bool entrou)
        {
            if (entrou || this == null) return;
            for (int i = PontoCenarioPop.todos.Count - 1; i >= 0; i--)
            {
                var pc = PontoCenarioPop.todos[i];
                if (pc != null && pc.carro != null && pc.carro.gameObject.scene.name == endereco) Destroy(pc.gameObject);
            }
        }

        void PontosDoCarro(Transform c)
        {
            var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var longo = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
            if (Vector3.Dot(c.forward, longo) < 0f) longo = -longo;
            float meio = Mathf.Max(b.extents.x, b.extents.z);
            var chao = new Vector3(b.center.x, b.min.y, b.center.z);
            Novo("CarroQuebrado", chao + longo * (meio + 0.6f), -longo).carro = c;
            Novo("PortaMalas", chao - longo * (meio + 0.6f), longo).carro = c;
        }

        // ------------------------------------------------------------ POP-07: pontos gerados
        void Gerar()
        {
            raizPontos = new GameObject("PontosCenario_GTA4").transform;
            int n = 0, portas = 0;
            var rodas = new List<Vector3>();
            foreach (var l in LugaresCidade.Instancia.lugares)
            {
                string tipo = null;
                switch (l.tipo)
                {
                    case LugaresCidade.Tipo.Banco: tipo = "SentarBanco"; break;
                    case LugaresCidade.Tipo.Vitrine: tipo = "Vitrine"; break;
                    case LugaresCidade.Tipo.Barraca: tipo = "Banca"; break;
                    case LugaresCidade.Tipo.Porta:
                        // portas: 40 % roda de conversa / 20 % encostado / 20 % fumando / 1 em 60 m carteiro (proporção do POP-07)
                        portas++;
                        int k = portas % 10;
                        tipo = k < 4 ? "RodaConversa" : k < 6 ? "Encostado" : k < 8 ? "FumarNaPorta" : k == 8 ? "Carteiro" : null;
                        if (tipo == "RodaConversa")
                        {
                            bool perto = false; foreach (var r in rodas) if ((r - l.chegada).sqrMagnitude < 20f * 20f) { perto = true; break; }
                            if (perto) tipo = "Encostado"; else rodas.Add(l.chegada);
                        }
                        break;
                }
                if (tipo == null || ExistePerto(l.chegada, tipo, 1f)) continue;
                var olhar = l.tipo == LugaresCidade.Tipo.Porta ? -l.olhar : l.olhar;                 // na porta, de costas para ela (olha a rua)
                if (olhar.sqrMagnitude < 1e-4f) olhar = Vector3.forward;
                var pos = l.chegada;
                if (tipo == "RodaConversa") pos = l.chegada + olhar.normalized * 1.8f;
                var pc = Novo(tipo, pos, olhar);
                if (l.tipo != LugaresCidade.Tipo.Porta) pc.lugar = l;                                  // reserva junto com a agenda
                if (l.tipo == LugaresCidade.Tipo.Banco) pc.assento = new Vector3(l.pos.x, l.chegada.y, l.pos.z);   // chega pela frente e desliza
                n++;
            }
            // POP-09: carros estacionados (PovoarCidade/ModelosCenario) ganham os 2 cenários de veículo
            int nc = 0;
            foreach (var nome in new[] { "PovoamentoCidade", "ModelosCenario" })
            {
                var raiz = GameObject.Find(nome); if (raiz == null) continue;
                foreach (Transform c in raiz.GetComponentsInChildren<Transform>(false))
                {
                    if (c == null || !c.name.StartsWith("carro_") || (c.parent != null && c.parent.name.StartsWith("carro_"))) continue;
                    var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    var longo = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
                    if (Vector3.Dot(c.forward, longo) < 0f) longo = -longo;
                    float meio = Mathf.Max(b.extents.x, b.extents.z);
                    var chao = new Vector3(b.center.x, b.min.y, b.center.z);
                    Novo("CarroQuebrado", chao + longo * (meio + 0.6f), -longo).carro = c;      // na frente, olhando o capô
                    Novo("PortaMalas", chao - longo * (meio + 0.6f), longo).carro = c;          // atrás, olhando o porta-malas
                    nc++;
                }
            }
            Pontos = PontoCenarioPop.todos.Count;
            Debug.Log($"[GTA4/Cenários] {n} pontos gerados dos lugares, {nc} carros com cenário de veículo, {Pontos} pontos no total");
        }

        PontoCenarioPop Novo(string tipo, Vector3 pos, Vector3 olhar)
        {
            var go = new GameObject("Cenario_" + tipo);
            go.transform.SetParent(raizPontos, false);
            olhar.y = 0f;
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(olhar.sqrMagnitude > 1e-4f ? olhar.normalized : Vector3.forward, Vector3.up));
            var pc = go.AddComponent<PontoCenarioPop>(); pc.tipo = tipo;
            var t = pc.Tipo; if (t != null && t.tarefa == TarefaCenario.Grupo) pc.capacidade = t.tamanhoGrupo.y;
            return pc;
        }

        static bool ExistePerto(Vector3 p, string tipo, float r)
        {
            foreach (var pc in PontoCenarioPop.todos) if (pc != null && pc.tipo == tipo && (pc.transform.position - p).sqrMagnitude < r * r) return true;
            return false;
        }

        // ------------------------------------------------------------ avaliação
        void Update()
        {
            if (Time.time < proximo) return;
            proximo = Time.time + intervalo;
            var dir = DiretorPopulacao.Instancia; if (dir == null || !ControleMorador.GruposFormados) return;
            Ocupantes = OcupanteCenario.todos.Count;
            var olho = VistaCamera.Olho; float h = CicloDiaNoite.Hora;
            var todos = ControleMorador.Todos();

            // POP-08: orçamento por bairro
            var naRua = new int[6]; var parados = new int[6];
            foreach (var ag in todos)
            {
                if (ag.GetComponent<ControleMorador.Recolhido>() != null || ag.Escondido) continue;
                int b = (int)ZonasCidade.BairroEm(ag.transform.position);
                naRua[b]++;
                if ((ag.enabled && ag.Ocupada) || ag.GetComponent<OcupanteCenario>() != null) parados[b]++;
            }

            int criados = 0;
            foreach (var pc in PontoCenarioPop.todos)
            {
                if (criados >= 2) break;                                     // no máx. 2 por segundo (nada de pico no quadro)
                if (pc == null) continue;
                if (pc.carro != null && !pc.carro.gameObject.activeInHierarchy) continue;   // vaga vazia agora (TRA-07)
                var pos = pc.transform.position;
                float d2 = (pos - olho).sqrMagnitude;
                if (d2 > raioAvaliar * raioAvaliar) { pc.avaliadoPerto = false; continue; }
                var t = pc.Tipo; if (t == null || !pc.NaHora(h) || !pc.Livre || Time.time < pc.proximoSpawn) continue;
                int bairro = (int)ZonasCidade.BairroEm(pos);
                int teto = Mathf.RoundToInt(naRua[bairro] * dir.FracaoCenario((BairroPop)bairro) * fatorOrcamento);
                if (parados[bairro] >= teto) continue;
                // POP-09: cenário de veículo é sorteado uma vez por aproximação do carro (não a cada segundo)
                bool deVeiculo = t.nome == "CarroQuebrado" || t.nome == "PortaMalas";
                if (deVeiculo) { if (pc.avaliadoPerto) continue; pc.avaliadoPerto = true; }
                if (ContarNoRaio(t.nome, pos, t.raio) >= t.maxNoRaio) continue;
                if (rnd.NextDouble() >= t.prob) { pc.proximoSpawn = Time.time + 5f; continue; }
                int quantos = t.tarefa == TarefaCenario.Grupo ? rnd.Next(t.tamanhoGrupo.x, t.tamanhoGrupo.y + 1) : 1;
                int feitos = Ocupar(pc, t, quantos, (BairroPop)bairro, todos);
                if (feitos > 0) { criados++; parados[bairro] += feitos; pc.proximoSpawn = Time.time + Mathf.Max(3f, t.intervaloSpawn); }
                else pc.proximoSpawn = Time.time + 4f;
            }
        }

        static int ContarNoRaio(string tipo, Vector3 p, float r)
        {
            int n = 0;
            foreach (var o in OcupanteCenario.todos) if (o != null && o.tipo != null && o.tipo.nome == tipo && (o.alvo - p).sqrMagnitude < r * r) n++;
            return n;
        }

        bool Serve(AgendaNpc ag, TipoCenario t)
        {
            if (GruposGente.Bloqueado(ag, t.bloqueios)) return false;
            if (t.soUmTipo && GruposGente.Tipo(ag) != t.tipo) return false;
            return true;
        }

        /// <summary>Põe até <paramref name="quantos"/> moradores no ponto. Devolve quantos vieram.</summary>
        int Ocupar(PontoCenarioPop pc, TipoCenario t, int quantos, BairroPop bairro, List<AgendaNpc> todos)
        {
            var pos = pc.transform.position; var frente = pc.transform.forward;
            bool pontoEscondido = VistaCamera.Escondido(pos, 25f);
            var sp = DiretorPopulacao.Instancia.spawn;
            cand.Clear();
            // 1) quem passa perto (WillAttractPeds) — também completa uma roda
            if (t.atrai || t.tarefa == TarefaCenario.Grupo)
                foreach (var ag in todos)
                    if (ControleMorador.Livre(ag) && Serve(ag, t) && (ag.transform.position - pos).sqrMagnitude < raioAtracao * raioAtracao) cand.Add(ag);
            cand.Sort((a, b) => (a.transform.position - pos).sqrMagnitude.CompareTo((b.transform.position - pos).sqrMagnitude));
            var andando = new HashSet<AgendaNpc>(cand);
            // 2) nascer no ponto (fora da vista): recolhido do bairro, ou livre escondido a mais de 40 m
            if (cand.Count < quantos && pontoEscondido)
            {
                foreach (var ag in todos)
                {
                    if (cand.Count >= quantos * 2) break;
                    if (andando.Contains(ag) || !Serve(ag, t) || ZonasCidade.BairroEm(ag.transform.position) != bairro) continue;
                    bool rec = ag.GetComponent<ControleMorador.Recolhido>() != null;
                    if (rec || (ControleMorador.Livre(ag) && VistaCamera.Escondido(ag.transform.position, sp.anelMin))) cand.Add(ag);
                }
            }
            if (t.tarefa != TarefaCenario.Grupo && cand.Count == 0) return 0;
            if (t.tarefa == TarefaCenario.Grupo && cand.Count < Mathf.Max(2, t.tamanhoGrupo.x)) return 0;     // roda de 1 não é roda
            int n = Mathf.Min(quantos, cand.Count);
            List<OcupanteCenario> grupo = t.tarefa == TarefaCenario.Grupo ? new List<OcupanteCenario>() : null;
            for (int i = 0; i < n; i++)
            {
                var ag = cand[i];
                Vector3 alvo = pos; float yaw = Tri.YawDe(frente);
                if (grupo != null)
                {
                    // roda: em círculo de raio ~0,6–0,9 m em volta do ponto, todos olhando o centro (pesquisa: 1,2–1,6 m entre pessoas)
                    float raio = n <= 2 ? 0.55f : n == 3 ? 0.7f : 0.85f;
                    float ang = i * Mathf.PI * 2f / n + (float)rnd.NextDouble() * 0.2f;
                    alvo = pos + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * raio;
                    var paraCentro = pos - alvo; yaw = Tri.YawDe(paraCentro);
                }
                bool rec = ag.GetComponent<ControleMorador.Recolhido>() != null;
                if (rec) ControleMorador.Soltar(ag, alvo);
                var oc = ag.gameObject.AddComponent<OcupanteCenario>();
                oc.grupo = grupo; oc.centroGrupo = pos;
                grupo?.Add(oc);
                oc.Iniciar(ag, pc, t, alvo, yaw, andando.Contains(ag));
            }
            return n;
        }
    }
}

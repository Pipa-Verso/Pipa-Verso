using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Motor da campanha. Capítulos e missões ficam em dados (Resources/Historia/capitulos/*.json), não no código:
    /// cada missão é uma lista de passos executados em ordem. Passos de topo concluídos viram checkpoint no save
    /// (sair do jogo retoma do passo em andamento).
    ///
    /// Tipos de passo:
    ///  falar     {falas:[[quem,texto],…]}                        — diálogo (balão em cima de quem fala)
    ///  objetivo  {texto}                                           — texto do objetivo na HUD
    ///  ir        {ponto, raio?, objetivo?, gps?}                    — chegar ao ponto (GPS liga por padrão)
    ///  interagir {ponto, rotulo, raio?, objetivo?}                  — apertar E no ponto
    ///  escolha   {quem, pergunta, opcoes:[{texto, chave?, valor?, passos?}]} — 2 a 5 respostas
    ///  se        {chave, valor, entao:[…], senao:[…]}              — ramo pela escolha gravada
    ///  gravar    {chave, valor}                                    — marca uma escolha/estado
    ///  esperar   {segundos}
    ///  recompensa{id, coins?, rubis?}                              — uma única vez por id (Carteira)
    ///  pipinha   {cor}                                             — troféu narrativo
    ///  nivel     {n}                                               — progressão narrativa (Bíblia P1 §11)
    ///  evento    {nome, …}                                         — jogabilidade própria registrada em C#
    /// Textos aceitam {apelido}, {nome}, {equipe}, {pipa}.
    /// </summary>
    public class MotorHistoria : MonoBehaviour
    {
        // ------------------------------------------------------------------ ligações (Jogo preenche)
        public HudUI hud;
        public Dialogo dialogo;
        public GpsMapa gps;
        public Entrada entrada;
        public EstadoDemo estado;
        public Func<Vector3> posJogador;
        /// <summary>Resolve um nome de ponto (Resources/Historia/pontos.json) ou [x,y,z] em posição do mundo.</summary>
        public Func<JToken, Vector3?> resolverPonto;
        /// <summary>Jogabilidade própria (perseguição do mandado, montar a pipa…): recebe o passo e chama concluir.</summary>
        public readonly Dictionary<string, Action<JObject, Action>> eventos = new Dictionary<string, Action<JObject, Action>>();

        /// <summary>Há missão da campanha em andamento (lutas e brigas de NPC ficam bloqueadas — decisão 15/10).</summary>
        public static bool EmMissao => emMissao || EmCena;
        static bool emMissao;
        /// <summary>Cena da campanha fora do motor (Prólogo): também bloqueia brigas.</summary>
        public static bool EmCena;

        public event Action<string> AoConcluirMissao;
        public event Action<string> AoConcluirCapitulo;

        // ------------------------------------------------------------------ dados
        readonly List<JObject> capitulos = new List<JObject>();
        JObject capAtual, missaoAtual;
        /// <summary>Pilha de listas de passos em execução (topo = ramo atual).</summary>
        readonly List<(JArray lista, int i)> pilha = new List<(JArray, int)>();
        Action passoAtivo;          // Update do passo que espera algo (ir, esperar)
        Interativo interativo;
        EscolhaUI escolhaUI;
        float relogio;

        public bool Carregado => capitulos.Count > 0;

        /// <summary>Lê todos os capítulos, em ordem de "ordem".</summary>
        public void CarregarCapitulos()
        {
            capitulos.Clear();
            foreach (var t in Resources.LoadAll<TextAsset>("Historia/capitulos"))
            {
                try { capitulos.Add(JObject.Parse(t.text)); }
                catch (Exception e) { Debug.LogError($"[Historia] capítulo {t.name} inválido: {e.Message}"); }
            }
            capitulos.Sort((a, b) => ((int?)a["ordem"] ?? 0).CompareTo((int?)b["ordem"] ?? 0));
            GarantirEscolhaUI();
        }

        /// <summary>Substitui os capítulos por um JSON avulso (testes do motor sem mexer no conteúdo do jogo).</summary>
        public void CarregarDeTexto(params string[] jsons)
        {
            capitulos.Clear();
            foreach (var j in jsons) capitulos.Add(JObject.Parse(j));
            capitulos.Sort((a, b) => ((int?)a["ordem"] ?? 0).CompareTo((int?)b["ordem"] ?? 0));
            GarantirEscolhaUI();
        }

        void GarantirEscolhaUI()
        {
            if (escolhaUI == null && hud != null)
            {
                escolhaUI = gameObject.AddComponent<EscolhaUI>();
                escolhaUI.Configurar(hud.canvas, entrada);
            }
        }

        // ------------------------------------------------------------------ fluxo
        /// <summary>Retoma a missão salva ou começa a próxima disponível.</summary>
        public void Continuar()
        {
            var c = estado.campanha;
            if (!string.IsNullOrEmpty(c.missao) && AcharMissao(c.capitulo, c.missao, out var cap, out var mis))
            {
                Comecar(cap, mis, c.passo);
                return;
            }
            var prox = ProximaMissao(out var capP);
            if (prox != null) Comecar(capP, prox, 0);
        }

        /// <summary>Próxima missão ainda não concluída, seguindo a ordem dos capítulos.</summary>
        public JObject ProximaMissao(out JObject cap)
        {
            var c = estado.campanha;
            foreach (var k in capitulos)
            {
                if (c.capitulosConcluidos.Contains((string)k["id"])) continue;
                foreach (JObject m in (JArray)k["missoes"])
                    if (!c.Concluiu((string)m["id"])) { cap = k; return m; }
            }
            cap = null;
            return null;
        }

        bool AcharMissao(string capId, string misId, out JObject cap, out JObject mis)
        {
            cap = capitulos.Find(k => (string)k["id"] == capId);
            mis = null;
            if (cap == null) return false;
            foreach (JObject m in (JArray)cap["missoes"]) if ((string)m["id"] == misId) { mis = m; return true; }
            return false;
        }

        void Comecar(JObject cap, JObject mis, int passoInicial)
        {
            capAtual = cap; missaoAtual = mis;
            var c = estado.campanha;
            c.capitulo = (string)cap["id"];
            c.missao = (string)mis["id"];
            c.passo = passoInicial;
            estado.Salvar();
            emMissao = true;
            pilha.Clear();
            pilha.Add(((JArray)mis["passos"], passoInicial));
            hud?.Toast($"{(string)cap["titulo"]} · {(string)mis["titulo"]}", "neutro", 3f);
            Debug.Log($"[Historia] começa {c.capitulo}/{c.missao} no passo {passoInicial}");
            Executar();
        }

        /// <summary>Executa o passo do topo da pilha (ou fecha listas terminadas).</summary>
        void Executar()
        {
            while (pilha.Count > 0)
            {
                var (lista, i) = pilha[pilha.Count - 1];
                if (i < lista.Count) { RodarPasso((JObject)lista[i]); return; }
                pilha.RemoveAt(pilha.Count - 1);
                if (pilha.Count > 0) Avancar(false);
            }
            ConcluirMissao();
        }

        /// <summary>O passo atual terminou: vai ao próximo. Passo de topo vira checkpoint.</summary>
        void Avancar(bool executar = true)
        {
            passoAtivo = null;
            if (interativo != null) { Destroy(interativo.gameObject); interativo = null; }
            var (lista, i) = pilha[pilha.Count - 1];
            pilha[pilha.Count - 1] = (lista, i + 1);
            if (pilha.Count == 1) { estado.campanha.passo = i + 1; estado.Salvar(); }
            if (executar) Executar();
        }

        void ConcluirMissao()
        {
            var c = estado.campanha;
            string mid = c.missao;
            if (!c.missoesConcluidas.Contains(mid)) c.missoesConcluidas.Add(mid);
            c.missao = ""; c.passo = 0;
            bool fimCap = true;
            foreach (JObject m in (JArray)capAtual["missoes"]) if (!c.Concluiu((string)m["id"])) { fimCap = false; break; }
            if (fimCap)
            {
                string capId = (string)capAtual["id"];
                if (!c.capitulosConcluidos.Contains(capId)) c.capitulosConcluidos.Add(capId);
                c.nivelNarrativo = Mathf.Max(c.nivelNarrativo, (int?)capAtual["nivelAoConcluir"] ?? 0);
            }
            estado.Salvar();
            emMissao = false;
            hud?.Objetivo("");
            gps?.Limpar();
            Debug.Log($"[Historia] missão {mid} concluída{(fimCap ? " — fim do capítulo " + capAtual["id"] : "")}");
            AoConcluirMissao?.Invoke(mid);
            if (fimCap) AoConcluirCapitulo?.Invoke((string)capAtual["id"]);
            // a próxima missão do mesmo capítulo segue direto, salvo se ela pedir um ponto de início
            var prox = ProximaMissao(out var cap);
            if (prox != null && cap == capAtual && prox["inicio"] == null) Comecar(cap, prox, 0);
        }

        // ------------------------------------------------------------------ passos
        void RodarPasso(JObject p)
        {
            string tipo = (string)p["tipo"];
            switch (tipo)
            {
                case "falar":
                {
                    var falas = new List<Dialogo.Fala>();
                    foreach (JArray f in (JArray)p["falas"]) falas.Add(Dialogo.F(Texto((string)f[0]), Texto((string)f[1])));
                    dialogo.Falar(() => Avancar(), falas.ToArray());
                    break;
                }
                case "objetivo":
                    hud?.Objetivo(Texto((string)p["texto"]));
                    Avancar();
                    break;
                case "ir":
                {
                    var alvo = resolverPonto(p["ponto"]);
                    if (alvo == null) { Debug.LogError($"[Historia] ponto desconhecido: {p["ponto"]}"); Avancar(); return; }
                    float raio = (float?)p["raio"] ?? 4f;
                    if (p["objetivo"] != null) hud?.Objetivo(Texto((string)p["objetivo"]));
                    if ((bool?)p["gps"] ?? true) { gps.waypoints.Clear(); gps.AlternarMundo(alvo.Value.x, alvo.Value.z); }
                    Vector3 a = alvo.Value;
                    passoAtivo = () =>
                    {
                        var j = posJogador();
                        if (new Vector2(j.x - a.x, j.z - a.z).magnitude <= raio) { gps.Limpar(); Avancar(); }
                    };
                    break;
                }
                case "interagir":
                {
                    var alvo = resolverPonto(p["ponto"]);
                    if (alvo == null) { Debug.LogError($"[Historia] ponto desconhecido: {p["ponto"]}"); Avancar(); return; }
                    if (p["objetivo"] != null) hud?.Objetivo(Texto((string)p["objetivo"]));
                    interativo = Interativos.Criar("historia", alvo.Value, Texto((string)p["rotulo"] ?? "interagir"), (float?)p["raio"] ?? 2.6f, () => Avancar());
                    break;
                }
                case "escolha":
                {
                    var ops = (JArray)p["opcoes"];
                    var textos = new string[ops.Count];
                    for (int k = 0; k < ops.Count; k++) textos[k] = Texto((string)ops[k]["texto"]);
                    escolhaUI.Perguntar(Texto((string)p["quem"] ?? ""), Texto((string)p["pergunta"] ?? ""), textos, k =>
                    {
                        var o = (JObject)ops[k];
                        if (o["chave"] != null) estado.campanha.Gravar((string)o["chave"], (string)o["valor"] ?? k.ToString());
                        else if (p["chave"] != null) estado.campanha.Gravar((string)p["chave"], (string)o["valor"] ?? k.ToString());
                        estado.Salvar();
                        if (o["passos"] is JArray ramo && ramo.Count > 0) Ramo(ramo);
                        else Avancar();
                    });
                    break;
                }
                case "se":
                {
                    bool ok = estado.campanha.Escolha((string)p["chave"]) == (string)p["valor"];
                    var ramo = (ok ? p["entao"] : p["senao"]) as JArray;
                    if (ramo != null && ramo.Count > 0) Ramo(ramo); else Avancar();
                    break;
                }
                case "gravar":
                    estado.campanha.Gravar((string)p["chave"], Texto((string)p["valor"]));
                    estado.Salvar();
                    Avancar();
                    break;
                case "esperar":
                {
                    relogio = (float?)p["segundos"] ?? 1f;
                    passoAtivo = () => { relogio -= Time.deltaTime; if (relogio <= 0f) Avancar(); };
                    break;
                }
                case "recompensa":
                {
                    int coins = (int?)p["coins"] ?? 0, rubis = (int?)p["rubis"] ?? 0;
                    if (Carteira.Aplicar(estado, "historia:" + (string)p["id"], coins, rubis))
                        hud?.Toast((coins != 0 ? $"+{coins} Reelo Coins " : "") + (rubis != 0 ? $"+{rubis} Reelo Rubi" : ""), "bom", 2.5f);
                    Avancar();
                    break;
                }
                case "pipinha":
                {
                    string cor = (string)p["cor"];
                    if (!estado.campanha.pipinhas.Contains(cor)) estado.campanha.pipinhas.Add(cor);
                    estado.Salvar();
                    hud?.Toast($"Pipinha {cor}!", "bom", 3f);
                    Avancar();
                    break;
                }
                case "nivel":
                    estado.campanha.nivelNarrativo = Mathf.Max(estado.campanha.nivelNarrativo, (int)p["n"]);
                    estado.Salvar();
                    Avancar();
                    break;
                case "evento":
                {
                    string nome = (string)p["nome"];
                    if (eventos.TryGetValue(nome, out var ev)) ev(p, () => Avancar());
                    else { Debug.LogError($"[Historia] evento sem implementação: {nome}"); Avancar(); }
                    break;
                }
                default:
                    Debug.LogError($"[Historia] tipo de passo desconhecido: {tipo}");
                    Avancar();
                    break;
            }
        }

        void Ramo(JArray passos)
        {
            pilha.Add((passos, 0));
            Executar();
        }

        void Update()
        {
            passoAtivo?.Invoke();
        }

        /// <summary>Troca as marcas do texto pelos dados do jogador.</summary>
        public string Texto(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var c = estado.campanha;
            return s.Replace("{apelido}", string.IsNullOrEmpty(estado.apelido) ? estado.nome : estado.apelido)
                    .Replace("{nome}", estado.nome)
                    .Replace("{equipe}", string.IsNullOrEmpty(c.equipeNome) ? "Nossa Equipe" : c.equipeNome)
                    .Replace("{pipa}", c.primeiraPipa);
        }
    }
}

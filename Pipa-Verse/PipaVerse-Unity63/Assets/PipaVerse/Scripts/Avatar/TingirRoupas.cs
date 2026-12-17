using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Acabamento dos avatares Genies: tecido de verdade nas roupas e pele/cabelo
    /// sem brilho de plástico (26/09/2026: o Eduardo achou os moradores
    /// "bonequinhos, plastificados", com roupas que não pareciam tecido).
    ///
    /// Cada peça de roupa é um material URP/Lit próprio. A textura se chama
    /// "&lt;id&gt;.&lt;categoria&gt;-&lt;nº&gt;-&lt;nome&gt;...", o que diz a categoria e dá pistas do
    /// tecido. Para cada peça:
    ///  • cor (opcional) da imagem de referência, mantendo o claro/escuro da textura;
    ///  • trama do tecido (malha, moletom, tricô, jeans, sarja, lona, lã, couro)
    ///    na cor e no relevo (normal map), na escala real da peça (medida na malha);
    ///  • acabamento fosco (sem mapa metálico, lisura baixa por tecido);
    ///  • textura em 1024 (a Genies manda 512 no LOD baixo, o que borrava tudo).
    /// O cálculo dos pixels roda em outra thread; as texturas ficam comprimidas (DXT).
    ///
    /// Especificação: "chave=#hex", "chave=#hex!" (mantém brancos: sola, cadarço),
    /// "chave=#hex@tecido" ou "chave=@tecido". Chaves: categoria exata ("shirt",
    /// "jacket") ou grupo "top", "baixo", "pe", "cabeca", "oculos".
    /// </summary>
    public class TingirRoupas : MonoBehaviour
    {
        class Tinta { public string chave; public Color cor, corBranco; public bool temCor, manterBrancos, temCorBranco; public string tecido; }

        static readonly Dictionary<string, string[]> Grupos = new Dictionary<string, string[]>
        {
            { "top", new[] { "short", "polo", "shirt", "hoodie", "jacket", "sweater", "dress", "underwearTop", "tops", "top" } },
            { "baixo", new[] { "pants", "shorts", "skirt", "bottoms", "underwearBottom" } },
            { "pe", new[] { "shoes", "shoe", "boots" } },
            { "cabeca", new[] { "hat", "cap" } },
            { "oculos", new[] { "glasses" } },
        };

        // lisura (smoothness) de cada tecido: tudo fosco, couro um pouco mais
        static readonly Dictionary<string, float> Lisura = new Dictionary<string, float>
        {
            { "malha", 0.12f }, { "moletom", 0.07f }, { "trico", 0.05f }, { "jeans", 0.14f },
            { "sarja", 0.13f }, { "lona", 0.12f }, { "la", 0.06f }, { "couro", 0.34f }, { "xadrez", 0.1f },
        };

        /// <summary>
        /// Lado (px) das texturas tingidas e das criadas aqui. 07/11/2026 (agente QQ, b12; APROVADO pelo Eduardo): no perfil mínimo
        /// (<see cref="PipaVerse.Mundo.OrcamentoVideo.Minimo"/>: placa ≤ 512 MB ou RAM ≤ 4 GB) sai em 512 — com mip e comprimida
        /// como sempre; nos outros perfis continua 1024. O perfil é decidido na partida e não muda durante o jogo.
        /// </summary>
        static int Lado => PipaVerse.Mundo.OrcamentoVideo.Minimo && !Forcar1024 ? LADO_MINIMO : LADO_NORMAL;
        /// <summary>10/11/2026 (agente QQ): <c>-tingir-1024</c> na linha de comando = 1024 também no mínimo (foto ANTES, mesma build e câmera).</summary>
        static bool Forcar1024 => forcar1024 ??= System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tingir-1024") >= 0;
        static bool? forcar1024;
        const int LADO_NORMAL = 1024, LADO_MINIMO = 512;
        const float BrilhoPele = 0.45f, BrilhoCabelo = 0.55f;

        // 05/11/2026 (agente T, RAM dos avatares): doJogador = já foi aplicada no avatar do jogador (nunca é solta por ociosidade);
        // ociosoDesde = desde quando nenhum avatar perto a usa (-1 = em uso), ver LimparOciosas.
        class Resultado { public Texture2D albedo, normal; public bool pronto, falhou, doJogador; public float ociosoDesde = -1f; }
        static readonly Dictionary<string, Resultado> cache = new Dictionary<string, Resultado>();
        static readonly Dictionary<string, Texture2D> cacheFosco = new Dictionary<string, Texture2D>();
        // 04/11/2026 (agente F, memória): o relevo (normal map) da peça não depende da COR — só da normal original, do recorte
        // (alfa) da textura, do tecido e da escala. Antes cada cor da mesma peça fazia outra normal de 1024 px idêntica.
        static readonly Dictionary<string, Texture2D> cacheNormal = new Dictionary<string, Texture2D>();
        static readonly Dictionary<Mesh, float[]> cacheEscala = new Dictionary<Mesh, float[]>();
        static readonly HashSet<Texture> feitas = new HashSet<Texture>();
        static Texture2D pretoLiso;

        class Peca { public Material mat, orig; public Texture albedo0, normal0; public string feita, fazendo; public float mpp; }

        /// <summary>Tela de criação/barbearia aberta: o avatar do jogador fica com os materiais originais da Genies.</summary>
        public static bool CriacaoAberta;
        /// <summary>Este é o avatar do jogador (suspende com a tela de criação).</summary>
        public bool doJogador;

        readonly List<Tinta> tintas = new List<Tinta>();
        readonly Dictionary<Material, Peca> pecas = new Dictionary<Material, Peca>();
        readonly Dictionary<Material, Material> foscos = new Dictionary<Material, Material>(); // nosso → original
        float proxima;

        // 05/11/2026 (agente T, RAM dos avatares): medido na build (relatório D, t=256 s na cidade) o cache segurava 138 tingidas +
        // 49 normais de 1024 px (~268 MB) — de TODOS os NPCs que já passaram perto, mesmo os que ficaram para trás. O acabamento só
        // fica ligado até 35 m e na tela (LodPersonagens); longe, o NPC volta ao material original e a tingida fica parada na RAM.
        // Agora a tingida que nenhum avatar a até RaioManter usa há OciosoAntesDeSoltar segundos é destruída (refeita sem travar,
        // pelo mesmo caminho da 1ª vez, se alguém com aquela peça e cor voltar a chegar perto). As do jogador nunca saem.
        const float IntervaloLimpeza = 5f;
        // 06/11/2026 (agente RR, recado do QQ: cache em ~263 MB com orçamento de 48 MB no PC fraco): o orçamento não segurava porque só
        // podia soltar tingida parada há 60 s E sem nenhum avatar a até 70 m — na cidade cheia quase tudo fica a 70 m de alguém, então
        // as candidatas eram poucas e saíam 16 por passada. Na máquina fraca: mantém só o que está no alcance do acabamento (35 m,
        // LodPersonagens), parada há 15 s já pode sair, até 48 por passada, e as normais órfãs (de tingidas que já saíram) também saem.
        static bool Fraca => orcamentoBytes >= 0 && orcamentoBytes <= OrcamentoFracaMb * 1024L * 1024L;
        static float OciosoAntesDeSoltar => Fraca ? 15f : 60f;
        static float RaioManter => Fraca ? 35f : 70f;
        static int MaxPorPassada => Fraca ? 48 : 16;
        // 05/11/2026 (agente U, RAM pico da Alta 4025 → 4232 MB): soltar TODA tingida parada há 60 s fazia cada NPC reencontrado no
        // percurso (ida e volta pelos bairros) ser tingido de novo — e cada refação aloca ~20 MB de vetores de 4 MB (leitura, saída,
        // altura) + textura temporária de 5 MB. Medido nas builds 05/11b x 05/11c (mesmo percurso): heap gerenciado no fim da 2ª volta
        // 278 → 454 MB (usado 88 x 77: é heap que cresceu com a rotatividade, não dado vivo), "GC MB" por trecho ~250 → ~320-380,
        // residente +338 MB — enquanto as texturas caíam só 284 MB (na placa de vídeo, que nem entra na RAM do processo numa placa
        // dedicada). Agora as paradas só saem quando o total das tingidas passa do orçamento, as mais antigas primeiro: com DXT1
        // as ~190 tingidas+normais de um percurso inteiro cabem em ~130 MB (eram ~270 MB em DXT5), então na Alta quase nada é refeito.
        const long OrcamentoAltaMb = 128, OrcamentoFracaMb = 48;
        static long orcamentoBytes = -1;   // decidido na 1ª limpeza (MaquinaFraca lê a linha de comando: não a cada 5 s)
        static readonly HashSet<Texture> vivasTmp = new HashSet<Texture>();
        static readonly List<KeyValuePair<string, Resultado>> candidatasTmp = new List<KeyValuePair<string, Resultado>>();
        /// <summary>Bytes das tingidas vivas na última limpeza (diagnóstico: [Memoria]).</summary>
        public static long BytesVivos { get; private set; }
        static float proximaLimpeza;
        static readonly HashSet<TingirRoupas> todas = new HashSet<TingirRoupas>();
        /// <summary>Resultados (tingidas) aplicados neste avatar — ficam na lista mesmo com o acabamento desligado pela distância.</summary>
        readonly HashSet<Resultado> usadas = new HashSet<Resultado>();
        static readonly HashSet<Resultado> mantidas = new HashSet<Resultado>();
        static readonly HashSet<Texture> texEmUso = new HashSet<Texture>();
        static readonly List<SkinnedMeshRenderer> rendsTmp = new List<SkinnedMeshRenderer>();
        static readonly List<Material> matsTmp = new List<Material>();
        static readonly List<string> soltarTmp = new List<string>();
        static readonly int IdBaseMap = Shader.PropertyToID("_BaseMap"), IdBumpMap = Shader.PropertyToID("_BumpMap");
        /// <summary>Tingidas soltas por ociosidade desde o começo (diagnóstico: [Memoria]).</summary>
        public static int SoltasPorOciosidade { get; private set; }

        void Awake() => todas.Add(this);
        void OnDestroy() => todas.Remove(this);

        public void Configurar(IEnumerable<string> specs)
        {
            tintas.Clear();
            if (specs != null)
                foreach (var s in specs)
                {
                    if (string.IsNullOrEmpty(s)) continue;
                    var p = s.Split('=');
                    if (p.Length != 2) continue;
                    var v = p[1].Trim();
                    var t = new Tinta { chave = p[0].Trim() };
                    int arroba = v.IndexOf('@');
                    if (arroba >= 0) { t.tecido = v.Substring(arroba + 1).Trim().ToLowerInvariant(); v = v.Substring(0, arroba).Trim(); }
                    // "#cor!#cor2": as partes brancas (camiseta por baixo, sola) ganham a segunda cor
                    int ex = v.IndexOf('!');
                    t.manterBrancos = ex >= 0;
                    if (ex >= 0 && ex + 1 < v.Length && ColorUtility.TryParseHtmlString(v.Substring(ex + 1), out var c2)) { t.corBranco = c2; t.temCorBranco = true; }
                    var v1 = ex >= 0 ? v.Substring(0, ex) : v;
                    if (v1.Length > 0 && ColorUtility.TryParseHtmlString(v1, out var c)) { t.cor = c; t.temCor = true; }
                    tintas.Add(t);
                }
            foreach (var p in pecas.Values) p.feita = null; // refaz com as cores novas
            proxima = 0f;
        }

        /// <summary>Categoria da peça pelo nome da textura: "b22a...f2.shirt-0013-tieCropTop_..." → "shirt".</summary>
        public static string Categoria(string nomeTextura)
        {
            if (string.IsNullOrEmpty(nomeTextura)) return "";
            int i = nomeTextura.IndexOf('.');
            var r = i >= 0 ? nomeTextura.Substring(i + 1) : nomeTextura;
            int j = r.IndexOf('-');
            return j > 0 ? r.Substring(0, j) : r;
        }

        Tinta Achar(string categoria)
        {
            if (string.IsNullOrEmpty(categoria)) return null;
            foreach (var t in tintas) if (string.Equals(t.chave, categoria, System.StringComparison.OrdinalIgnoreCase)) return t;
            foreach (var t in tintas)
                if (Grupos.TryGetValue(t.chave, out var g))
                    foreach (var c in g) if (string.Equals(c, categoria, System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        /// <summary>Tecido provável pela categoria e pelo nome da peça.</summary>
        static string TecidoPadrao(string categoria, string nome)
        {
            var n = nome.ToLowerInvariant();
            bool Tem(params string[] k) { foreach (var x in k) if (n.Contains(x)) return true; return false; }
            switch (categoria)
            {
                case "glasses": case "earrings": return null; // metal e lente: sem tecido
                case "hoodie": case "sweater": return Tem("knit", "sweater", "cable", "cardigan") ? "trico" : "moletom";
                case "jacket": return Tem("leather", "biker") ? "couro" : Tem("denim", "jean") ? "jeans" : "moletom";
                case "pants": case "shorts": return Tem("denim", "jean") ? "jeans" : Tem("sweat", "jogger", "lounge") ? "moletom" : "sarja";
                case "skirt": return Tem("denim", "jean") ? "jeans" : "la";
                case "shoes": return Tem("boot", "docs", "leather", "loafer", "uggs", "suede", "dress") ? "couro" : "lona";
                case "hat": case "cap": return "sarja";
                case "shirt": case "short": case "polo": return Tem("button", "plaid", "flannel", "oxford", "polo") ? "lona" : "malha";
                default: return "malha";
            }
        }

        void OnEnable() => proxima = 0f;

        // ------------------------------------------------------------ nível por distância (26/11/2026, t01)
        // Eduardo: "NPC troca de roupa quando chego perto". O LodPersonagens DESLIGAVA este componente a mais de 35 m ou fora da tela e
        // o OnDisable devolvia os materiais originais do catálogo (sem as cores da ficha): de longe era outra pessoa. Agora ele nunca é
        // desligado pela distância; longe (Longe = true) cada peça usa uma cópia PEQUENA da mesma tingida (1/8 do lado = 1/64 dos
        // bytes, os níveis de mip da própria tingida copiados na placa) — a mesma cor e o mesmo tecido, só sem o detalhe que de longe
        // não se vê. A grande deixa de estar em uso e entra na limpeza por orçamento (LimparOciosas), como antes.
        /// <summary>Divisão do lado da cópia de longe, em potências de 2 (3 = 1/8: 1024 → 128, 512 → 64).</summary>
        const int REDUCAO_LONGE = 3;
        static readonly Dictionary<string, (Texture2D alb, Texture2D nrm)> cacheLonge = new Dictionary<string, (Texture2D, Texture2D)>();
        bool longe;

        /// <summary>Longe da câmera (além de Perto ou fora da tela, LodPersonagens): as peças usam a cópia pequena da mesma tingida.</summary>
        public bool Longe
        {
            get => longe;
            set { if (longe == value) return; longe = value; TrocarNivel(); }
        }

        void TrocarNivel()
        {
            foreach (var p in pecas.Values)
            {
                if (p.mat == null || p.feita == null) continue;
                cache.TryGetValue(p.feita, out var res);
                cacheLonge.TryGetValue(p.feita, out var lg);
                bool grandeViva = res != null && res.pronto && !res.falhou && res.albedo != null;
                if (longe)
                {
                    if (lg.alb != null) PorTexturas(p.mat, lg.alb, lg.nrm != null ? lg.nrm : grandeViva ? res.normal : null);
                }
                else if (grandeViva) PorTexturas(p.mat, res.albedo, res.normal);
                else { p.feita = null; proxima = 0f; }   // a grande saiu pela limpeza: refaz pelo caminho de sempre (a pequena fica até lá)
            }
        }

        static void PorTexturas(Material m, Texture alb, Texture nrm)
        {
            if (m == null || alb == null) return;
            m.SetTexture("_BaseMap", alb);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", alb);
            if (nrm != null && m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", nrm);
        }

        static (Texture2D alb, Texture2D nrm) Pequenas(string chave, Resultado res)
        {
            if (cacheLonge.TryGetValue(chave, out var lg) && lg.alb != null) return lg;
            lg = (Reduzir(res.albedo), Reduzir(res.normal));
            if (lg.alb != null) cacheLonge[chave] = lg;
            return lg;
        }

        /// <summary>Cópia de 1/2^REDUCAO_LONGE do lado: os níveis de mip da tingida (até o de 4 px, um bloco DXT) copiados na placa
        /// (Graphics.CopyTexture, mesmo formato). null se a placa não copia ou a textura não tem os níveis (fica a grande).</summary>
        static Texture2D Reduzir(Texture2D src)
        {
            if (src == null || src.width != src.height || (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.Basic) == 0) return null;
            int lado = src.width >> REDUCAO_LONGE, n = 0;
            for (int s = lado; s >= 4 && REDUCAO_LONGE + n < src.mipmapCount; s >>= 1) n++;
            if (n < 1) return null;
            try
            {
                var t = new Texture2D(lado, lado, src.format, n, !src.isDataSRGB)
                { name = src.name + "_longe", wrapMode = src.wrapMode, filterMode = src.filterMode, anisoLevel = 1 };
                t.Apply(false, true);   // cria na placa e solta a cópia da CPU; o conteúdo vem só da cópia abaixo
                for (int i = 0; i < n; i++) Graphics.CopyTexture(src, 0, REDUCAO_LONGE + i, t, 0, i);
                feitas.Add(t);
                return t;
            }
            catch (System.Exception e) { Debug.LogWarning("Tecido: cópia de longe falhou " + src.name + " " + e.Message); return null; }
        }

        /// <summary>
        /// Peças novas no avatar (20/10/2026, AvatarMontado.Remontado): acaba já neste quadro, senão o cabelo/roupa novo
        /// ficava até 1 s com o material de vinil e depois "piscava" para o fosco. Os foscos das peças que saíram são soltos.
        /// </summary>
        public void Refazer()
        {
            proxima = 0f;
            var vivos = new HashSet<Material>();
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m != null) vivos.Add(m);
            foreach (var m in new List<Material>(foscos.Keys)) if (m == null || !vivos.Contains(m)) { foscos.Remove(m); if (m != null) Destroy(m); }
        }

        // desligado (tela de criação aberta: a Genies muda cor e roupa ao vivo nos materiais dela): volta os originais
        void OnDisable() => Restaurar();

        void Restaurar()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                bool mudou = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    if (pecas.TryGetValue(ms[i], out var p) && p.orig != null) { ms[i] = p.orig; mudou = true; }
                    else if (foscos.TryGetValue(ms[i], out var o) && o != null) { ms[i] = o; mudou = true; }
                }
                if (mudou) r.sharedMaterials = ms;
            }
            foreach (var p in pecas.Values) { p.fazendo = null; if (p.mat != null) Destroy(p.mat); }
            foreach (var m in foscos.Keys) if (m != null) Destroy(m);
            pecas.Clear();
            foscos.Clear();
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= proximaLimpeza) { proximaLimpeza = Time.unscaledTime + IntervaloLimpeza; LimparOciosas(); }
            if (doJogador && CriacaoAberta) { if (pecas.Count > 0 || foscos.Count > 0) Restaurar(); proxima = 0f; return; }
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 1f;
            Aplicar();
        }

        void Aplicar()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                bool mudou = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i];
                    if (m == null || m.shader == null) continue;
                    var sh = m.shader.name;
                    // pele e cabelo: tira o brilho de vinil
                    if (sh.Contains("MegaSkin") || sh.Contains("MegaHair") || sh.Contains("MegaFlair"))
                    {
                        if (foscos.ContainsKey(m)) continue;
                        var nova = new Material(m) { name = m.name + "_fosco" };
                        Foscar(nova, sh.Contains("MegaSkin") ? BrilhoPele : BrilhoCabelo, doJogador, transform);
                        foscos[nova] = m;
                        ms[i] = nova; mudou = true;
                        continue;
                    }
                    if (!m.HasProperty("_BaseMap")) continue;
                    if (!pecas.TryGetValue(m, out var peca))
                    {
                        var a0 = m.GetTexture("_BaseMap");
                        if (a0 == null || feitas.Contains(a0)) continue;
                        var nova = new Material(m) { name = m.name + "_tecido" };
                        peca = new Peca { mat = nova, orig = m, albedo0 = a0, normal0 = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null, mpp = MetrosPorPixel(r.sharedMesh, i) };
                        pecas[nova] = peca;
                        ms[i] = nova; mudou = true;
                    }
                    Processar(peca);
                }
                if (mudou) r.sharedMaterials = ms;
            }
        }

        void Processar(Peca p)
        {
            var cat = Categoria(p.albedo0.name);
            var tinta = Achar(cat);
            var tecido = tinta != null && !string.IsNullOrEmpty(tinta.tecido) ? tinta.tecido : TecidoPadrao(cat, p.albedo0.name);
            if (tecido == null && (tinta == null || !tinta.temCor)) return;
            if (tecido != null && !Lisura.ContainsKey(tecido)) tecido = "malha";
            // 05/11/2026 (agente T): o material ignora o alfa da cor (URP/Lit opaco, sem recorte, lisura pelo mapa): a tingida sai em
            // DXT1 (metade da memória, mesmos blocos de cor do DXT5). Chave própria para não servir a um material que use o alfa.
            bool alfaConta = UsaAlfa(p.mat);
            var chave = p.albedo0.GetInstanceID() + "|" + (tinta != null && tinta.temCor ? ColorUtility.ToHtmlStringRGB(tinta.cor) + (tinta.manterBrancos ? "!" : "") + (tinta.temCorBranco ? ColorUtility.ToHtmlStringRGB(tinta.corBranco) : "") : "-") + "|" + tecido + (alfaConta ? "" : "|o");
            if (p.feita == chave || p.fazendo == chave) return;
            // 26/11/2026 (t01): longe e a pequena desta peça+cor já existe (outro morador com a mesma ficha/reserva): usa direto, sem fazer
            // a grande de novo (mesmos bytes que sairiam do caminho abaixo, reduzidos)
            if (longe && cacheLonge.TryGetValue(chave, out var lgp) && lgp.alb != null)
            {
                PorTexturas(p.mat, lgp.alb, lgp.nrm); Acabar(p.mat, tecido, lgp.nrm != null);
                p.feita = chave; p.fazendo = null;
                return;
            }
            p.fazendo = chave;
            StartCoroutine(Fazer(p, chave, tinta, tecido, alfaConta));
        }

        /// <summary>
        /// O shader lê o alfa da textura de cor? (05/11/2026) Só o URP/Lit opaco, sem recorte (alpha clip) e com a lisura vinda do mapa
        /// de metal (não do alfa da cor) ignora o alfa — medido: 357 de 359 materiais de roupa do catálogo. Qualquer outro caso = sim.
        /// </summary>
        static bool UsaAlfa(Material m)
        {
            if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") return true;
            if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) return true;
            if (m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f) return true;
            if (m.HasProperty("_SmoothnessTextureChannel") && m.GetFloat("_SmoothnessTextureChannel") > 0.5f) return true;
            if (m.IsKeywordEnabled("_ALPHATEST_ON") || m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") || m.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A")) return true;
            return false;
        }

        /// <summary>Todos os pixels opacos (o alfa não carrega nada: DXT1 dá a mesma imagem).</summary>
        static bool TodoOpaco(Color32[] px)
        {
            if (px == null) return false;
            for (int i = 0; i < px.Length; i++) if (px[i].a != 255) return false;
            return true;
        }

        /// <summary>
        /// 05/11/2026 (agente T): solta as tingidas paradas. Fica: a que está num material de avatar com o acabamento ligado, a que algum
        /// avatar a até <see cref="RaioManter"/> m da câmera já usou (vai voltar a 35 m em instantes), a do jogador e a que ainda está
        /// sendo feita. As outras, paradas há <see cref="OciosoAntesDeSoltar"/> s, são destruídas e saem do cache (normal compartilhada
        /// só sai quando nenhuma tingida que fica a usa).
        /// </summary>
        static void LimparOciosas()
        {
            if (cache.Count == 0) return;
            var cam = Camera.main;
            if (cam == null) return;   // sem câmera não dá para saber quem está perto: não solta nada
            var olho = cam.transform.position;
            float r2 = RaioManter * RaioManter;
            texEmUso.Clear(); mantidas.Clear();
            foreach (var v in todas)
            {
                if (v == null) continue;
                if ((v.transform.position - olho).sqrMagnitude <= r2 || v.doJogador) foreach (var u in v.usadas) mantidas.Add(u);
                if (!v.isActiveAndEnabled) continue;
                v.GetComponentsInChildren(true, rendsTmp);
                foreach (var rd in rendsTmp)
                {
                    if (rd == null) continue;
                    rd.GetSharedMaterials(matsTmp);
                    foreach (var m in matsTmp)
                    {
                        if (m == null) continue;
                        if (m.HasProperty(IdBaseMap)) { var a = m.GetTexture(IdBaseMap); if (a != null) texEmUso.Add(a); }
                        if (m.HasProperty(IdBumpMap)) { var n = m.GetTexture(IdBumpMap); if (n != null) texEmUso.Add(n); }
                    }
                }
            }
            float agora = Time.unscaledTime;
            if (orcamentoBytes < 0) orcamentoBytes = (PipaVerse.Mundo.OrcamentoVideo.Minimo ? 24 : PipaVerse.Demo.MenuInicial.MaquinaFraca ? OrcamentoFracaMb : OrcamentoAltaMb) * 1024L * 1024L;   // 06/11 (RR): mínimo 24 MB
            soltarTmp.Clear(); candidatasTmp.Clear();
            foreach (var kv in cache)
            {
                var r = kv.Value;
                if (r == null || !r.pronto || r.falhou || r.albedo == null) continue;
                if (r.doJogador || mantidas.Contains(r) || texEmUso.Contains(r.albedo)) { r.ociosoDesde = -1f; continue; }
                if (r.ociosoDesde < 0f) { r.ociosoDesde = agora; continue; }
                if (agora - r.ociosoDesde >= OciosoAntesDeSoltar) candidatasTmp.Add(kv);
            }
            // 05/11/2026 (agente U): só solta o que passa do orçamento, a parada há mais tempo primeiro (ver OrcamentoAltaMb)
            vivasTmp.Clear();
            long total = 0;
            foreach (var r in cache.Values)
            {
                if (r == null) continue;
                if (r.albedo != null && vivasTmp.Add(r.albedo)) total += PipaVerse.MemoriaRelatorio.BytesTextura(r.albedo, out _);
                if (r.normal != null && vivasTmp.Add(r.normal)) total += PipaVerse.MemoriaRelatorio.BytesTextura(r.normal, out _);
            }
            foreach (var t in cacheNormal.Values) if (t != null && vivasTmp.Add(t)) total += PipaVerse.MemoriaRelatorio.BytesTextura(t, out _);
            vivasTmp.Clear();
            BytesVivos = total;
            if (total > orcamentoBytes) total -= SoltarNormaisOrfas();
            if (candidatasTmp.Count == 0 || total <= orcamentoBytes) { candidatasTmp.Clear(); return; }
            candidatasTmp.Sort((a, b) => a.Value.ociosoDesde.CompareTo(b.Value.ociosoDesde));
            long acima = total - orcamentoBytes;
            foreach (var kv in candidatasTmp)
            {
                if (acima <= 0 || soltarTmp.Count >= MaxPorPassada) break;   // no máximo 16 (fraca: 48) por passada (sem pico)
                soltarTmp.Add(kv.Key);
                acima -= PipaVerse.MemoriaRelatorio.BytesTextura(kv.Value.albedo, out _);   // a normal pode ser compartilhada: conta só a cor
            }
            candidatasTmp.Clear();
            if (soltarTmp.Count == 0) return;
            var soltar = new List<Resultado>(soltarTmp.Count);
            foreach (var k in soltarTmp) { soltar.Add(cache[k]); cache.Remove(k); }
            // normais que continuam em uso (por tingidas que ficam ou por um material vivo)
            var normaisFicam = new HashSet<Texture>();
            foreach (var r in cache.Values) if (r != null && r.normal != null) normaisFicam.Add(r.normal);
            foreach (var r in soltar)
            {
                foreach (var v in todas) if (v != null) v.usadas.Remove(r);
                if (r.albedo != null && !texEmUso.Contains(r.albedo)) { feitas.Remove(r.albedo); Destroy(r.albedo); }
                if (r.normal != null && !normaisFicam.Contains(r.normal) && !texEmUso.Contains(r.normal))
                {
                    var n = r.normal;
                    string kn = null;
                    foreach (var c in cacheNormal) if (c.Value == n) { kn = c.Key; break; }
                    if (kn != null) cacheNormal.Remove(kn);
                    feitas.Remove(n); Destroy(n);
                    normaisFicam.Add(n);   // a mesma normal em outra tingida que também sai: destruída uma vez só
                }
                r.albedo = r.normal = null;
                SoltasPorOciosidade++;
            }
        }

        /// <summary>
        /// 06/11/2026 (agente RR): normais do cacheNormal que nenhuma tingida do cache e nenhum material vivo usa (a tingida delas já
        /// saiu ou foi refeita) — antes ficavam para sempre. Devolve os bytes soltos. Usa o texEmUso da passada atual.
        /// </summary>
        static long SoltarNormaisOrfas()
        {
            if (cacheNormal.Count == 0) return 0;
            var usadasN = new HashSet<Texture>();
            foreach (var r in cache.Values)
            {
                if (r == null) continue;
                if (!r.pronto) return 0;   // tingida sendo feita pode estar segurando uma normal do cache (nPronta): espera a próxima passada
                if (r.normal != null) usadasN.Add(r.normal);
            }
            soltarTmp.Clear();
            foreach (var kv in cacheNormal)
                if (kv.Value != null && !usadasN.Contains(kv.Value) && !texEmUso.Contains(kv.Value)) soltarTmp.Add(kv.Key);
            long b = 0;
            foreach (var k in soltarTmp)
            {
                var n = cacheNormal[k]; cacheNormal.Remove(k);
                b += PipaVerse.MemoriaRelatorio.BytesTextura(n, out _);
                feitas.Remove(n); Destroy(n);
            }
            soltarTmp.Clear();
            return b;
        }

        /// <summary>Tingidas soltas na desmontagem de um morador longe (diagnóstico).</summary>
        public static int SoltasNaDesmontagem { get; private set; }

        /// <summary>
        /// 06/11/2026 (agente VV, moradores desmontados longe): solta JÁ as tingidas (cor) que só este avatar usava — nenhum outro
        /// avatar vivo as aplicou e não são do jogador. Chamado pelo AvatarJogador.DesmontarNpc com o acabamento já desligado (os
        /// materiais do avatar voltaram aos originais). As normais (compartilhadas entre cores) ficam para o
        /// <see cref="SoltarNormaisOrfas"/>. Se o morador voltar, a tingida é refeita pelo mesmo caminho sem travar da 1ª vez.
        /// Devolve quantas saíram.
        /// </summary>
        public int SoltarExclusivas()
        {
            if (usadas.Count == 0) return 0;
            var outras = new HashSet<Resultado>();
            foreach (var v in todas) if (v != null && v != this) foreach (var u in v.usadas) outras.Add(u);
            soltarTmp.Clear();
            foreach (var kv in cache)
            {
                var r = kv.Value;
                if (r == null || !r.pronto || r.falhou || r.doJogador || r.albedo == null) continue;
                if (usadas.Contains(r) && !outras.Contains(r)) soltarTmp.Add(kv.Key);
            }
            int n = 0;
            foreach (var k in soltarTmp)
            {
                var r = cache[k]; cache.Remove(k);
                usadas.Remove(r);
                feitas.Remove(r.albedo); Destroy(r.albedo);
                r.albedo = null; n++;
            }
            soltarTmp.Clear();
            usadas.Clear();
            SoltasNaDesmontagem += n;
            return n;
        }

        /// <summary>Texturas tingidas vivas e MB (diagnóstico do relatório de memória).</summary>
        public static string Diagnostico()
        {
            var vistas = new HashSet<Texture2D>();
            foreach (var r in cache.Values) { if (r == null) continue; if (r.albedo != null) vistas.Add(r.albedo); if (r.normal != null) vistas.Add(r.normal); }
            foreach (var t in cacheNormal.Values) if (t != null) vistas.Add(t);
            int dxt1 = 0; long b = 0;
            foreach (var t in vistas) { b += PipaVerse.MemoriaRelatorio.BytesTextura(t, out _); if (t.format == TextureFormat.DXT1) dxt1++; }
            long bf = 0; foreach (var t in cacheFosco.Values) if (t != null) bf += PipaVerse.MemoriaRelatorio.BytesTextura(t, out _);
            return $"tingidas {vistas.Count} ({dxt1} em DXT1) {b / 1048576.0:F1} MB | foscas {cacheFosco.Count} {bf / 1048576.0:F1} MB | soltas por ociosidade {SoltasPorOciosidade} (orçamento {(orcamentoBytes < 0 ? "-" : (orcamentoBytes / 1048576).ToString())} MB)";
        }

        // 20/10/2026 (60 fps): ler a textura da placa (ReadPixels) e comprimir (Compress) custam 5–10 ms cada; com vários NPCs
        // aparecendo juntos isso somava 46 ms num quadro (travada andando pela cidade). Agora no máximo UMA operação pesada por quadro.
        static int quadroPesado = -1;
        static bool VezDoQuadro() { if (quadroPesado == Time.frameCount) return false; quadroPesado = Time.frameCount; return true; }

        IEnumerator Fazer(Peca p, string chave, Tinta tinta, string tecido, bool alfaConta = true)
        {
            if (!cache.TryGetValue(chave, out var res))
            {
                res = new Resultado();
                cache[chave] = res;
                // leitura na GPU (as texturas da Genies não são legíveis na CPU), já em 1024
                // 09/10/2026: o nome é guardado antes — durante o cálculo o Genies pode descartar a textura original (avatar refeito)
                // e ler p.albedo0.name depois disparava NullReference em série
                string nomeAlb = p.albedo0 != null ? p.albedo0.name : "?";
                if (p.albedo0 == null) { res.falhou = true; res.pronto = true; yield break; }   // textura já descartada
                if (SemTravar)
                {
                    // 04/11/2026 (agente E): leitura assíncrona da placa, cálculo em outra thread, compressão em ladrilhos
                    // espalhada por quadros — mesmos bytes do caminho abaixo (prova em tools/agentes_2026-11-04/picos-restantes)
                    var r0 = res; var ch = chave;
                    string chN = p.normal0 != null && tecido != null ? p.normal0.GetInstanceID() + "|" + p.albedo0.GetInstanceID() + "|" + tecido + "|" + p.mpp.ToString("R") : null;
                    TingirFila.Rodar(FazerSemTravar(p.albedo0, p.normal0, nomeAlb, tinta, tecido, p.mpp, r0, chN, alfaConta),
                                     () => { r0.falhou = true; r0.pronto = true; if (cache.TryGetValue(ch, out var x) && x == r0) cache.Remove(ch); },
                                     transform, doJogador);   // 05/11/2026 (agente GG): prioridade perto/visível
                }
                else
                {
                while (!VezDoQuadro()) yield return null;
                if (p.albedo0 == null) { res.falhou = true; res.pronto = true; yield break; }   // descartada enquanto esperava a vez
                var alb = Ler(p.albedo0, false);
                Color32[] nrm = null;
                if (p.normal0 != null && tecido != null) { yield return null; while (!VezDoQuadro()) yield return null; if (p.normal0 != null) nrm = Ler(p.normal0, true); }
                Color32[] saiA = null, saiN = null;
                Color cor = tinta != null && tinta.temCor ? tinta.cor : Color.white;
                bool pintar = tinta != null && tinta.temCor, brancos = tinta != null && tinta.manterBrancos;
                Color? corBranco = tinta != null && tinta.temCorBranco ? tinta.corBranco : (Color?)null;
                float mpp = p.mpp;
                bool opaco = false;
                var tarefa = Rodar(() => { Calcular(alb, nrm, pintar, cor, brancos, corBranco, tecido, mpp, out saiA, out saiN); opaco = alfaConta && TodoOpaco(saiA); });
                while (!tarefa.IsCompleted) yield return null;
                if (tarefa.IsFaulted || saiA == null) { res.falhou = true; res.pronto = true; Debug.LogWarning("Tecido: falhou " + nomeAlb + " " + tarefa.Exception?.GetBaseException().Message); }
                else
                {
                    while (!VezDoQuadro()) yield return null;
                    res.albedo = Criar(saiA, false, "tecido_" + nomeAlb, !alfaConta || opaco);
                    // a normal calculada sempre sai com alfa 255 (xyz em RGB): DXT1 guarda os mesmos blocos de cor do DXT5
                    if (saiN != null) { yield return null; while (!VezDoQuadro()) yield return null; res.normal = Criar(saiN, true, "tecido_n_" + nomeAlb, true); }
                    res.pronto = true;
                }
                }
            }
            while (!res.pronto) yield return null;
            if (p.fazendo != chave || p.mat == null) yield break; // outra configuração pediu outra coisa
            p.fazendo = null;
            if (res.falhou) yield break;
            // 06/11/2026 (agente VV): a tingida saiu enquanto esta peça esperava (desmontagem/limpeza): refaz na próxima passada
            if (res.albedo == null)
            {
                // 26/11/2026 (t01): longe e a pequena desta chave já existe: usa a pequena (mesma cor), sem refazer a grande
                if (longe && p.mat != null && cacheLonge.TryGetValue(chave, out var lg0) && lg0.alb != null)
                { PorTexturas(p.mat, lg0.alb, lg0.nrm); Acabar(p.mat, tecido, lg0.nrm != null); p.feita = chave; }
                else p.feita = null;
                yield break;
            }
            var m = p.mat;
            // 26/11/2026 (t01): a cópia pequena da MESMA tingida nasce aqui (uma por chave, sem ler nada da placa); longe é ela que vai
            // no material
            var lg = Pequenas(chave, res);
            if (longe && lg.alb != null) PorTexturas(m, lg.alb, lg.nrm != null ? lg.nrm : res.normal);
            else PorTexturas(m, res.albedo, res.normal);
            Acabar(m, tecido, res.normal != null);
            p.feita = chave;
            usadas.Add(res);                      // 05/11/2026 (agente T): quem usou esta tingida (limpeza por ociosidade)
            if (doJogador) res.doJogador = true;  // a do jogador nunca sai por ociosidade
            // 26/11/2026 (t01): grande feita só para quem está longe (ninguém perto usa esta chave): sai já — fica a pequena. Assim a
            // memória das grandes continua a de antes (só quem está a até 35 m na tela); quem chegar perto refaz pelo caminho de sempre.
            if (longe && lg.alb != null && (lg.nrm != null || res.normal == null) && !res.doJogador && !AlguemPerto(chave)) SoltarGrande(chave, res);
        }

        /// <summary>Cor branca na base, relevo em 1 e o fosco do tecido (o mesmo de sempre, para a grande e para a pequena).</summary>
        static void Acabar(Material m, string tecido, bool temRelevo)
        {
            m.SetColor("_BaseColor", Color.white);
            if (temRelevo && m.HasProperty("_BumpMap")) m.SetFloat("_BumpScale", 1f);
            if (tecido != null)
            {
                // fosco: sem metal; a lisura vem do tecido (mapa preto = metal 0, lisura via _Smoothness)
                if (m.HasProperty("_MetallicGlossMap")) m.SetTexture("_MetallicGlossMap", PretoLiso());
                m.SetFloat("_Metallic", 0f);
                float s = Lisura[tecido];
                m.SetFloat("_Smoothness", s);
                if (m.HasProperty("_GlossMapScale")) m.SetFloat("_GlossMapScale", s);
                if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 1f);
            }
        }

        /// <summary>26/11/2026 (t01): algum avatar perto (não Longe; o jogador nunca é) usa ou está fazendo esta chave.</summary>
        static bool AlguemPerto(string chave)
        {
            foreach (var v in todas)
            {
                if (v == null || v.longe || !v.isActiveAndEnabled) continue;
                foreach (var p in v.pecas.Values) if (p.feita == chave || p.fazendo == chave) return true;
            }
            return false;
        }

        /// <summary>26/11/2026 (t01): solta a tingida grande desta chave (e o relevo, se nenhuma outra tingida o usa). A pequena fica.</summary>
        static void SoltarGrande(string chave, Resultado res)
        {
            if (cache.TryGetValue(chave, out var r) && r == res) cache.Remove(chave);
            cacheLonge.TryGetValue(chave, out var lg);
            foreach (var v in todas)
            {
                if (v == null) continue;
                v.usadas.Remove(res);
                // outro avatar longe que ficou com a grande (ficou longe antes de a pequena existir) passa para a pequena antes de ela sair
                foreach (var p in v.pecas.Values) if (p.feita == chave && p.mat != null) PorTexturas(p.mat, lg.alb, lg.nrm);
            }
            if (res.albedo != null) { feitas.Remove(res.albedo); Destroy(res.albedo); }
            var n = res.normal;
            res.albedo = res.normal = null;
            if (n == null) return;
            foreach (var o in cache.Values) if (o != null && o.normal == n) return;   // outra cor da mesma peça ainda usa
            string kn = null;
            foreach (var c in cacheNormal) if (c.Value == n) { kn = c.Key; break; }
            if (kn != null) cacheNormal.Remove(kn);
            feitas.Remove(n); Destroy(n);
            SoltasLonge++;
        }
        /// <summary>Tingidas grandes soltas logo depois de feitas só para quem está longe (diagnóstico).</summary>
        public static int SoltasLonge { get; private set; }

        // ------------------------------------------------------------ leitura, escala e criação
        static Color32[] Ler(Texture src, bool dados)
        {
            // a leitura mantém os bytes: sRGB→sRGB para cor; para dados, o espaço da própria textura
            bool srgb = !dados || (src is Texture2D t2 && t2.isDataSRGB);
            var rt = RenderTexture.GetTemporary(Lado, Lado, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            var antes = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var tmp = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false, !srgb);
            tmp.ReadPixels(new Rect(0, 0, Lado, Lado), 0, 0, false);
            RenderTexture.active = antes;
            RenderTexture.ReleaseTemporary(rt);
            var px = tmp.GetPixels32();
            Destroy(tmp);
            return px;
        }

        /// <param name="semAlfa">05/11/2026 (agente T): o alfa não conta (opaco ou o shader não lê): RGB24 → Compress = DXT1 (metade do DXT5).</param>
        static Texture2D Criar(Color32[] px, bool normal, string nome, bool semAlfa = false)
        {
            var t = new Texture2D(Lado, Lado, semAlfa ? TextureFormat.RGB24 : TextureFormat.RGBA32, true, normal) { name = nome, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(true, false);
            t.Compress(false); // DXT rápido: 4× menos memória (placa integrada) sem travar o quadro
            t.Apply(false, true);
            feitas.Add(t);
            return t;
        }

        static Texture2D PretoLiso()
        {
            if (pretoLiso != null) return pretoLiso;
            pretoLiso = new Texture2D(4, 4, TextureFormat.RGBA32, false, true) { name = "metal0_lisura1" };
            var c = new Color32[16];
            for (int i = 0; i < 16; i++) c[i] = new Color32(0, 0, 0, 255);
            pretoLiso.SetPixels32(c);
            pretoLiso.Apply(false, true);
            return pretoLiso;
        }

        /// <summary>Tamanho real de um pixel (m) numa textura de <see cref="Lado"/>: área no mundo ÷ área em UV da submalha.</summary>
        static float MetrosPorPixel(Mesh mesh, int sub)
        {
            float Padrao = 1.4f / Lado;
            if (mesh == null || !mesh.isReadable || sub >= mesh.subMeshCount) return Padrao;
            if (!cacheEscala.TryGetValue(mesh, out var porSub))
            {
                porSub = new float[mesh.subMeshCount];
                var vs = mesh.vertices;
                var uv = mesh.uv;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    porSub[s] = Padrao;
                    if (uv == null || uv.Length != vs.Length) continue;
                    var tri = mesh.GetTriangles(s);
                    double aw = 0, au = 0;
                    for (int k = 0; k + 2 < tri.Length; k += 3)
                    {
                        int a = tri[k], b = tri[k + 1], c = tri[k + 2];
                        aw += Vector3.Cross(vs[b] - vs[a], vs[c] - vs[a]).magnitude * 0.5;
                        var d1 = uv[b] - uv[a]; var d2 = uv[c] - uv[a];
                        au += Mathf.Abs(d1.x * d2.y - d1.y * d2.x) * 0.5;
                    }
                    if (aw > 1e-6 && au > 1e-6) porSub[s] = Mathf.Clamp((float)System.Math.Sqrt(aw / au) / Lado, 0.0002f, 0.01f);
                }
                cacheEscala[mesh] = porSub;
            }
            return porSub[sub];
        }

        /// <summary>Pele e cabelo: mesma textura de metal/lisura com a lisura (alfa) reduzida.</summary>
        /// <remarks>04/11/2026: nos NPCs (agora = false) a textura nova é feita sem travar e entra no material quando fica pronta;
        /// no avatar do jogador continua no mesmo quadro (sem "piscar" o vinil na barbearia).</remarks>
        static void Foscar(Material m, float fator, bool agora, Transform dono = null)
        {
            if (!m.HasProperty("_MetallicSmoothness")) return;
            var src = m.GetTexture("_MetallicSmoothness");
            if (src == null) return;
            var chave = src.GetInstanceID() + "|" + fator;
            if (!agora && SemTravar && (!cacheFosco.TryGetValue(chave, out var pronta) || pronta == null))
            {
                if (!esperandoFosco.TryGetValue(chave, out var lista))
                {
                    esperandoFosco[chave] = lista = new List<Material>();
                    bool srgb0 = src is Texture2D s0 && s0.isDataSRGB;
                    int w0 = Mathf.Min(src.width, Lado), h0 = Mathf.Min(src.height, Lado);
                    TingirFila.Rodar(FoscarSemTravar(src, chave, fator, w0, h0, srgb0), () => esperandoFosco.Remove(chave), dono);
                }
                lista.Add(m);
                return;
            }
            if (!cacheFosco.TryGetValue(chave, out var t) || t == null)
            {
                bool srgb = src is Texture2D s2 && s2.isDataSRGB;
                int w = Mathf.Min(src.width, Lado), h = Mathf.Min(src.height, Lado);
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
                var antes = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                t = new Texture2D(w, h, TextureFormat.RGBA32, true, !srgb) { name = "fosco_" + src.name };
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                RenderTexture.active = antes;
                RenderTexture.ReleaseTemporary(rt);
                var px = t.GetPixels32();
                for (int i = 0; i < px.Length; i++) px[i].a = (byte)(px[i].a * fator);
                t.SetPixels32(px);
                t.Apply(true, false);
                t.Compress(false);
                t.Apply(false, true);
                cacheFosco[chave] = t;
            }
            m.SetTexture("_MetallicSmoothness", t);
        }

        // ------------------------------------------------------------ sem travar o quadro (04/11/2026, agente E, picos)
        // Antes: ReadPixels + GetPixels32 (espera a placa) e Apply(mipmaps) + Compress da textura de 1024 inteira no quadro:
        // 35–75 ms cada no Editor, somando até ~370 ms com vários NPCs. Agora: AsyncGPUReadback (sem esperar a placa), cálculo e
        // mipmaps pelo Apply (2 ms), e a compressão em ladrilhos de 256 (o DXT comprime cada bloco
        // 4x4 sozinho: os blocos saem idênticos) com um orçamento de tempo por quadro somado entre todos os avatares.
        // Sem AsyncGPUReadback (Web), o caminho antigo continua.
#if UNITY_WEBGL && !UNITY_EDITOR
        static bool SemTravar => false;
#else
        static bool SemTravar => SystemInfo.supportsAsyncGPUReadback;
#endif
        const int Ladrilho = 256;
        const double OrcamentoMs = 4.0;
        static int quadroOrc = -1; static double gastoOrc;
        static readonly Dictionary<string, List<Material>> esperandoFosco = new Dictionary<string, List<Material>>();
        /// <summary>Só para a prova de identidade no editor (fora do Play): sem orçamento por quadro e texturas legíveis.</summary>
        static bool provaSemOrcamento, provaLegivel;
        /// <summary>Prova (editor, fora do Play): força o caminho antigo (Compress em ladrilhos) para comparar com o job.</summary>
        static bool provaCaminhoAntigo;

        static bool TemOrcamento()
        {
            if (provaSemOrcamento) return true;
            if (quadroOrc != Time.frameCount) { quadroOrc = Time.frameCount; gastoOrc = 0; }
            return gastoOrc < OrcamentoMs;
        }
        static void Gastar(double ms)
        {
            if (quadroOrc != Time.frameCount) { quadroOrc = Time.frameCount; gastoOrc = 0; }
            gastoOrc += ms;
        }

        class Leitura { public Color32[] px; public bool pronto, falhou; }

        static readonly Unity.Profiling.ProfilerMarker mMips = new Unity.Profiling.ProfilerMarker("Tingir.Mipmaps"),
            mLadrilho = new Unity.Profiling.ProfilerMarker("Tingir.Ladrilho"), mFinal = new Unity.Profiling.ProfilerMarker("Tingir.Final"),
            mCopia = new Unity.Profiling.ProfilerMarker("Tingir.CopiaLeitura"), mJob = new Unity.Profiling.ProfilerMarker("Tingir.Job");

        // Vetores de 4 MB reaproveitados: alocar um por leitura/cálculo disparava o GC no meio do quadro (até 100 ms no Editor).
        // Soltos quando a fila fica ociosa (TingirFila → LimparPool), para não segurar memória à toa.
        static readonly object travaPool = new object();
        static readonly List<Color32[]> poolCor = new List<Color32[]>();
        static readonly List<float[]> poolAltura = new List<float[]>();
        static Color32[] PegarCor(int n)
        {
            lock (travaPool)
                for (int i = poolCor.Count - 1; i >= 0; i--)
                    if (poolCor[i].Length == n) { var a = poolCor[i]; poolCor.RemoveAt(i); return a; }
            return new Color32[n];
        }
        static void Devolver(Color32[] a) { if (a == null) return; lock (travaPool) if (poolCor.Count < 10 && !poolCor.Contains(a)) poolCor.Add(a); }
        static float[] PegarAltura(int n)
        {
            float[] a = null;
            lock (travaPool)
                for (int i = poolAltura.Count - 1; i >= 0; i--)
                    if (poolAltura[i].Length == n) { a = poolAltura[i]; poolAltura.RemoveAt(i); break; }
            if (a == null) return new float[n];
            System.Array.Clear(a, 0, a.Length);
            return a;
        }
        static void DevolverAltura(float[] a) { if (a == null) return; lock (travaPool) if (poolAltura.Count < 3 && !poolAltura.Contains(a)) poolAltura.Add(a); }
        /// <summary>
        /// 04/11/2026 (agente F, memória): ao sair da cidade as texturas tingidas/foscas (1024 px com mips, uma por peça e cor) são
        /// destruídas e os caches zerados. Antes ficavam no dicionário estático para sempre (a chave é a textura original da peça:
        /// avatar refeito = chave nova e a antiga presa), e o menu leve continuava com elas na RAM. Na próxima carga são refeitas.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Registrar() => PipaVerse.CargaCidade.AoSair("TingirRoupas", Soltar);

        /// <summary>Solta todas as texturas feitas aqui e zera os caches (a cidade saiu: nenhum avatar as usa mais).</summary>
        public static void Soltar()
        {
            TingirFila.Parar();
            TingirDxt.SoltarTudo();   // jobs de compressão em andamento (a fila parou no meio): espera e solta os NativeArray
            var vistas = new HashSet<Texture2D>();
            foreach (var r in cache.Values) { if (r == null) continue; if (r.albedo != null) vistas.Add(r.albedo); if (r.normal != null) vistas.Add(r.normal); }
            foreach (var t in cacheFosco.Values) if (t != null) vistas.Add(t);
            foreach (var t in cacheNormal.Values) if (t != null) vistas.Add(t);
            foreach (var t in feitas) if (t is Texture2D t2 && t2 != null) vistas.Add(t2);
            if (pretoLiso != null) vistas.Add(pretoLiso);
            // 11/12/2026 (item 2): textura tingida que a roupa do avatar do jogador (vivo no quarto) ainda usa não é destruída
            if (Application.isPlaying) { var vivas = PipaVerse.AvatarProprio.EmUsoVivo.Texturas(); foreach (var t in vistas) if (!vivas.Contains(t)) Destroy(t); }
            cache.Clear(); cacheFosco.Clear(); cacheNormal.Clear(); cacheEscala.Clear(); feitas.Clear(); esperandoFosco.Clear();
            mantidas.Clear(); texEmUso.Clear(); soltarTmp.Clear();
            pretoLiso = null;
            LimparPool();
        }

        /// <summary>Texturas tingidas/foscas vivas nos caches (diagnóstico).</summary>
        public static int NoCache => cache.Count + cacheFosco.Count;

        /// <summary>Fila ociosa: solta os vetores guardados.</summary>
        internal static void LimparPool() { lock (travaPool) { poolCor.Clear(); poolAltura.Clear(); } }

        /// <summary>Mesma leitura do <see cref="Ler"/> (Blit para RT 8 bits e bytes crus), sem esperar a placa.</summary>
        static Leitura LerAsync(Texture src, int w, int h, bool srgb)
        {
            var l = new Leitura();
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            var antes = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = antes;
            AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, r =>
            {
                using (mCopia.Auto())
                    if (!r.hasError)
                    {
                        var d = r.GetData<Color32>();
                        if (d.Length == w * h) { l.px = PegarCor(w * h); d.CopyTo(l.px); }
                    }
                l.falhou = r.hasError || l.px == null;
                l.pronto = true;
                RenderTexture.ReleaseTemporary(rt);
            });
            return l;
        }

        static IEnumerator FazerSemTravar(Texture albedo0, Texture normal0, string nomeAlb, Tinta tinta, string tecido, float mpp, Resultado res, string chaveN = null, bool alfaConta = true)
        {
            if (albedo0 == null) { res.falhou = true; res.pronto = true; yield break; }
            var la = LerAsync(albedo0, Lado, Lado, true);
            Leitura ln = null;
            Texture2D nPronta = null;
            if (chaveN != null && cacheNormal.TryGetValue(chaveN, out nPronta) && nPronta == null) cacheNormal.Remove(chaveN);
            if (normal0 != null && tecido != null && nPronta == null)
                ln = LerAsync(normal0, Lado, Lado, normal0 is Texture2D t2 && t2.isDataSRGB);   // como Ler(normal, dados: true)
            while (!la.pronto || (ln != null && !ln.pronto)) yield return null;
            if (la.falhou) { res.falhou = true; res.pronto = true; Debug.LogWarning("Tecido: leitura falhou " + nomeAlb); yield break; }
            var alb = la.px; var nrm = ln != null && !ln.falhou ? ln.px : null;
            Color32[] saiA = null, saiN = null;
            Color cor = tinta != null && tinta.temCor ? tinta.cor : Color.white;
            bool pintar = tinta != null && tinta.temCor, brancos = tinta != null && tinta.manterBrancos;
            Color? corBranco = tinta != null && tinta.temCorBranco ? tinta.corBranco : (Color?)null;
            bool opaco = false;
            var tarefa = Rodar(() => { Calcular(alb, nrm, pintar, cor, brancos, corBranco, tecido, mpp, out saiA, out saiN, true); opaco = alfaConta && TodoOpaco(saiA); });
            while (!tarefa.IsCompleted) yield return null;
            Devolver(alb); Devolver(nrm); alb = nrm = null;
            if (tarefa.IsFaulted || saiA == null) { res.falhou = true; res.pronto = true; Debug.LogWarning("Tecido: falhou " + nomeAlb + " " + tarefa.Exception?.GetBaseException().Message); yield break; }
            var sa = new Saida();
            var e = CriarSemTravar(saiA, Lado, Lado, false, "tecido_" + nomeAlb, true, sa, !alfaConta || opaco);
            while (e.MoveNext()) yield return e.Current;
            Devolver(saiA);
            if (sa.tex == null) { Devolver(saiN); res.falhou = true; res.pronto = true; yield break; }
            res.albedo = sa.tex;
            if (nPronta != null) { Devolver(saiN); res.normal = nPronta; }   // mesma normal de outra cor desta peça (mesmos bytes)
            else if (saiN != null)
            {
                var sn = new Saida();
                e = CriarSemTravar(saiN, Lado, Lado, true, "tecido_n_" + nomeAlb, true, sn, true);   // normal: alfa sempre 255 → DXT1
                while (e.MoveNext()) yield return e.Current;
                Devolver(saiN);
                res.normal = sn.tex;
                if (chaveN != null && sn.tex != null && !cacheNormal.ContainsKey(chaveN)) cacheNormal[chaveN] = sn.tex;
            }
            res.pronto = true;
        }

        static IEnumerator FoscarSemTravar(Texture src, string chave, float fator, int w, int h, bool srgb)
        {
            if (src == null) { esperandoFosco.Remove(chave); yield break; }
            string nome = "fosco_" + src.name;
            var l = LerAsync(src, w, h, srgb);
            while (!l.pronto) yield return null;
            if (l.falhou) { esperandoFosco.Remove(chave); yield break; }
            var px = l.px;
            var tarefa = Rodar(() => { for (int i = 0; i < px.Length; i++) px[i].a = (byte)(px[i].a * fator); });
            while (!tarefa.IsCompleted) yield return null;
            if (tarefa.IsFaulted) { esperandoFosco.Remove(chave); yield break; }
            var sa = new Saida();
            var e = CriarSemTravar(px, w, h, !srgb, nome, false, sa);
            while (e.MoveNext()) yield return e.Current;
            Devolver(px);
            if (sa.tex == null) { esperandoFosco.Remove(chave); yield break; }
            cacheFosco[chave] = sa.tex;
            if (esperandoFosco.TryGetValue(chave, out var lista))
                foreach (var m in lista) if (m != null) m.SetTexture("_MetallicSmoothness", sa.tex);
            esperandoFosco.Remove(chave);
        }

        class Saida { public Texture2D tex; }

        /// <summary>
        /// Igual ao <see cref="Criar"/> (RGBA32 → mipmaps → Compress(false) → não legível), feito por partes: mipmaps pelo Apply (2 ms),
        /// cada ladrilho de 256 comprimido num pedaço do orçamento do quadro e os blocos copiados para o lugar certo de cada nível;
        /// os níveis menores que 256 vão juntos numa textura pequena com os mipmaps prontos.
        /// 05/11/2026 (agente T): <paramref name="semAlfa"/> = o alfa não conta (normal calculada, cor opaca ou shader que não o lê):
        /// os ladrilhos vão em RGB24 e o Compress dá DXT1 (8 bytes por bloco, metade do DXT5; o bloco de cor é o mesmo).
        /// </summary>
        static IEnumerator CriarSemTravar(Color32[] px0, int w, int h, bool linear, string nome, bool tecido, Saida saida, bool semAlfa = false)
        {
            // 05/11/2026 (agente GG): mipmaps e DXT em jobs Burst (TingirDxt), fora da thread principal; se não der, o caminho abaixo
            if (TingirDxt.Disponivel && !provaCaminhoAntigo)
            {
                var ej = CriarComJob(px0, w, h, linear, nome, tecido, saida, semAlfa);
                while (ej.MoveNext()) yield return ej.Current;
                if (saida.tex != null) yield break;
            }
            // mipmaps pelo próprio Apply (2 ms numa 1024; a caixa 2x2 "na mão" não sai byte a byte igual ao filtro do Unity)
            while (!TemOrcamento()) yield return null;
            var sw = new System.Diagnostics.Stopwatch();
            sw.Restart();
            Texture2D tmp;
            using (mMips.Auto())
            {
                tmp = new Texture2D(w, h, TextureFormat.RGBA32, true, linear);
                tmp.SetPixels32(px0);
                tmp.Apply(true, false);
            }
            int n = tmp.mipmapCount;
            Gastar(sw.Elapsed.TotalMilliseconds);
            var niveis = new byte[n][];
            var fmt = TextureFormat.RGBA32; int bb = 0;   // formato comprimido e bytes por bloco 4x4
            bool semCompressao = false;
            Texture2D lad = null;
            var tile = new Color32[Ladrilho * Ladrilho];
            var formatoLad = semAlfa ? TextureFormat.RGB24 : TextureFormat.RGBA32;
            byte[] tile3 = semAlfa ? new byte[Ladrilho * Ladrilho * 3] : null;
            int m = 0;
            try
            {
                for (; m < n && !semCompressao; m++)
                {
                    int lw = Mathf.Max(1, w >> m), lh = Mathf.Max(1, h >> m);
                    if (lw < Ladrilho || lh < Ladrilho || lw % Ladrilho != 0 || lh % Ladrilho != 0) break;
                    int tb = Ladrilho / 4, bpr = lw / 4;
                    for (int ty = 0; ty < lh / Ladrilho && !semCompressao; ty++)
                        for (int tx = 0; tx < lw / Ladrilho && !semCompressao; tx++)
                        {
                            while (!TemOrcamento()) yield return null;
                            sw.Restart();
                            if (lad == null) lad = new Texture2D(Ladrilho, Ladrilho, formatoLad, false, linear);
                            else lad.Reinitialize(Ladrilho, Ladrilho, formatoLad, false);
                            mLadrilho.Begin();
                            var src = tmp.GetPixelData<Color32>(m);
                            for (int y = 0; y < Ladrilho; y++) Unity.Collections.NativeArray<Color32>.Copy(src, (ty * Ladrilho + y) * lw + tx * Ladrilho, tile, y * Ladrilho, Ladrilho);
                            if (semAlfa) { RGB(tile, tile3); lad.SetPixelData(tile3, 0); }
                            else lad.SetPixelData(tile, 0);
                            lad.Compress(false);
                            mLadrilho.End();
                            var blocos = lad.GetPixelData<byte>(0);
                            if (bb == 0)
                            {
                                fmt = lad.format;
                                bb = blocos.Length / (tb * tb);
                                if (fmt == TextureFormat.RGBA32 || fmt == TextureFormat.RGB24 || bb * tb * tb != blocos.Length || (bb != 8 && bb != 16)) { semCompressao = true; break; }
                            }
                            if (niveis[m] == null) niveis[m] = new byte[(lw / 4) * (lh / 4) * bb];
                            for (int by = 0; by < tb; by++)
                                Unity.Collections.NativeArray<byte>.Copy(blocos, by * tb * bb, niveis[m], ((ty * tb + by) * bpr + tx * tb) * bb, tb * bb);
                            Gastar(sw.Elapsed.TotalMilliseconds);
                        }
                    if (semCompressao) break;
                }
                if (!semCompressao && m < n)
                {
                    // cauda: níveis pequenos numa textura só, com os mipmaps já calculados
                    while (!TemOrcamento()) yield return null;
                    sw.Restart();
                    int lw = Mathf.Max(1, w >> m), lh = Mathf.Max(1, h >> m);
                    var cauda = new Texture2D(lw, lh, formatoLad, n - m, linear);
                    for (int k = 0; k < n - m; k++)
                    {
                        if (!semAlfa) { cauda.SetPixelData(tmp.GetPixelData<Color32>(m + k), k); continue; }
                        var nk = tmp.GetPixelData<Color32>(m + k).ToArray();
                        var bk = new byte[nk.Length * 3];
                        RGB(nk, bk);
                        cauda.SetPixelData(bk, k);
                    }
                    cauda.Compress(false);
                    if (bb == 0) { fmt = cauda.format; semCompressao = fmt == TextureFormat.RGBA32 || fmt == TextureFormat.RGB24; }
                    if (!semCompressao && cauda.format == fmt)
                        for (int k = 0; k < n - m; k++) niveis[m + k] = cauda.GetPixelData<byte>(k).ToArray();
                    else semCompressao = true;
                    DestroyImmediate(cauda);
                    Gastar(sw.Elapsed.TotalMilliseconds);
                }
            }
            finally { if (lad != null) DestroyImmediate(lad); }
            while (!TemOrcamento()) yield return null;
            sw.Restart();
            mFinal.Begin();
            Texture2D t;
            if (semCompressao)
            {
                // plataforma sem compressão em tempo de execução: como o Compress antigo, fica RGBA32 com os mipmaps
                t = new Texture2D(w, h, TextureFormat.RGBA32, n, linear);
                for (int k = 0; k < n; k++) t.SetPixelData(tmp.GetPixelData<Color32>(k), k);
            }
            else
            {
                t = new Texture2D(w, h, fmt, n, linear);
                for (int k = 0; k < n; k++) t.SetPixelData(niveis[k], k);
            }
            t.name = nome;
            if (tecido) { t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4; }
            t.Apply(false, !provaLegivel);
            if (tecido) feitas.Add(t);
            saida.tex = t;
            DestroyImmediate(tmp);
            mFinal.End();
            Gastar(sw.Elapsed.TotalMilliseconds);
        }

        /// <summary>
        /// 05/11/2026 (agente GG): mesmo resultado do <see cref="CriarSemTravar"/> (DXT1 sem alfa, DXT5 com alfa, cadeia inteira de
        /// mipmaps, não legível), com os mipmaps e os blocos feitos em jobs Burst. Na thread principal: alocar, agendar e, no fim,
        /// LoadRawTextureData + Apply(false, true). A cópia dos pixels para o NativeArray vai na thread do cálculo.
        /// </summary>
        static IEnumerator CriarComJob(Color32[] px0, int w, int h, bool linear, string nome, bool tecido, Saida saida, bool semAlfa)
        {
            TingirDxt.Trabalho tj;
            using (mJob.Auto())
            {
                try { tj = TingirDxt.Novo(w, h, !semAlfa); }
                catch (System.Exception e) { TingirDxt.Desligar(e.GetBaseException().Message); yield break; }
            }
            if (px0 == null || px0.Length != w * h) { tj.Soltar(); yield break; }
            var copia = Rodar(() => Unity.Collections.NativeArray<Color32>.Copy(px0, 0, tj.px, 0, w * h));
            while (!copia.IsCompleted) yield return null;
            using (mJob.Auto())
            {
                if (copia.IsFaulted)
                    try { Unity.Collections.NativeArray<Color32>.Copy(px0, 0, tj.px, 0, w * h); }   // a thread não pôde: copia aqui (4 MB, ~0,3 ms)
                    catch (System.Exception e) { tj.Soltar(); TingirDxt.Desligar(e.GetBaseException().Message); yield break; }
                try { tj.Agendar(); }
                catch (System.Exception e) { tj.Soltar(); TingirDxt.Desligar(e.GetBaseException().Message); yield break; }
            }
            while (!tj.Pronto) yield return null;
            while (!TemOrcamento()) yield return null;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            mFinal.Begin();
            Texture2D t = null;
            try
            {
                tj.Concluir();
                t = new Texture2D(w, h, semAlfa ? TextureFormat.DXT1 : TextureFormat.DXT5, tj.niveis, linear) { name = nome };
                t.LoadRawTextureData(tj.saida);
                if (tecido) { t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4; }
                t.Apply(false, !provaLegivel);
            }
            catch (System.Exception e)
            {
                if (t != null) DestroyImmediate(t);
                t = null;
                TingirDxt.Desligar(e.GetBaseException().Message);
            }
            finally { tj.Soltar(); mFinal.End(); }
            Gastar(sw.Elapsed.TotalMilliseconds);
            if (t == null) yield break;
            if (tecido) feitas.Add(t);
            saida.tex = t;
        }

        /// <summary>Color32 → RGB24 (descarta o alfa), para o Compress fazer DXT1.</summary>
        static void RGB(Color32[] de, byte[] para)
        {
            for (int i = 0, j = 0; i < de.Length; i++, j += 3) { var c = de[i]; para[j] = c.r; para[j + 1] = c.g; para[j + 2] = c.b; }
        }

        /// <summary>
        /// Prova de identidade (editor, fora do Play): faz a mesma textura pelo caminho antigo (Criar) e pelo novo, ambas legíveis,
        /// e conta os bytes diferentes em todos os níveis. Chamado por tools/agentes_2026-11-04/picos-restantes/prova_tingir.cs.
        /// </summary>
        static string Provar(Color32[] px, bool normal, out Texture2D antiga, out Texture2D nova)
        {
            provaSemOrcamento = provaLegivel = true;
            try
            {
                antiga = new Texture2D(Lado, Lado, TextureFormat.RGBA32, true, normal);
                antiga.SetPixels32(px); antiga.Apply(true, false); antiga.Compress(false); antiga.Apply(false, false);
                var sa = new Saida();
                var e = CriarSemTravar((Color32[])px.Clone(), Lado, Lado, normal, "prova", true, sa);
                while (e.MoveNext()) { var tf = e.Current; }   // as tarefas da thread terminam sozinhas: espera ativa
                nova = sa.tex;
                if (nova == null) return "nova = null";
                int dif = 0, tot = 0;
                for (int m = 0; m < antiga.mipmapCount; m++)
                {
                    var a = antiga.GetPixelData<byte>(m); var b = nova.GetPixelData<byte>(m);
                    if (a.Length != b.Length) return $"nível {m}: tamanhos {a.Length} x {b.Length}";
                    for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) dif++;
                    tot += a.Length;
                }
                return $"{antiga.format}/{nova.format} mips {antiga.mipmapCount}/{nova.mipmapCount}: {dif} bytes diferentes de {tot}";
            }
            finally { provaSemOrcamento = provaLegivel = false; }
        }

        // ------------------------------------------------------------ cálculo (outra thread: sem API do Unity)
        static void Calcular(Color32[] alb, Color32[] nrm, bool pintar, Color alvo, bool brancos, Color? corBranco, string tecido, float mpp,
                             out Color32[] saiA, out Color32[] saiN, bool usarPool = false)
        {
            int n = alb.Length;
            saiA = usarPool ? PegarCor(n) : new Color32[n];
            saiN = null;

            // claridade típica da peça (mediana dos opacos; com "!", só da parte colorida)
            float M = 0.5f;
            if (pintar)
            {
                var hist = new int[256]; var histC = new int[256];
                int tot = 0, totC = 0;
                for (int i = 0; i < n; i++)
                {
                    var p = alb[i];
                    if (p.a <= 128) continue;
                    int l = Lum(p); hist[l]++; tot++;
                    if (!Branco(l / 255f, Sat(p))) { histC[l]++; totC++; }
                }
                var hs = brancos && totC > tot / 10 ? histC : hist;
                int alvoN = (brancos && totC > tot / 10 ? totC : tot) / 2, acum = 0, med = 0;
                for (; med < 255; med++) { acum += hs[med]; if (acum >= alvoN) break; }
                M = Mathf.Max(med, 12) / 255f;
            }

            var altura = tecido != null ? (usarPool ? PegarAltura(n) : new float[n]) : null;
            for (int y = 0; y < Lado; y++)
            {
                float v = y * mpp;
                for (int x = 0; x < Lado; x++)
                {
                    int i = y * Lado + x;
                    var p = alb[i];
                    float r = p.r / 255f, g = p.g / 255f, b = p.b / 255f;
                    float l = Lum(p) / 255f;
                    bool fica = brancos && Branco(l, Sat(p)) && l > M + 0.15f;
                    float uu = x * mpp;
                    if (pintar && !fica && p.a > 0)
                    {
                        // cor da imagem com o claro/escuro da textura original (costuras, dobras, sombras)
                        var cor = tecido == "xadrez" ? Xadrez(uu, v, alvo) : alvo;
                        float f = l / M;
                        if (f <= 1f) { r = cor.r * f; g = cor.g * f; b = cor.b * f; }
                        else { float k = Mathf.Clamp01((f - 1f) * 0.35f); r = cor.r + (1f - cor.r) * k; g = cor.g + (1f - cor.g) * k; b = cor.b + (1f - cor.b) * k; }
                    }
                    else if (fica && corBranco.HasValue && p.a > 0)
                    {
                        // camiseta por baixo da camisa aberta, com a cor da imagem
                        var cb = corBranco.Value;
                        float f = Mathf.Clamp(l / 0.88f, 0f, 1.1f);
                        r = cb.r * f; g = cb.g * f; b = cb.b * f;
                    }
                    if (tecido != null && p.a > 0)
                    {
                        float u = x * mpp;
                        Trama(tecido, u, v, x, y, mpp, out float h, out float mod, out float branco);
                        altura[i] = h;
                        r *= mod; g *= mod; b *= mod;
                        if (branco > 0f) { r += (0.92f - r) * branco; g += (0.93f - g) * branco; b += (0.96f - b) * branco; }
                    }
                    saiA[i] = new Color32(B(r), B(g), B(b), p.a);
                }
            }

            if (tecido == null || nrm == null) { if (usarPool) DevolverAltura(altura); return; }
            float forca = Forca(tecido);
            saiN = usarPool ? PegarCor(n) : new Color32[n];
            for (int y = 0; y < Lado; y++)
                for (int x = 0; x < Lado; x++)
                {
                    int i = y * Lado + x;
                    var q = nrm[i];
                    // normal original (RGB ou AG, como o URP desempacota)
                    float nx = (q.a < 250 ? q.a : q.r) / 255f * 2f - 1f, ny = q.g / 255f * 2f - 1f;
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                    // relevo da trama
                    int xa = (x + Lado - 1) % Lado, xb = (x + 1) % Lado, ya = (y + Lado - 1) % Lado, yb = (y + 1) % Lado;
                    float dx = (altura[y * Lado + xb] - altura[y * Lado + xa]) * forca;
                    float dy = (altura[yb * Lado + x] - altura[ya * Lado + x]) * forca;
                    // mistura "whiteout": soma as inclinações
                    float fx = nx - dx, fy = ny - dy, fz = nz;
                    float inv = 1f / Mathf.Sqrt(fx * fx + fy * fy + fz * fz);
                    saiN[i] = new Color32(B(fx * inv * 0.5f + 0.5f), B(fy * inv * 0.5f + 0.5f), B(fz * inv * 0.5f + 0.5f), 255);
                }
            if (usarPool) DevolverAltura(altura);
        }

        /// <summary>Xadrez de flanela (camisa do morador da imagem): base, faixas vinho e fios creme, 7 cm.</summary>
        static Color Xadrez(float u, float v, Color baseCor)
        {
            const float P = 0.07f;
            float Faixa(float x, float centro, float largura) { float d = Mathf.Abs(Frac(x / P) - centro); d = Mathf.Min(d, 1f - d); return d < largura ? 1f : 0f; }
            var vinho = new Color(0.55f, 0.22f, 0.14f);
            var creme = new Color(0.82f, 0.74f, 0.55f);
            var escuro = baseCor * 0.55f;
            float vu = Faixa(u, 0.25f, 0.09f), vv = Faixa(v, 0.25f, 0.09f);
            float cu = Faixa(u, 0.62f, 0.012f), cv = Faixa(v, 0.62f, 0.012f);
            float eu = Faixa(u, 0.8f, 0.05f), ev = Faixa(v, 0.8f, 0.05f);
            var c = baseCor;
            // cruzamentos ficam mais escuros (fios sobrepostos), como numa flanela de verdade
            c = Color.Lerp(c, escuro, 0.5f * (eu + ev));
            c = Color.Lerp(c, vinho, 0.55f * vu + 0.55f * vv);
            c = Color.Lerp(c, creme, 0.8f * Mathf.Max(cu, cv));
            return c;
        }

        static float Forca(string t)
        {
            switch (t)
            {
                case "trico": return 2.2f;
                case "jeans": return 1.2f;
                case "couro": return 1.0f;
                case "lona": return 0.9f;
                case "sarja": return 0.8f;
                case "malha": return 0.7f;
                case "la": return 0.7f;
                default: return 0.5f;
            }
        }

        /// <summary>
        /// Trama do tecido no ponto (u, v) em metros da peça: altura (relevo), fator na cor
        /// e quanto clareia (fios brancos do jeans, felpa).
        /// </summary>
        static void Trama(string t, float u, float v, int px, int py, float mpp, out float h, out float mod, out float branco)
        {
            // fio mais fino que ~5 px vira listra falsa na textura: some suavemente
            float Aa(float periodo) => Mathf.Clamp01((periodo / mpp - 2f) / 3f);
            float fibra = Hash(px, py) - 0.5f;                        // fio a fio
            float mancha = Ruido(u / 0.03f, v / 0.03f) - 0.5f;        // variação de tingimento
            branco = 0f;
            switch (t)
            {
                case "trico":
                {
                    // canelado vertical (7 mm) com os pontos em "V" (5 mm)
                    float pr = 0.007f, pv = 0.005f;
                    float cu = Frac(u / pr);
                    float nerv = Mathf.Lerp(0.6f, Mathf.Abs(Mathf.Sin(cu * Mathf.PI)), Aa(pr));
                    float ponto = Mathf.Lerp(0.5f, 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (v / pv + 1.4f * Mathf.Abs(cu - 0.5f))), Aa(pv));
                    h = nerv * (0.55f + 0.45f * ponto);
                    mod = 0.74f + 0.36f * h + 0.05f * fibra + 0.05f * mancha;
                    branco = Mathf.Max(0f, fibra) * 0.05f; // felpa da lã
                    break;
                }
                case "jeans":
                {
                    // sarja diagonal (2 mm), fios brancos da trama e riscas verticais (fio irregular)
                    float pt = 0.002f;
                    float tw = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (u * 0.8f + v) / pt) * Aa(pt);
                    float risca = Ruido(u / 0.0035f, v / 0.09f) - 0.5f;
                    h = tw;
                    mod = 0.84f + 0.2f * tw + 0.1f * risca + 0.04f * mancha;
                    branco = Mathf.Clamp01((Hash(px * 7 + 3, py * 5 + 1) - 0.8f) * 2.5f) * 0.35f + Mathf.Max(0f, risca) * 0.12f;
                    break;
                }
                case "sarja":
                case "xadrez":
                {
                    float pt = 0.0016f;
                    float tw = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (u * 0.9f + v) / pt) * Aa(pt);
                    h = tw * 0.8f + 0.2f * (fibra + 0.5f);
                    mod = 0.93f + 0.1f * tw + 0.05f * fibra + 0.05f * mancha;
                    break;
                }
                case "lona":
                {
                    // tela (fio sobre fio), 1,6 mm
                    float p = 0.0016f;
                    float a = Mathf.Sin(2f * Mathf.PI * u / p) * Aa(p), c = Mathf.Sin(2f * Mathf.PI * v / p) * Aa(p);
                    h = 0.5f + 0.25f * (a + c) * (0.8f + 0.2f * fibra);
                    mod = 0.92f + 0.12f * h + 0.05f * fibra + 0.05f * mancha;
                    break;
                }
                case "moletom":
                {
                    // felpa: grão fino e macio
                    float g = Ruido(u / 0.0012f, v / 0.0012f);
                    h = g * 0.7f + 0.3f * (fibra + 0.5f);
                    mod = 0.93f + 0.1f * g + 0.06f * fibra + 0.05f * mancha;
                    branco = Mathf.Max(0f, fibra) * 0.04f;
                    break;
                }
                case "la":
                {
                    float g = Ruido(u / 0.0025f, v / 0.0025f);
                    h = g * 0.6f + 0.4f * (fibra + 0.5f);
                    mod = 0.9f + 0.14f * g + 0.06f * fibra + 0.05f * mancha;
                    break;
                }
                case "couro":
                {
                    // granulado do couro (2,5 mm)
                    float g = Ruido(u / 0.0025f, v / 0.0025f);
                    h = g * g;
                    mod = 0.94f + 0.1f * g + 0.03f * fibra + 0.04f * mancha;
                    break;
                }
                default: // malha de camiseta
                {
                    // colunas finas da malha (2,5 mm) com textura de algodão
                    float pw = 0.0025f;
                    float col = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * u / pw) * Aa(pw);
                    float lin = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * v / (pw * 0.85f)) * Aa(pw * 0.85f);
                    h = col * lin * 0.8f + 0.2f * (fibra + 0.5f);
                    mod = 0.94f + 0.08f * h + 0.06f * fibra + 0.06f * mancha;
                    break;
                }
            }
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Ruído suave (valor interpolado) com período 1.</summary>
        static float Ruido(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static bool Branco(float l, float sat) => l > 0.7f && sat < 0.14f;
        static float Sat(Color32 p) => (Mathf.Max(p.r, Mathf.Max(p.g, p.b)) - Mathf.Min(p.r, Mathf.Min(p.g, p.b))) / 255f;
        static int Lum(Color32 p) => (p.r * 77 + p.g * 150 + p.b * 29) >> 8;
        static byte B(float v) => (byte)(Mathf.Clamp01(v) * 255f + 0.5f);
            /// <summary>Cálculo fora do quadro; na Web (sem threads, 26/10/2026) roda na hora, no próprio quadro.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        static Task Rodar(System.Action a) { try { a(); return Task.CompletedTask; } catch (System.Exception e) { return Task.FromException(e); } }
#else
        static Task Rodar(System.Action a) => Task.Run(a);
#endif
}
}

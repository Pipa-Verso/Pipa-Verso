using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Laço do jogo (Game.ts): entrada, passo fixo (jogador, moradores, pipa,
    /// rival, corte de linha), câmera, animações, ambiente (biruta, panorama),
    /// HUD, mapa e marcadores.
    /// </summary>
    public partial class Jogo : MonoBehaviour
    {
        const float FIXED_DT = 1f / 60f;
        const int MAX_STEPS = 3;   // 20/10/2026 (60 fps): com 5, quadro lento → mais passos no mesmo quadro → mais lento (espiral)

        [Header("Recursos (preenchidos por Pipa Verse → Configurar cena)")]
        public TextAsset manifesto;
        public GameObject prefabVassoura, prefabLata, prefabCelular, prefabCadeira;
        public Texture2D amarelinha;
        public Texture2D[] icones = new Texture2D[0];
        public ModeloJogavel[] jogaveis = new ModeloJogavel[0];
        public ModeloJogavel cachorro;
        public GameObject prefabCarretel;
        public Demo.AcessorioDef[] acessorios = new Demo.AcessorioDef[0];
        /// <summary>roupas Genies da loja de roupas (preenchido pelo MontarTudo)</summary>
        public Demo.RoupaGeniesDef[] roupasGenies = new Demo.RoupaGeniesDef[0];

        [Header("Ajustes")]
        public float rivalAgressividade = 0.5f;
        public bool moradoresLigados = true;
        public bool marcadores = true;

        Entrada entrada;
        readonly Vento vento = new Vento();
        Jogador jogador;
        CameraRig rig;
        Pipa pipa;
        Personagem npcDigo;
        Rival rival;
        readonly List<Morador> moradores = new List<Morador>();
        readonly CombateLinha combate = new CombateLinha();
        HudUI hud;
        FotoAerea foto;
        GpsMapa gps;
        RotulosMundo rotulos;
        UI.MetrosPipa metrosPipa;   // 22/11/2026 (T25): "48 m" em cima de cada pipa no céu
        RotulosMundo.Rotulo rotuloRota, rotuloPipa;
        Transform beacon, beaconAnel;
        Transform biruta;
        Transform panorama;
        Vector3 spawn, praca, digoPos, birutaPos;
        readonly Intencao intent = new Intencao();
        /// <summary>Teste no editor: direção de andar forçada (null = controles normais).</summary>
        public static Vector3? DirTeste;
        /// <summary>Testes automáticos da pipa (combate): quando definidos, valem no lugar dos botões do mouse.</summary>
        public static bool? PuxarTeste, SoltarTeste;
        /// <summary>Teste do combate: a IA que empina as pipas dos NPCs (Rival) pilota a pipa do jogador contra AlvoPilotoTeste.</summary>
        public static bool PilotoTeste; public static Pipa AlvoPilotoTeste;
        Rival pilotoTeste;
        public static bool CorrerTeste, PularTeste;
        /// <summary>09/12/2026 (teste do pulo duplo): Espaço segurado (null = o teclado de verdade).</summary>
        public static bool? PularSegurandoTeste;     // PularTeste: um pulo (teste automático), depois desliga
        readonly ControlesPipa controles = new ControlesPipa();
        bool empinando;
        Planador planador;
        Pedalar pedalar; Skate skate; SkateCarregar carregarSkate; BikeEmpurrar empurrarBike;
        float accumulator;
        bool jumpQueued, everLocked, rolarQueued, socoQueued, chuteQueued, mergulharQueued;
        public static bool RolarTeste, SocoTeste, ChuteTeste, MergulharTeste;
        int mapCaptures;
        float mapCaptureAt = 1f;
        float npcWaveStart;
        Material beaconAnelMat;

        void Start()
        {
            Time.fixedDeltaTime = FIXED_DT;
            Time.maximumDeltaTime = Mundo.OrcamentoVideo.AndroidLeve ? FIXED_DT * MAX_STEPS : 0.1f;   // 20/10/2026 (60 fps): no máximo 0,1 s de física acumulada por quadro (era 0,33: espiral de travada)
            Application.targetFrameRate = Application.platform == RuntimePlatform.Android ? 60 : -1;
            IniciarPercursoSePedido();   // 04/11/2026: -percurso = teste de desempenho repetível (JogoPercurso.cs)
            if (NoQuarto) SistemasDoQuarto();   // 06/11/2026 (PP): dia/noite, sons e câmera/jogador do GTA4, como na cidade
            // 05/11/2026 (agente FF): partes do Jogo.Start no Player.log ([Ativacao] sistema Jogo.Start.<parte>, só ≥ 15 ms)
            float tParte = Time.realtimeSinceStartup;
            void Parte(string nome) { float agora = Time.realtimeSinceStartup; MedidorAtivacao.Sistema("Jogo.Start." + nome, (agora - tParte) * 1000f); tParte = agora; }
            // (RevisaoVisual.Aplicar, 30/09: repintava escadas e campo com cores chapadas e achatava a grama — desligado)
            var m = JObject.Parse(manifesto.text);
            var pontos = (JObject)m["pontos"];
            spawn = Pos(pontos["spawn"]);
            // 06/11/2026 (PP): na cena do quarto não há cidade embaixo do ponto de nascer: o jogador espera no chão do quarto
            if (NoQuarto && EntradaDoQuarto() is Vector3 entradaQuarto) spawn = entradaQuarto;
            praca = Pos(pontos["praca"]);
            digoPos = Pos(pontos["digo"]);
            birutaPos = Pos(pontos["windsock"]);

            entrada = new Entrada();
            rig = new CameraRig(Camera.main);

            // ------------------------------------------------ jogador
            var jgo = GameObject.Find("Jogador");
            jogador = jgo.GetComponent<Jogador>() ?? jgo.AddComponent<Jogador>();
            RemoverModeloLegadoDoPlayer();
            jogador.Configurar();
            if (jgo.GetComponent<EscadaMaoControle>() == null) jgo.AddComponent<EscadaMaoControle>();   // escada de agarrar
            if (jgo.GetComponent<EscaladaLaje>() == null) jgo.AddComponent<EscaladaLaje>();               // laje de um andar (05/10)
            if (jgo.GetComponent<Rolamento>() == null) jgo.AddComponent<Rolamento>();                     // rolar (05/10)
            if (jgo.GetComponent<Afundar>() == null) jgo.AddComponent<Afundar>();                         // afundar nadando (06/10)
            if (jgo.GetComponent<Mergulho>() == null) jgo.AddComponent<Mergulho>();                       // mergulho: borda, submerso, subir (06/10)
            if (Camera.main != null && Camera.main.GetComponent<VisualSubmerso>() == null) Camera.main.gameObject.AddComponent<VisualSubmerso>();   // câmera e névoa embaixo d'água (06/10)
            if (jgo.GetComponent<Golpes>() == null) jgo.AddComponent<Golpes>();                           // socos (05/10)
            planador = jgo.GetComponent<Planador>() ?? jgo.AddComponent<Planador>();                     // planar com a pipa (05/10)
            pedalar = jgo.GetComponent<Pedalar>() ?? jgo.AddComponent<Pedalar>();                        // andar de bike (05/10)
            skate = jgo.GetComponent<Skate>() ?? jgo.AddComponent<Skate>();                              // andar de skate (14/10)
            carregarSkate = jgo.GetComponent<SkateCarregar>() ?? jgo.AddComponent<SkateCarregar>();      // pegar/carregar/largar o skate (16/10)
            empurrarBike = jgo.GetComponent<BikeEmpurrar>() ?? jgo.AddComponent<BikeEmpurrar>();        // empurrar a bike pelo guidão (16/10)
            basquete = jgo.GetComponent<Basquete>() ?? jgo.AddComponent<Basquete>(); LigarBasquete();   // basquete na quadra (16/10)
            jogador.Teleportar(spawn);
            Parte("jogador");

            // ------------------------------------------------ pipa e rival
            pipa = new Pipa(vento, Color.white) { linhaNaMaoAoCortar = true };   // 12/12/2026 (T1): a linha da mão fica na mão no corte
            // 08/12/2026 (Eduardo, vídeo 09.50.59: dando linha e desbicando "ela está rodando, não é pra fazer isso"): a pipa do jogador não
            // roda sozinha com a linha frouxa (autoSpin); quem vira o bico é o mouse
            pipa.autoSpin = false;
            // 29/10/2026 (item 6): era 4,5 cm e brilho 1,0 (entrava no joelho do bloom e engrossava). Agora 1,2 cm (a das crianças
            // é 2 cm, escura), ciano um pouco menos claro (sem halo do bloom) e 1,2 px na tela do começo ao fim (fina embaixo, visível longe).
            // 11/11/2026 (item 5): diâmetro físico 0,8 mm (era 1,2 cm; o trecho carretel → mão copiava e ficava grosso perto da câmera)
            pipa.SetCorLinha(new Color(0.10f, 0.80f, 0.85f, 1f), Pipa.DIAMETRO_LINHA);
            pipa.LinhaPx = Pipa.LINHA_PX;   // 18/11/2026 (T2, "minha linha está muito grossa"): era 1,2 px → 1 px do render interno
            pipa.AlfaMinLinha = 0.7f;        // 18/11/2026 (T2): a do jogador clareia longe, mas não some
            var digo = GameObject.Find("Digo");
            // 01/12/2026 (Eduardo, Modo Online): o online não tem a história do Digo — ele não entra como personagem de missão (fica
            // desligado; sem npcDigo, a Missao e o resto do jogo seguem sem ele, como já seguem quando ele falta)
            // 13/12/2026 (T7, Eduardo: "o digo fica só na porra da praça do vento"): no online ele também existe, só como NPC da praça
            // (JogoDigoPraca.cs); sem missão, marcador nem HUD, igual aos outros moradores que já aparecem no online
            if (digo != null)
            {
                npcDigo = digo.GetComponent<Personagem>();
                digo.layer = Tri.CamadaMoradores;
                CorpoParado(digo, 0.3f, 0.55f);
                // 30/10/2026: Digo novo aprovado (corpo Genies + cabeça, roupa do dia); o modelo antigo fica de motor, invisível
                if (digo.GetComponent<Avatares.DigoNovoVisual>() == null) digo.AddComponent<Avatares.DigoNovoVisual>();
            }
            var rivalGo = GameObject.Find("Rival");
            if (rivalGo != null) rivalGo.SetActive(false); // na demo quem disputa é o Digo
            if (false)
            {
                rivalGo.layer = Tri.CamadaMoradores;
                CorpoParado(rivalGo, 0.3f, 0.55f);
                var rk = new Pipa(vento, new Color(0.9f, 0.22f, 0.27f));
                rival = new Rival(rivalGo.GetComponent<Personagem>(), rk, vento) { aggression = rivalAgressividade };
            }

            Parte("pipa e Digo");
            // ------------------------------------------------ moradores
            int seed = 7;
            float Rand() { seed = (int)((seed * 16807L) % 2147483647L); return seed / 2147483647f; }
            var grupoObjetos = new GameObject("ObjetosMoradores").transform;
            foreach (var info in FindObjectsByType<MoradorInfo>(FindObjectsSortMode.None))
            {
                var mo = info.gameObject.AddComponent<Morador>();
                mo.Configurar(Rand);
                info.gameObject.AddComponent<AndarGenies>(); // caminhada do Blender no avatar Genies
                moradores.Add(mo);
                foreach (var prop in info.props)
                {
                    GameObject modelo = prop == "amarelinha_chao" ? Objetos.Amarelinha(amarelinha) : InstanciarObjeto(prop);
                    var preso = Objetos.Prender(mo, prop, modelo, grupoObjetos);
                    if (preso != null) mo.props.Add(preso);
                }
                mo.SincronizarVisual();
            }

            Parte("moradores");
            // 06/11/2026 (agente JJ, quadro da ativação de 2,9 s na build 05/11g): jogador, câmera, pipa, Digo e moradores ficam
            // aqui, no quadro da ativação (os outros sistemas da cidade os procuram no Start/1º Update deles). O resto (ambiente,
            // interface/GPS e IniciarDemo, ~470 ms na build) vai para a FilaCarga, na frente dela, um pedaço por quadro, por baixo da
            // tela de carregamento do menu leve (TelaAbertura espera MontandoInicio). Mesma ordem de antes; o Update do Jogo só liga
            // quando tudo existe (logo antes do IniciarDemo, como antes). Com -sem-fila-carga roda tudo aqui, como antes.
            // Sem a tela do menu leve na frente (Play direto na cidade no editor, "Começar de novo" de dentro da cidade) o resto roda
            // aqui mesmo, como antes: a cidade não pode aparecer sem menu/tela de carregamento nos quadros seguintes.
            montando = this;
            var resto = RestoDoStart(pontos);
            if (!Demo.TelaAbertura.CobrindoCidade || FilaCarga.EntradaComoAntes) { while (resto.MoveNext()) { } return; }
            enabled = false;
            FilaCarga.PedirPrimeiro(this, "Jogo.Start.resto", resto);
            MedidorAtivacao.Marcar("Jogo.Start (parte do quadro da ativação: jogador, Digo, moradores)");
        }

        static Jogo montando;
        /// <summary>
        /// 06/11/2026 (agente JJ): true enquanto o resto do <see cref="Start"/> (ambiente, interface/GPS, IniciarDemo) ainda está na
        /// <see cref="FilaCarga"/>. A tela de carregamento do menu leve (TelaAbertura) fica na frente até isto virar false — a tela
        /// de carregamento da cidade (IniciarDemo) já está montada então.
        /// </summary>
        public static bool MontandoInicio => montando != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarMontando() => montando = null;

        /// <summary>Resto do <see cref="Start"/> em pedaços (cada <c>yield return null</c> pode virar um quadro novo da FilaCarga).</summary>
        System.Collections.IEnumerator RestoDoStart(JObject pontos)
        {
            float tParte = Time.realtimeSinceStartup;
            void Parte(string nome) { float agora = Time.realtimeSinceStartup; MedidorAtivacao.Sistema("Jogo.Start." + nome, (agora - tParte) * 1000f); tParte = agora; }
            // ------------------------------------------------ ambiente
            panorama = GameObject.Find("Panorama")?.transform;
            if (panorama != null) panorama.gameObject.layer = Tri.CamadaPanorama;
            ConstruirBiruta();
            ConstruirBeacon();
            if (!NoQuarto) gameObject.AddComponent<AnimaisCidade>(); // cães de rua (kit Bublisher, 05/10); no quarto do Prólogo não há rua

            Parte("ambiente");
            yield return null;
            tParte = Time.realtimeSinceStartup;
            // ------------------------------------------------ interface
            hud = gameObject.AddComponent<HudUI>();
            hud.Configurar(entrada);
            hud.aoLimparToque = LimparFilaToque;
            hud.SetPodeEmpinar(!NoQuarto); // o quarto é ambiente de personalização/inventário; não oferece opção de soltar pipa
            rotulos = gameObject.AddComponent<RotulosMundo>();
            rotulos.Configurar(hud.canvas);
            metrosPipa = gameObject.AddComponent<UI.MetrosPipa>();
            metrosPipa.Configurar(hud.canvas);
            // Reelo City inteira (Vila + 5 bairros, 05/10/2026): Unity x -210..962, z -140..615 (x do Three = -x da Unity)
            foto = new FotoAerea(-1030, 235, -330, 615, 4096, transform);   // 07/10: malha viária nova (perimetral até x 1025); 08/10: até z −330 (lago da cidade)
            var pois = new List<GpsMapa.Poi>();
            foreach (JObject p in (JArray)pontos["pois"]) pois.Add(new GpsMapa.Poi { id = (string)p["id"], nome = (string)p["name"], tipo = (string)p["tipo"], pos = Pos(p["pos"]) });
            var sprites = new Dictionary<string, Sprite>();
            foreach (var t in icones) if (t != null) sprites[t.name] = UIUtil.SpriteDe(t);
            gps = gameObject.AddComponent<GpsMapa>();
            gps.Configurar(hud.canvas, foto, pois, AlturaChao, sprites);
            gps.aoMudarRota = AoMudarRota;
            mapCaptureAt = 1f;
            Parte("interface e GPS");
            yield return null;
            tParte = Time.realtimeSinceStartup;
            enabled = true;   // o Update volta junto com o IniciarDemo (no mesmo quadro, como antes)
            try { IniciarDemo(); }
            finally { if (montando == this) montando = null; }
            Parte("IniciarDemo");
        }

        static Vector3 Pos(JToken t) => new Vector3(-(float)t[0], (float)t[1], (float)t[2]);

        GameObject InstanciarObjeto(string prop)
        {
            GameObject prefab = prop == "vassoura" ? prefabVassoura : prop == "lata" ? prefabLata : prop == "celular" ? prefabCelular : prop == "banquinho" ? prefabCadeira : null;
            if (prefab == null) return null;
            var go = Instantiate(prefab);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
            return go;
        }

        /// <summary>Corpo parado (cápsula) para personagens que não andam: não dá para atravessá-los.</summary>
        static void CorpoParado(GameObject go, float raio, float meiaAltura)
        {
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = raio;
            c.height = 2f * (meiaAltura + raio);
            c.center = new Vector3(0, meiaAltura + raio, 0);
        }

        /// <summary>
        /// 06/11/2026 (agente WW): o mesmo esconder do <see cref="ConstruirBiruta"/> numa cena de setor perto que acabou de chegar —
        /// só nas cenas da célula da biruta e das 8 vizinhas (Perto_x_y, células de StreamingSetores.Anel m).
        /// </summary>
        void EsconderBirutaEstatica(UnityEngine.SceneManagement.Scene s)
        {
            if (!s.IsValid() || !s.isLoaded) return;
            float cel = Mathf.Max(1f, Mundo.StreamingSetores.Anel);
            int bx = Mathf.FloorToInt(birutaPos.x / cel), bz = Mathf.FloorToInt(birutaPos.z / cel);
            bool perto = false;
            for (int dx = -1; dx <= 1 && !perto; dx++)
                for (int dz = -1; dz <= 1 && !perto; dz++)
                    if (s.name == $"Perto_{bx + dx}_{bz + dz}") perto = true;
            if (!perto) return;
            foreach (var raiz in s.GetRootGameObjects())
                foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>())
                {
                    var c = r.bounds.center;
                    if (r.gameObject.isStatic && Mathf.Abs(c.x - birutaPos.x) < 1.2f && Mathf.Abs(c.z - birutaPos.z) < 1.2f && c.y - birutaPos.y < 7f && r.bounds.size.y < 7f && r.bounds.size.x < 3f)
                        r.enabled = false;
                }
        }

        void ConstruirBiruta()
        {
            // esconde a biruta estática exportada (mastro e cone perto do ponto)
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var c = r.bounds.center;
                if (r.gameObject.isStatic && Mathf.Abs(c.x - birutaPos.x) < 1.2f && Mathf.Abs(c.z - birutaPos.z) < 1.2f && c.y - birutaPos.y < 7f && r.bounds.size.y < 7f && r.bounds.size.x < 3f)
                    r.enabled = false;
            }
            // 06/11/2026 (agente WW): a biruta estática pode chegar depois, com a célula dela (cena de setor perto): esconde na chegada
            Mundo.ObjetosSetor.AoCarregarCena(this, EsconderBirutaEstatica);
            var g = new GameObject("Biruta");
            g.transform.position = birutaPos;
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(g.transform, false);
            pole.transform.localScale = new Vector3(0.16f, 3f, 0.16f);
            pole.transform.localPosition = new Vector3(0, 3, 0);
            pole.GetComponent<MeshRenderer>().material = Pipa.MaterialLit(new Color(0.87f, 0.87f, 0.87f), 0.3f);
            biruta = new GameObject("pivo").transform;
            biruta.SetParent(g.transform, false);
            biruta.localPosition = new Vector3(0, 5.9f, 0);
            var sock = new GameObject("cone");
            sock.transform.SetParent(biruta, false);
            sock.AddComponent<MeshFilter>().mesh = Cone(0.35f, 1.8f, 12);
            sock.AddComponent<MeshRenderer>().material = Pipa.MaterialLit(new Color(1f, 0.48f, 0.15f), 0.3f);
        }

        static Mesh Cone(float r, float h, int seg)
        {
            var m = new Mesh();
            var v = new List<Vector3>();
            var tr = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)); // base em z=0
                v.Add(new Vector3(0, 0, h)); // ponta em +Z
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = i * 2 + 2;
                tr.Add(a); tr.Add(b); tr.Add(a + 1);
            }
            m.SetVertices(v);
            m.SetTriangles(tr, 0);
            m.RecalculateNormals();
            return m;
        }

        void ConstruirBeacon()
        {
            var g = new GameObject("Beacon");
            var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(col.GetComponent<Collider>());
            col.transform.SetParent(g.transform, false);
            col.transform.localScale = new Vector3(0.44f, 30f, 0.44f);
            col.transform.localPosition = new Vector3(0, 30, 0);
            var mc = MaterialAditivo(new Color(1f, 0.82f, 0.4f, 0.22f));
            col.GetComponent<MeshRenderer>().material = mc;
            var anel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(anel.GetComponent<Collider>());
            anel.transform.SetParent(g.transform, false);
            anel.transform.localRotation = Quaternion.Euler(90, 0, 0);
            anel.transform.localPosition = new Vector3(0, 0.08f, 0);
            anel.transform.localScale = Vector3.one * 2.3f;
            beaconAnelMat = MaterialAditivo(new Color(1f, 0.82f, 0.4f, 0.6f));
            beaconAnelMat.SetTexture("_BaseMap", AnelTextura());
            anel.GetComponent<MeshRenderer>().material = beaconAnelMat;
            beaconAnel = anel.transform;
            beacon = g.transform;
            g.SetActive(false);
        }

        static Texture2D AnelTextura()
        {
            var t = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var px = new Color[128 * 128];
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 64f;
                px[y * 128 + x] = d > 0.78f && d < 1f ? Color.white : Color.clear;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static Material MaterialAditivo(Color c) => MateriaisBase.Unlit(c, true, true);

        // ==================================================================== laço
        // 20/10/2026: marcadores do Profiler (só medem) — onde vão os ms do Jogo.Update
        static readonly Unity.Profiling.ProfilerMarker PM_PassosFixos = new Unity.Profiling.ProfilerMarker("PV.PassosFixos");
        static readonly Unity.Profiling.ProfilerMarker PM_Camera = new Unity.Profiling.ProfilerMarker("PV.Camera");
        static readonly Unity.Profiling.ProfilerMarker PM_PosePipa = new Unity.Profiling.ProfilerMarker("PV.PosePipa");
        static readonly Unity.Profiling.ProfilerMarker PM_JogadorAnimar = new Unity.Profiling.ProfilerMarker("PV.JogadorAnimar");
        static readonly Unity.Profiling.ProfilerMarker PM_DemoQuadro = new Unity.Profiling.ProfilerMarker("PV.DemoQuadro");
        static readonly Unity.Profiling.ProfilerMarker PM_MoradoresAtualizar = new Unity.Profiling.ProfilerMarker("PV.MoradoresAtualizar");
        static readonly Unity.Profiling.ProfilerMarker PM_Ambiente = new Unity.Profiling.ProfilerMarker("PV.Ambiente");
        static readonly Unity.Profiling.ProfilerMarker PM_Hud = new Unity.Profiling.ProfilerMarker("PV.Hud");
        static readonly Unity.Profiling.ProfilerMarker PM_Mapa = new Unity.Profiling.ProfilerMarker("PV.Mapa");
        static readonly Unity.Profiling.ProfilerMarker PM_Atalhos = new Unity.Profiling.ProfilerMarker("PV.Atalhos");
        static readonly Unity.Profiling.ProfilerMarker PM_Manobras = new Unity.Profiling.ProfilerMarker("PV.Manobras");
        static readonly Unity.Profiling.ProfilerMarker PM_DepoisEntrada = new Unity.Profiling.ProfilerMarker("PV.DepoisEntrada");
        static readonly Unity.Profiling.ProfilerMarker PM_JogadorFixo = new Unity.Profiling.ProfilerMarker("PV.JogadorFixo");
        static readonly Unity.Profiling.ProfilerMarker PM_EmpinadoresFixo = new Unity.Profiling.ProfilerMarker("PV.EmpinadoresFixo");
        static readonly Unity.Profiling.ProfilerMarker PM_MoradoresFixo = new Unity.Profiling.ProfilerMarker("PV.MoradoresFixo");
        static readonly Unity.Profiling.ProfilerMarker PM_MoradoresVisual = new Unity.Profiling.ProfilerMarker("PV.MoradoresVisual");
        static readonly Unity.Profiling.ProfilerMarker PM_PipaJogador = new Unity.Profiling.ProfilerMarker("PV.PipaJogador");
        static readonly Unity.Profiling.ProfilerMarker PM_Vento = new Unity.Profiling.ProfilerMarker("PV.Vento");

        void LimparFilaToque()
        {
            jumpQueued = rolarQueued = socoQueued = chuteQueued = mergulharQueued = false;
            puxoesEspaco = 0;
            if (pedalar != null) pedalar.pular = false;
            if (skate != null) skate.pular = false;
            if (pipa != null) pipa.RecolhendoTrecho = false;
        }

        bool toqueBloqueado;
        int quadroToque = -1;
        EstadoPipa faseToque;

        void SincronizarComandos()
        {
            if (!entrada.touchMode || hud == null || pipa == null || gps == null) return;
            bool bloquear = tela != TelaDemo.Jogo || gps.open || inventario.Aberto || dialogo.Ativo ||
                escolhendoManobra || guardaRoupaAberto || Historia.EscolhaUI.AlgumaAtiva || EmCena || emTransicao || voltandoAoMenu || TelaCobertaAgora();
            hud.planando = planador != null && planador.Ativo;
            hud.impedirPipa = NoQuarto || DentroDeLoja || LojaVitrineRodas.JogadorDentro ||
                hud.planando || (pedalar != null && pedalar.Ativo) || (skate != null && skate.Ativo);
            if (bloquear != toqueBloqueado || pipa.state != faseToque || quadroToque != Time.frameCount)
            {
                toqueBloqueado = bloquear;
                faseToque = pipa.state;
                quadroToque = Time.frameCount;
                hud.SincronizarToque(bloquear, faseToque, gps.ReservaToque());
            }
        }

        void Update()
        {
            try { QuadroJogo(); }
            finally { entrada.FimDoQuadro(); }
        }

        void QuadroJogo()
        {
            SincronizarComandos();
            AtualizarGrupoCidade();
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (entrada.pointerLocked || entrada.touchMode) everLocked = true;
            bool travouAgora = false;                                   // o clique que só trava o mouse não vale como ação
            if (!entrada.pointerLocked && !entrada.touchMode && UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame && PodeTravarMouse())
            { entrada.TravarMouse(); travouAgora = true; }

            entrada.SegurandoLinha = pipa != null && pipa.TemTrechoMao;   // 12/12/2026 (T1)
            entrada.Ler(dt, empinando);
            var a = entrada.acoes;
            if (DemoAntesDoJogo(dt)) return;
            SincronizarComandos();
            if (a.mapToggle) AlternarMapa();
            if (gps.open)
            {
                gps.MoverCursor(entrada.padStick.x * dt * 0.6f, -entrada.padStick.y * dt * 0.6f);
                if (entrada.PadPressionado(0)) gps.CursorConfirmar();
                if (entrada.PadPressionado(2)) gps.Limpar();
                if (entrada.PadPressionado(1) || entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Escape)) AlternarMapa();
                entrada.Neutralizar();
            }
            if (pedalar != null) { pedalar.frente = Pedalar.FrenteTeste ?? a.moveY; pedalar.lado = Pedalar.LadoTeste ?? a.moveX; pedalar.correr = a.run; if (a.jump) pedalar.pular = true;
                pedalar.empinar = (entrada.Tecla(UnityEngine.InputSystem.Key.C) || entrada.Tecla(UnityEngine.InputSystem.Key.LeftCtrl)) && PipaVerse.Demo.Bike.Equipada(estado.bike, "wheelie") || WheelieSegurado(); }   // 17/10: ou a tecla da vaga do Empinar (JogoManobras; 20/10/2026: Q E R T)   // empinar ocupa uma das 4 vagas (Bíblia P1)   // C segurado = empinar (14/10)
            if (skate != null) { skate.frente = Skate.FrenteTeste ?? a.moveY; skate.lado = Skate.LadoTeste ?? a.moveX; skate.correr = a.run; if (a.jump) skate.pular = true; }
            // 20/10/2026: as 4 vagas do skate saíram das teclas 1–4; agora Q E R T em AtualizarManobras (JogoManobras.cs → skate.vaga)
            PM_Atalhos.Begin();
            Atalhos();
            PM_Atalhos.End();
            PM_Manobras.Begin();
            AtualizarManobras();   // 17/10/2026: botões de manobra em cima do minimapa (JogoManobras.cs)
            PM_Manobras.End();
            PM_DepoisEntrada.Begin();
            DemoDepoisDaEntrada();
            SincronizarComandos();
            PM_DepoisEntrada.End();

            rig.AplicarMouse(a.lookDX, a.lookDY);
            if (entrada.wheel != 0f) rig.Zoom(entrada.wheel);
            if (a.jump && !EsporteControla) jumpQueued = true;                  // na quadra o Espaço é do basquete (toco/rebote)
            if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.C) || entrada.TeclaPressionada(UnityEngine.InputSystem.Key.LeftCtrl) || entrada.PadPressionado(1)) { if (!EsporteControla) rolarQueued = true; }
            // nadando: clique esquerdo (com o mouse já travado) ou botão 1 do controle = mergulhar (afundar, 06/10)
            // em pé na quina de frente para água funda, ou andando dentro do lago: o mesmo clique faz o mergulho de cabeça
            if (jogador != null && !gps.open && !empinando &&
                ((entrada.pointerLocked && !travouAgora && UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame) || entrada.PadPressionado(1)) &&
                (jogador.Nadando || (jogador.GetComponent<Mergulho>() is Mergulho mgb && mgb.PodeMergulharEmPe())))
                mergulharQueued = true;
            if (!gps.open && !EsporteControla && (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.G) || entrada.PadPressionado(2))) socoQueued = true;
            if (!gps.open && !EsporteControla && (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.B) || entrada.PadPressionado(3))) chuteQueued = true;
            // clique esquerdo = SOCOS (07/10/2026): jab → direto → gancho → uppercut (Golpes.Bater).
            // Fica de fora tudo que já usa o clique: pipa (empinando, no ar, caída ou recolhendo), planador, bike, água
            // (nadar/mergulhar) e o clique que só trava o mouse.
            // 02/12/2026 (lote 02/12, item 10 — Eduardo: "nao da de socar quando to em cima do skate"): em cima do skate o clique soca
            // (só tronco e braços, Golpes.ProximoSkate), menos no meio de manobra (ollie, grind, manual).
            bool socoSkate = skate != null && skate.Ativo;
            if (jogador != null && !gps.open && !empinando && !pipa.Active && !(planador != null && planador.Ativo) &&
                !(pedalar != null && pedalar.Ativo) && !jogador.Nadando && !mergulharQueued && !DentroDeLoja && !EsporteControla &&
                entrada.pointerLocked && !travouAgora && (socoSkate ? !skate.EmManobra : jogador.grounded) &&
                UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame &&
                jogador.GetComponent<Golpes>() is Golpes golpesClique)
                golpesClique.Bater();
            // clique DIREITO = CHUTES (07/10/2026): circular → teep → joelhada (Golpes.Chutar). Mesmas exceções do clique
            // esquerdo; com a pipa no ar o direito continua dando linha (Entrada.release).
            if (jogador != null && !gps.open && !empinando && !pipa.Active && !(planador != null && planador.Ativo) &&
                !(pedalar != null && pedalar.Ativo) && !(skate != null && skate.Ativo) && !jogador.Nadando && !DentroDeLoja && !EsporteControla &&
                entrada.pointerLocked && !travouAgora && jogador.grounded &&
                UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.rightButton.wasPressedThisFrame &&
                jogador.GetComponent<Golpes>() is Golpes golpesChute)
                golpesChute.Chutar();

            accumulator += dt;
            int steps = 0;
            PM_PassosFixos.Begin();
            while (accumulator >= FIXED_DT && steps < MAX_STEPS)
            {
                PassoFixo(FIXED_DT);
                if (entrada.touchMode && faseToque != pipa.state) SincronizarComandos();
                accumulator -= FIXED_DT;
                steps++;
            }
            PM_PassosFixos.End();
            if (steps == MAX_STEPS) accumulator = 0f;
            if (steps > 0 && moradoresLigados && Mundo.OrcamentoVideo.AndroidLeve)
                SincronizarMoradores();
            pipa.Apresentar(accumulator / FIXED_DT, jogador.Posicao, jogador.PosicaoMao());   // a folga usa corpo e mão interpolados do jogador

            var ks = pipa.state;
            // 18/11 (T2): a câmera segue a pipa que se vê. 06/12/2026 (item 2a): recolhendo também — antes a câmera congelava no F e a pipa
            // saía do quadro; agora a 3ª e a 1ª pessoa seguem a pipa até ela chegar à mão
            Vector3? focus = ks == EstadoPipa.Voando || ks == EstadoPipa.Caida || ks == EstadoPipa.Cortada || ks == EstadoPipa.Recolhendo ? pipa.PosicaoVista : (Vector3?)null;
            JogabilidadePipa(dt);   // 26/11/2026 (T04): primeira pessoa ao soltar, voo/linha novos, mãos e carretel (JogoPipaJogabilidade.cs)
            PM_Camera.Begin();
            // 03/11/2026: primeira pessoa nos olhos do avatar (medidos no LateUpdate dele, no espaço do jogador)
            rig.olhoPrimeiraPessoa = avatarJogador != null && avatarJogador.Pronto && avatarJogador.OlhoLocal.HasValue
                ? jogador.transform.TransformPoint(avatarJogador.OlhoLocal.Value) : (Vector3?)null;
            var ajCam = AjustesPipaJogador.Atual;   // 06/12/2026 (item 1): pipa sempre dentro do quadro na 3ª pessoa
            if (ajCam != null) { rig.margemPipaTela3P = ajCam.margemPipaTela3P; rig.pitchMaxPipa3P = ajCam.pitchMaxPipa3P; rig.taxaQuadroPipa3P = ajCam.taxaQuadroPipa3P; }
            rig.Update(dt, jogador.Posicao, focus);
            PM_Camera.End();
            LogCamera3P(dt, focus);
            CameraCena(dt);
            // Visibilidade do único corpo do player, incluindo primeira pessoa.
            // 16/10/2026: com a criação aberta (espelho/guarda-roupa do prólogo, que é em primeira pessoa) o corpo aparece sempre —
            // antes a prévia mostrava só a mochila e os controles pareciam não mudar nada
            bool corpoVisivel = cenaLoja != null || !rig.primeiraPessoa || tela == TelaDemo.Criacao;
            if (avatarJogador != null && avatarJogador.Pronto)
            {
                // 03/11/2026 (primeira pessoa com braços): o avatar fica SEMPRE visível; em primeira pessoa só a cabeça (cabelo,
                // chapéu, óculos, olhos) sai da câmera e continua fazendo sombra
                avatarJogador.Visivel(true);
                // 01/12/2026 (bug 9, Eduardo: "o avatar não pode ficar sem cabeça"; b20, trazido da PipaVerse-Web em 02/12): a foto e o
                // carretel do Prólogo são vistos por cima do ombro (3ª pessoa, JogoPrologo.CameraOmbro): a cabeça não some mais nessas
                // cenas (era o BUG2 de 28/11, com a câmera nos olhos). No quarto do Prólogo não há 1ª pessoa (JogoPrologo.TerceiraPessoaNoQuarto)
                avatarJogador.EsconderCabeca(!corpoVisivel);
            }
            else jogador.Visivel(corpoVisivel);
            if (planador != null) { planador.podePlanar = !empinando && !pipa.InWorld && !DentroDeLoja && !(pedalar != null && pedalar.Ativo) && !(skate != null && skate.Ativo); planador.corVela = pipa.CorVela; planador.materialVela = pipa.MaterialAtual; planador.corRabiolaA = pipa.CorRabiolaA; planador.corRabiolaB = pipa.CorRabiolaB; planador.vento = vento; planador.frente = a.moveY; planador.lado = a.moveX; }
            PM_PosePipa.Begin();
            PosePipa(dt);
            PM_PosePipa.End();
            PM_JogadorAnimar.Begin();
            jogador.Animar(dt, AcaoPipa(), focus);
            PM_JogadorAnimar.End();
            if (missao == null || missao.fase == Demo.Missao.Fase.Inativa) AtualizarDigo(dt);
            PM_DemoQuadro.Begin();
            DemoQuadro(dt);
            PM_DemoQuadro.End();
            AtualizarDicaCorrer(dt);   // 11/11/2026: dica "Segure Shift para correr" (JogoDicaCorrer.cs)
            PM_MoradoresAtualizar.Begin();
            if (moradoresLigados && moradores.Count > 0)
            {
                var cameraMoradores = rig.camera.transform.position;
                var jogadorMoradores = jogador.Posicao;
                foreach (var mo in moradores) mo.Atualizar(dt, cameraMoradores, jogadorMoradores);
            }
            PM_MoradoresAtualizar.End();

            PM_Ambiente.Begin();
            AtualizarAmbiente();
            PM_Ambiente.End();
            PM_Hud.Begin();
            SincronizarComandos();
            AtualizarHud();
            PM_Hud.End();
            PM_Mapa.Begin();
            AtualizarMapa(dt);
            PM_Mapa.End();
            // 04/11/2026 (etapa 3): a pipa no ar (mesmo cruzando para outro bairro) e o destino do GPS mantêm a cidade com detalhe em volta
            if (pipa != null && pipa.InWorld) Mundo.StreamingSetores.Fixar(pipa, pipa.position, 40f);
            if (gps != null && gps.Alvo.HasValue) Mundo.StreamingSetores.Fixar(gps, gps.Alvo.Value, 40f);
        }

        void SincronizarMoradores()
        {
            PM_MoradoresVisual.Begin();
            foreach (var mo in moradores) mo.SincronizarVisual();
            PM_MoradoresVisual.End();
        }

        void PassoFixo(float dt)
        {
            var a = entrada.acoes;
            PM_Vento.Begin();
            vento.Update(dt);
            PM_Vento.End();

            intent.dir = Vector3.zero;
            intent.faceYaw = null;
            intent.jump = false;
            intent.pularSegurando = false;
            intent.rolar = false;
            intent.soco = false;
            intent.chute = false;
            intent.mergulhar = false;
            intent.run = false;
            intent.frente = 0f;
            if (!empinando)
            {
                var md = rig.Frente() * a.moveY + rig.Direita() * a.moveX;
                if (md.sqrMagnitude > 1f) md.Normalize();
                intent.dir = md;
                intent.run = a.run;
                intent.frente = a.moveY;   // 01/12/2026: escada de agarrar (W sobe, S desce, qualquer câmera) — EscadasMao.cs
                intent.jump = jumpQueued;
                intent.pularSegurando = a.pularSegurado && !EsporteControla;   // 09/12/2026: 2º toque segurado no ar = planador
                intent.rolar = rolarQueued;
                intent.soco = socoQueued;
                intent.chute = chuteQueued;
                intent.mergulhar = mergulharQueued;
                // 02/12/2026 (lote 01/12, item 1): em 1ª pessoa sem pipa o corpo vira JUNTO COM A CÂMERA (padrão de 1ª pessoa): os
                // braços da corrida ficam sempre na frente da câmera e o olho (0,11 m à frente do corpo) no lugar certo
                if (rig.primeiraPessoa && tela == TelaDemo.Jogo && cenaLoja == null && !jogador.Nadando && !jogador.EscadaCalculada
                    && !(pedalar != null && pedalar.Ativo) && !(skate != null && skate.Ativo) && !(planador != null && planador.Ativo))
                    intent.faceYaw = Tri.YawDe(rig.Frente());
            }
            // recolhendo: o corpo fica parado girando a manivela (a pipa passa por cima da cabeça e não pode girá-lo)
            else if (pipa.Active && pipa.state != EstadoPipa.Recolhendo)
            {
                // 03/11/2026 (Eduardo: "o WASD precisa fazer ele andar empinando a pipa"): WASD anda pela câmera (que segue a pipa:
                // W = para a pipa, S = para trás dando tensão); sem correr nem pular. Andando, o corpo vira para onde anda (as pernas
                // da caminhada nunca escorregam) e a mão da linha vai para o lado da pipa (Jogo.PosePipa); parado, vira para a pipa.
                var md = rig.Frente() * a.moveY + rig.Direita() * a.moveX;
                if (md.sqrMagnitude > 1f) md.Normalize();
                intent.dir = md;
                if (md.sqrMagnitude < 0.0004f)
                {
                    var d = pipa.position - jogador.Posicao;
                    intent.faceYaw = Tri.YawDe(new Vector3(d.x, 0f, d.z));
                }
            }
            jogador.comPipaNoAr = empinando && pipa.Active;
            if (DirTeste.HasValue) { intent.dir = DirTeste.Value; intent.run = CorrerTeste; if (PularTeste) { intent.jump = true; PularTeste = false; } }
            if (PularSegurandoTeste.HasValue) intent.pularSegurando = PularSegurandoTeste.Value;
            if (RolarTeste) { intent.rolar = true; RolarTeste = false; }
            if (SocoTeste) { intent.soco = true; SocoTeste = false; }
            if (ChuteTeste) { intent.chute = true; ChuteTeste = false; }
            if (MergulharTeste) { intent.mergulhar = true; MergulharTeste = false; }
            // durante o soco o jogador fica congelado: o próximo toque vai direto para o Golpes (vira o cruzado)
            // 02/12/2026 (item 10): no skate o G / X do controle também soca (o passo a pé do Jogador não roda em cima do skate)
            if (intent.soco && jogador.GetComponent<Golpes>() is Golpes gs && (gs.Ativo || (skate != null && skate.Ativo && !skate.EmManobra))) gs.Socar();
            jumpQueued = false; rolarQueued = false; socoQueued = false; chuteQueued = false; mergulharQueued = false;

            EscadaMaoControle.intencao = intent;
            jogador.semPulo = SemPuloNoQuarto;   // 11/11/2026 (item 10): sem pulo/escalada no quarto (JogoQuarto)
            PM_JogadorFixo.Begin();
            jogador.PassoFixo(dt, intent);
            PM_JogadorFixo.End();
            PM_EmpinadoresFixo.Begin();
            missao?.PassoFixo(dt);
            PM_EmpinadoresFixo.End();
            if (moradoresLigados)
            {
                PM_MoradoresFixo.Begin();
                var posMoradores = jogador.Posicao;
                foreach (var mo in moradores) mo.PassoFixo(dt, posMoradores);
                PM_MoradoresFixo.End();
                if (!Mundo.OrcamentoVideo.AndroidLeve) SincronizarMoradores();
            }

            // 13/10/2026 (Eduardo): Z recolhe a linha; o clique esquerdo só dá a puxada que baixa a pipa para cortar
            controles.pull = PuxarTeste ?? a.reel;
            controles.baixar = a.pull;
            controles.release = SoltarTeste ?? a.release;
            controles.steer = Mathf.Clamp(a.steer + maoLinha, -1f, 1f);
            controles.subir = Mathf.Clamp(a.subir + maoAltura, -1f, 1f);   // 10/12/2026: mouse vertical na puxada do Espaço
            // 07/12/2026 (combate de pipa, item 3.2): puxões do Espaço contados no Update vão para o passo da pipa
            controles.puxoes += puxoesEspaco; puxoesEspaco = 0;
            controles.maosNaLinha = espacoPipa != null && espacoPipa.CarretelNoChao;
            pipa.frequenciaPuxoes = espacoPipa != null ? espacoPipa.Frequencia : 0f;
            // curva fácil com a pipa longe: o bico vira mais rápido quanto mais linha (antes, longe, precisava arrastar muito o mouse)
            pipa.steerSpeed = GIRO_BICO * Mathf.Lerp(1.6f, 3.2f, Mathf.Clamp01(pipa.lineLength / pipa.maxLine));
            manobraPipa.Aplicar(dt, pipa, controles);   // 17/10/2026: manobra comprada — o roteiro dá os comandos (JogoManobras)
            if (PilotoTeste && pipa.Active && jogador.personagem != null)
            {
                if (pilotoTeste == null)
                {
                    // Rival's constructor labels its kite "Rival". The test pilot borrows the player's kite,
                    // so preserve its owner identity for combat logs, attribution, and UI while piloting it.
                    var dono = pipa.owner;
                    pilotoTeste = new Rival(jogador.personagem, pipa, vento) { aggression = 1f, assist = 10f };
                    pipa.owner = dono;
                }
                pilotoTeste.Update(dt, AlvoPilotoTeste);
                controles.subir = 0f; controles.pull = pilotoTeste.controls.pull; controles.baixar = false; controles.release = pilotoTeste.controls.release; controles.steer = pilotoTeste.controls.steer;
            }
            // item 5 (29/10/2026, PILOTO AUTOMATICO): a pipa do jogador se segura sozinha; a manobra e o piloto de teste comandam tudo
            pipa.automatico = !manobraPipa.Ativa && !(PilotoTeste && pilotoTeste != null);
            PM_PipaJogador.Begin();
            if (ModoJogo.Online && !NoQuarto && tela == TelaDemo.Jogo) grupoCidade?.voo?.Passo(pipa, controles, vento);
            pipa.Update(dt, jogador.PosicaoMao(), controles, jogador.Posicao);
            controles.puxoes = 0;   // 07/12/2026: puxão com a pipa fora do ar (guardada/cortada) não fica guardado para o próximo voo
            PM_PipaJogador.End();
            if (pipa.EnroscouEm > enroscouVisto) { enroscouVisto = pipa.EnroscouEm; if (!RodaSemPerdaDeCorte) AoEnroscarMinhaPipa(); }   // 30/10/2026: prendeu no poste/fio (09/12/2026: no tutorial/missões da roda da Vila relança ali mesmo)

            if (rival != null)
            {
                rival.contact = combate.EmContato(rival.kite);
                rival.Update(dt, pipa);
                rival.kite.Update(dt, rival.hand, rival.controls);
                foreach (var ev in combate.Update(dt, new[] { pipa, rival.kite }))
                {
                    if (!ev.corte || ev.loser == null) continue;
                    if (ev.loser == pipa)
                    {
                        hud.Toast("Cortaram sua pipa!", "ruim");
                        AoCortaremMinhaPipa();
                        rival.AoCortar(false);
                    }
                    else
                    {
                        RecompensaCorte();
                        hud.Toast($"Cortou! {TextoRecompensaCorte}", "bom");
                        rival.AoCortar(true);
                        jogador.personagem?.Tocar("comemorar");
                    }
                }
            }
            if (empinando && !pipa.Active) empinando = false;
        }

        // ---------------------------------------------------------------- pipa no ar: mão da linha e poses do Blender
        /// <summary>Mão da linha (-1 esquerda .. +1 direita): o movimento lateral do mouse a leva; parada, volta ao centro.</summary>
        float maoLinha, maoLinhaVista;
        /// <summary>10/12/2026 (Eduardo, áudio 12.48.31: "se eu mandar ela subir, jogar o mouse pra cima, ela tem que acompanhar"):
        /// altura pedida (−1 desce .. +1 sobe) na puxada do Espaço. Começa em 0 a cada puxada (diagonal leve para baixo), o mouse
        /// vertical a leva (mesma sensibilidade do lado) e ela FICA onde o mouse deixou até a puxada acabar.</summary>
        float maoAltura;
        // 13/10/2026 (Eduardo: "a sensibilidade do cursor precisa ser alta"): 1/260 → 1/90 de curso por px
        const float MOUSE_LINHA = 1f / 90f, VOLTA_LINHA = 1.2f, GIRO_BICO = 2.4f;
        /// <summary>12/11/2026 (t13): mouse parado há mais que isto (s), sem clique, no automático = a mão da linha volta ao centro.</summary>
        const float MOUSE_PARADO = 0.15f;
        float mouseParadoT = 99f;
        string poseAnt; float poseAntQ, poseTrocaT = 99f, poseT;
        const float TROCA_POSE = 0.3f;
        /// <summary>Tranco na linha agora (1 = a animação da puxada tocando, item 14).</summary>
        public static float PuxadaLinha;

        void MaoDaLinha(float dt)
        {
            var a = entrada.acoes;
            bool noAr = empinando && (pipa.state == EstadoPipa.Voando || pipa.state == EstadoPipa.Caida);
            if (!noAr) { maoLinha = Mathf.MoveTowards(maoLinha, 0f, dt * 3f); maoAltura = 0f; return; }
            maoAltura = pipa.PuxadaEspaco ? Mathf.Clamp(maoAltura + entrada.mouseLinhaDY * MOUSE_LINHA, -1f, 1f) : 0f;
            // 12/11/2026 (t13, Eduardo: "não tô mais conseguindo mexer a pipa com o mouse, não tá saindo do lugar"): o item 5
            // (29/10) zerava o movimento do mouse sem o clique segurado. Agora o mouse leva a mão da linha SEMPRE, como antes do
            // item 5 (o clique continua sendo a puxada). No automático, mouse parado (MOUSE_PARADO) e sem clique = a mão volta
            // ao centro em ~0,3 s e o piloto segura a pipa no lado novo.
            float dxMouse = entrada.mouseLinhaDX;
            mouseParadoT = Mathf.Abs(dxMouse) > 0.01f ? 0f : mouseParadoT + dt;
            maoLinha = Mathf.Clamp(maoLinha + dxMouse * MOUSE_LINHA, -1f, 1f);
            maoLinha *= Mathf.Exp(-VOLTA_LINHA * dt);
            if (pipa.automatico && !a.pull && mouseParadoT > MOUSE_PARADO) maoLinha = Mathf.MoveTowards(maoLinha, 0f, dt * 3f);
            // a mão que se vê segue a direção pedida (mouse + controle/toque), sem tranco
            float pedido = manobraPipa.Ativa ? controles.steer : Mathf.Clamp(maoLinha + a.steer, -1f, 1f);   // na manobra a mão segue o roteiro
            maoLinhaVista = Mathf.MoveTowards(maoLinhaVista, pedido, dt * 4f);
        }

        // ---- 02/12/2026 (lote 29/11, item 14 — Eduardo: "Aprovado, pode levar ao unity"): as 8 animações das mãos aprovadas
        // (CarretelNaMao.Clipe*, pose_i14_*, 24 q/s) nos momentos da pipa que já existem. Uma vez (pelo estado da pipa, qualquer que seja
        // quem mudou): Guardada → Voando = lançamento; Recolhendo → Guardada (a pipa chegou à mão) = chegada; Perdida → Guardada
        // (pegou a pipa caída) = pegar o fio + emenda. Em laço: Recolhendo = recolher; no ar: clique (baixar) = puxada, Z (recolher
        // pelo carretel) = girar, senão = pinça. Substituem a varredura empinar_lados, o recolher de manivela e o toque de 6 cm (APAGADOS).
        string maoUnica, maoDepois; float maoUnicaT; EstadoPipa estadoPose = EstadoPipa.Guardada;

        /// <summary>Toca uma animação das mãos uma vez (e a seguinte, se houver) por cima do que estiver tocando.</summary>
        void MaosUmaVez(string clipe, string depois = null) { maoUnica = clipe; maoDepois = depois; maoUnicaT = 0f; }

        /// <summary>
        /// Animações das mãos da pipa aplicadas direto nos ossos (Resources/pose_i14_*.json, PoseCalculadaGenies). Troca de uma para
        /// outra em 0,3 s; andando, quadril e pernas da caminhada e o tronco na pose (PesoPernas).
        /// </summary>
        void PosePipa(float dt)
        {
            MaoDaLinha(dt);
            if (carretelJogador != null) carretelJogador.linhaPipa = pipa.Linha;
            var est = pipa.state;
            if (estadoPose == EstadoPipa.Guardada && est == EstadoPipa.Voando) MaosUmaVez(CarretelNaMao.ClipeLancamento);
            else if (estadoPose == EstadoPipa.Recolhendo && est == EstadoPipa.Guardada) saidaRecolherT = 0f;   // 06/12 (item 2): sem a chegada de 1,5 s
            else if (estadoPose == EstadoPipa.Perdida && est == EstadoPipa.Guardada) MaosUmaVez(CarretelNaMao.ClipePegarFio, CarretelNaMao.ClipeEmenda);
            estadoPose = est;
            string clipe = null; float q = 0f;
            bool noChao = jogador.grounded && !jogador.Escalando;
            // a emenda agacha: andando, ela para (as outras seguem só no tronco)
            if (maoUnica != null && (!noChao || PoseCalculadaGenies.Quadros(maoUnica) < 2 || (maoUnica == CarretelNaMao.ClipeEmenda && jogador.speed > 0.3f)))
            { maoUnica = null; maoDepois = null; }
            if (maoUnica != null)
            {
                maoUnicaT += dt;
                float qq = maoUnicaT * CarretelNaMao.QPS_I14;
                if (qq > PoseCalculadaGenies.Quadros(maoUnica) - 1)
                {
                    maoUnica = maoDepois != null && PoseCalculadaGenies.Quadros(maoDepois) > 1 ? maoDepois : null;
                    maoDepois = null; maoUnicaT = 0f; qq = 0f;
                }
                if (maoUnica != null) { clipe = maoUnica; q = qq; }
            }
            // 07/12/2026 (combate de pipa): puxada = as duas mãos na linha (pose_reu_puxar aprovada, meio laço por puxão); pegar o
            // carretel do chão = trecho final da emenda aprovada (quadros 88→120, o carretel sobe do chão para a mão)
            bool posePuxada = false;
            // (Play 07/12: também com a pipa caída — o Espaço funciona nela e o carretel ia ao chão com as mãos na pinça)
            if (clipe == null && noChao && espacoPipa != null && (est == EstadoPipa.Voando || est == EstadoPipa.Caida) && empinando)
            {
                var m = espacoPipa.Estado;
                if ((m == ControleEspacoPipa.Modo.Puxada || m == ControleEspacoPipa.Modo.SegurandoLinha) && PoseCalculadaGenies.Quadros(CLIPE_PUXAR) > 1)
                {
                    if (poseAnt != CLIPE_PUXAR) { fasePuxar = 0f; alvoPuxar = 0f; }
                    if (espacoPipa.PuxaoAgora) alvoPuxar += 0.5f;
                    var ajc = AjustesCorteLinha.Atual;
                    float vel = (ajc != null ? ajc.puxaoPoseVelMax : 2.5f) * QPS_PUXAR / Mathf.Max(1f, PoseCalculadaGenies.Quadros(CLIPE_PUXAR) - 1);
                    fasePuxar = Mathf.MoveTowards(fasePuxar, alvoPuxar, vel * dt);
                    clipe = CLIPE_PUXAR; q = Mathf.Repeat(fasePuxar, 1f) * (PoseCalculadaGenies.Quadros(CLIPE_PUXAR) - 1); posePuxada = true;
                }
                else if (m == ControleEspacoPipa.Modo.PegandoCarretel && PoseCalculadaGenies.Quadros(CarretelNaMao.ClipeEmenda) > 120)
                {
                    float tp = Mathf.Max(0.05f, espacoPipa.P.tPegarCarretel);
                    clipe = CarretelNaMao.ClipeEmenda; q = Mathf.Lerp(PEGAR_Q0, PEGAR_Q1, Mathf.Clamp01(espacoPipa.TempoNoEstado / tp)); posePuxada = true;
                }
            }
            // 06/12 (item 2b): recolhendo = a pose de girar aprovada (era pose_i14_recolher, mão sobre mão com o carretel a 3°)
            if (clipe == null && noChao && (est == EstadoPipa.Recolhendo || (pipa.RitmoEnrolarSolta > 0.01f && empinando))) clipe = CarretelNaMao.ClipeGirar;   // 07/12 (Play): enrolando a solta do chão = mão girando
            else if (clipe == null && noChao && empinando && (est == EstadoPipa.Voando || est == EstadoPipa.Caida))
                clipe = controles.baixar ? CarretelNaMao.ClipePuxada : controles.pull ? CarretelNaMao.ClipeGirar : CarretelNaMao.ClipeEmpinar;
            if (clipe != null && clipe != maoUnica && !posePuxada)
            {
                if (PoseCalculadaGenies.Quadros(clipe) < 2) clipe = null;
                else if (clipe == CarretelNaMao.ClipeGirar)
                {
                    // 06/12 (item 2b): 1 volta da pose = 1 volta do carretel; o avanço segue a linha (parada = pose parada no quadro)
                    if (poseAnt != clipe) faseGirar = 0f;
                    faseGirar = Mathf.Repeat(faseGirar + VoltasPorSegundoLinha() * dt, 1f);
                    q = faseGirar * (PoseCalculadaGenies.Quadros(clipe) - 1);
                }
                else
                {
                    if (poseAnt != clipe) poseT = 0f;
                    poseT += dt;
                    q = Mathf.Repeat(poseT * CarretelNaMao.QPS_I14, PoseCalculadaGenies.Quadros(clipe) - 1);
                }
            }
            // 06/12 (item 2e): a pipa chegou — a pose de girar fica no último quadro e some para a animação normal (sem a chegada)
            var ajSaida = AjustesPipaJogador.Atual;
            float durSaida = ajSaida != null ? Mathf.Max(0f, ajSaida.saidaRecolher) : 0.3f;
            bool saindo = saidaRecolherT >= 0f && clipe == null && est == EstadoPipa.Guardada && poseAnt != null && noChao && saidaRecolherT < durSaida;
            if (saindo) saidaRecolherT += dt; else saidaRecolherT = -1f;
            if (carretelJogador != null) carretelJogador.saindoDoRecolher = saindo;
            LogRecolher(dt, est, clipe, q, saindo);
            // andando com a pipa na mão, quadril e pernas da caminhada e o tronco na pose (PesoPernas, como o soco andando)
            bool pernasAndam = clipe != null && jogador.speed > 0.3f;
            pernasPipa = Mathf.MoveTowards(pernasPipa, pernasAndam ? 0f : 1f, dt / Mathf.Max(0.01f, jogador.misturaPernasPipa));
            PuxadaLinha = clipe == CarretelNaMao.ClipePuxada ? 1f : 0f;

            if (clipe != null)
            {
                bool entrando = poseAnt == null;
                // troca de pose: a anterior fica no último quadro e some em 0,3 s
                if (!entrando && poseAnt != clipe) { trocaDe = poseAnt; trocaDeQ = poseAntQ; poseTrocaT = 0f; }
                poseTrocaT += dt;
                float mistura = trocaDe != null && poseTrocaT < TROCA_POSE ? 1f - Mathf.SmoothStep(0f, 1f, poseTrocaT / TROCA_POSE) : 0f;
                if (mistura <= 0f) trocaDe = null;
                // entrada (sem pose antes): a pose cresce sobre a animação normal em 0,25 s
                entradaT = entrando ? 0f : entradaT + dt;
                jogador.PesoCena = Mathf.Clamp01(entradaT / 0.25f);
                jogador.PesoPernas = pernasPipa;
                jogador.PoseCenaTransicao(clipe, q, jogador.transform.position, jogador.transform.rotation, trocaDe, trocaDeQ, mistura);
                poseAnt = clipe; poseAntQ = q;
            }
            else if (saindo)
            {
                // mesma pose e quadro, peso caindo suave (SmoothStep) até a animação normal; trocaDe some junto
                jogador.PesoCena = 1f - Mathf.SmoothStep(0f, 1f, saidaRecolherT / Mathf.Max(0.001f, durSaida));
                jogador.PesoPernas = pernasPipa;
                jogador.PoseCena(poseAnt, poseAntQ, jogador.transform.position, jogador.transform.rotation);
                trocaDe = null;
            }
            else if (poseAnt != null)
            {
                poseAnt = null; trocaDe = null; pernasPipa = 1f;
                jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.PesoPernas = 1f;
            }
        }
        string trocaDe; float trocaDeQ, entradaT;
        // 07/12/2026 (combate de pipa): pose das duas mãos puxando (aprovada no réu: 30 quadros a 30 q/s = 2 puxadas) e o trecho de pegar
        // o carretel do chão da emenda aprovada (24 q/s, carretel a 8 cm no q88, na mão no q120)
        const string CLIPE_PUXAR = "pose_reu_puxar"; const float QPS_PUXAR = 30f, PEGAR_Q0 = 88f, PEGAR_Q1 = 120f;
        float fasePuxar, alvoPuxar;

        // ---- 06/12/2026 (correções 20:05, item 2 — Eduardo: recolher no F): (b) o recolher toca a pose de girar APROVADA
        // (pose_i14_girar: 49 quadros, o carretel dá 1 volta inteira do quadro 0 ao 48) no lugar de pose_i14_recolher, com o avanço preso
        // à linha: voltas/s = |m/s de linha| / (2π · raio da linha no carretel), limitado a AjustesPipaJogador.giroMaxVoltas. A pose não
        // muda: só o quadro tocado (o PoseCalculadaGenies interpola entre dois quadros aprovados vizinhos). O mesmo vale para o Z (girar)
        // — antes a pose rodava a 24 q/s (0,5 volta/s) e o carretel ainda somava o giro da linha por cima (giro duplo).
        // (e) Chegada: a pipa some a 2 m da mão; em vez da pose de chegada (1,5 s com a mão vazia levantada), a pose de girar fica no
        // último quadro e some para a animação normal em AjustesPipaJogador.saidaRecolher, com o carretel indo embora na hora.
        float faseGirar;          // voltas (0..1) da pose de girar
        float saidaRecolherT = -1f;
        float logRecolherT, logCam3PT;

        /// <summary>06/12 (item 2): log de prova [RECOLHER] a cada 0,5 s recolhendo (e uma linha na saída da pose).</summary>
        void LogRecolher(float dt, EstadoPipa est, string clipe, float q, bool saindo)
        {
            if (est != EstadoPipa.Recolhendo && !saindo) { logRecolherT = 0f; return; }
            logRecolherT -= dt;
            if (logRecolherT > 0f) return;
            logRecolherT = 0.5f;
            float r = carretelJogador != null ? carretelJogador.RaioLinha : -1f;
            string dentro = "-";
            if (rig != null && rig.camera != null && pipa.Active)
            {
                var vp = rig.camera.WorldToViewportPoint(pipa.PosicaoVista);
                dentro = vp.z > 0f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f ? "sim" : "não";
            }
            Debug.Log($"[RECOLHER] {(saindo ? "saida" : "recolhendo")} clipe={clipe ?? poseAnt ?? "-"} quadro={q:F1} velocidade={pipa.lineRate:F2} m/s raio={r:F3} m " +
                      $"voltas/s={VoltasPorSegundoLinha():F2} giroPelaPose={(carretelJogador != null && carretelJogador.GiroPelaPose ? "sim" : "não")} " +
                      $"giroLinha={(carretelJogador != null ? carretelJogador.GiroLinhaGraus : 0f):F0}° pesoCena={jogador.PesoCena:F2} camera={(rig != null && rig.primeiraPessoa ? "1P" : "3P")} pipaNaTela={dentro} linha={pipa.lineLength:F1} m");
        }

        /// <summary>06/12 (item 2b): voltas por segundo do carretel pela linha que entra/sai (v / 2πr), limitadas a giroMaxVoltas.</summary>
        float VoltasPorSegundoLinha()
        {
            var aj = AjustesPipaJogador.Atual;
            float r = carretelJogador != null ? carretelJogador.RaioLinha : 0.088f;
            // 07/12/2026 (Play): enrolando a linha solta do chão o carretel também gira (a esticada não muda)
            float w = (Mathf.Abs(pipa.lineRate) + pipa.RitmoEnrolarSolta) / (2f * Mathf.PI * Mathf.Max(0.005f, r));
            return Mathf.Min(w, aj != null ? aj.giroMaxVoltas : 8f);
        }

        /// <summary>06/12 (item 1): log de prova [CAM3P] a cada 0,5 s com a pipa em foco na 3ª pessoa (posição real da pipa na tela).</summary>
        void LogCamera3P(float dt, Vector3? focus)
        {
            if (!focus.HasValue || rig == null || rig.primeiraPessoa || rig.camera == null) { logCam3PT = 0f; return; }
            logCam3PT -= dt;
            if (logCam3PT > 0f) return;
            logCam3PT = 0.5f;
            var vp = rig.camera.WorldToViewportPoint(focus.Value);
            bool dentro = vp.z > 0f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
            Debug.Log($"[CAM3P] dentro={(dentro ? "sim" : "não")} estado={pipa.state} telaX={(vp.x * 2f - 1f):F2} telaY={(vp.y * 2f - 1f):F2} (margem {rig.margemPipaTela3P:F2}) " +
                      $"pitch={rig.pitch:F3} alvo={rig.AlvoPitch3P:F3} elevPipa={Mathf.Atan2(focus.Value.y - rig.camera.transform.position.y, new Vector2(focus.Value.x - rig.camera.transform.position.x, focus.Value.z - rig.camera.transform.position.z).magnitude) * Mathf.Rad2Deg:F1}°");
        }
        /// <summary>Fração da pose de empinar nas pernas (1 parado; 0 andando: as pernas fazem a caminhada).</summary>
        float pernasPipa = 1f;

        AcaoPipa AcaoPipa()
        {
            if (!pipa.Active) return PipaVerse.AcaoPipa.Nenhuma;
            if (pipa.state == EstadoPipa.Recolhendo) return PipaVerse.AcaoPipa.Recolher;
            if (PuxandoLinha()) return PipaVerse.AcaoPipa.Puxar;
            return PipaVerse.AcaoPipa.Segurar;
        }

        void Atalhos()
        {
            var a = entrada.acoes;
            // na bike/skate o F não solta a pipa: subir é no E e, desde 22/11/2026 (T28: E virou vaga de manobra), DESCER é no F (JogoDemo.DescerApertado)
            bool fBike = (pedalar != null && pedalar.Ativo) || (skate != null && skate.Ativo);
            if (entrada.touchMode && entrada.toquePressionado.Contains("recolher") && empinando &&
                (pipa.state == EstadoPipa.Voando || pipa.state == EstadoPipa.Caida))
            {
                recolhendoPeloEspaco = false;
                pipa.Recolher();
            }
            if (a.kiteToggle && !fBike && !NoQuarto && (!entrada.touchMode || !hud.impedirPipa))
            {
                IgnorarPipaCaidaNoF();   // 02/12/2026 (item 07): longe da cortada e com outra pronta, ela fica no mapa e a outra sobe (JogoEquipamento)
                if (pipa.state == EstadoPipa.Perdida)
                {
                    if (PertoDaPipa()) { pipa.Pegar(); hud.Toast("Pipa recuperada!", "bom"); }
                }
                else if (!empinando && !pipa.InWorld && !(planador != null && planador.Ativo))
                {
                    if (!jogador.grounded && entrada.touchMode) hud.Toast("Pouse antes de erguer a pipa.");
                    if (jogador.grounded && PodeSoltarPipa())
                    {
                        pipa.Lancar(jogador.PosicaoMao());
                        empinando = true;
                        if (!estado.Tem(JA_SOLTOU_PIPA)) { estado.Adicionar(JA_SOLTOU_PIPA); estado.Salvar(); }   // a partir daqui o aviso do F aparece
                    }
                }
                // 07/12/2026 (reformulação do combate, item 3.1): recolher saiu do F e foi para o Espaço segurado (EspacoDaPipa)
            }
            EspacoDaPipa(a, fBike);
            if (a.cameraToggle) rig.AlternarModo();
            if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.O)) PipaVerse.GTA4.CameraCinema.AlternarCinema();   // GTA4 CAM-05 (tecla O: o N ficou com o Ataque2 da luta)
            var K = UnityEngine.InputSystem.Key.H;
            LojasAndando();             // 11/11/2026 (item 12): lojas de porta aberta — entra/sai andando (JogoInteriores.cs)
            AtualizarInstrucaoLoja();   // 11/11/2026 (tarefa 1): H dentro da loja = cartão "como comprar"; fora = ajuda de controles (JogoInstrucaoLoja.cs)
            // 02/12/2026 (item 08): os "gestos" das teclas 1–9 (acenar, comemorar…) foram APAGADOS — nenhum desses clipes existe no avatar
            // do jogador (caíam em idle_peso: nada aparecia). As provocações a pé vão pela roda (JogoManobras, modo "ape", Q E R T).
            _ = K;
        }

        bool recolhendoPeloEspaco;
        /// <summary>Gancho de teste: true = o Espaço está "segurado" (o teste não aperta tecla); nulo = vale o teclado.
        /// 07/12/2026: era o F segurado; o recolher passou para o Espaço.</summary>
        public static bool? RecolherSegurandoTeste;
        /// <summary>Gancho de teste: true = um toque de Espaço neste quadro (descida). O teste liga; o jogo zera depois de ler.</summary>
        public static bool ToqueEspacoTeste;
        /// <summary>07/12/2026: máquina do Espaço com a pipa no ar (segurar = recolher; toques = puxada de combate).</summary>
        ControleEspacoPipa espacoPipa;
        int puxoesEspaco;
        /// <summary>Estado do Espaço da pipa (sondas de teste e HUD de depuração).</summary>
        public ControleEspacoPipa EspacoPipa => espacoPipa;

        /// <summary>
        /// 07/12/2026 (reformulação do combate, itens 3.1–3.4): o Espaço com a pipa no ar. Segurado = recolhe (enrola primeiro a linha
        /// solta do chão, depois a pipa vem) e soltou = para onde chegou; toques rápidos = puxada de combate (carretel no chão, as duas
        /// mãos puxando, cada toque um puxão). Fora do voo, na bike ou no skate o Espaço continua com as funções de sempre (o
        /// Entrada só preenche estas teclas com a pipa no ar). A pipa entrou em outro estado (cortada, enroscada, guardada): reinicia.
        /// </summary>
        void EspacoDaPipa(Entrada.Acoes a, bool fBike)
        {
            var aj = AjustesCorteLinha.Atual;
            if (espacoPipa == null) espacoPipa = new ControleEspacoPipa(aj != null ? aj.ParametrosEspaco() : ControleEspacoPipa.Parametros.Padrao);
            // 07/12/2026 (item 17): chiado do carretel girando enquanto a linha enrola (Espaço, Z ou chuva)
            PipaVerse.Audio.SomCarretel.Giro(empinando && (pipa.state == EstadoPipa.Recolhendo || controles.pull || pipa.RitmoEnrolarSolta > 0.01f) ? VoltasPorSegundoLinha() : 0f, jogador.PosicaoMao());
            bool noAr = empinando && !fBike && (pipa.state == EstadoPipa.Voando || pipa.state == EstadoPipa.Caida || (pipa.state == EstadoPipa.Recolhendo && recolhendoPeloEspaco));
            bool desceu = a.espacoDesceu || ToqueEspacoTeste; ToqueEspacoTeste = false;
            bool segurado = RecolherSegurandoTeste ?? a.espacoSegurado;
            // 12/12/2026 (T1, Fatear §3): linha na mão depois do corte — Espaço segurado enrola (mesma velocidade do recolher)
            pipa.RecolhendoTrecho = !fBike && pipa.TemTrechoMao && segurado;
            if (!noAr)
            {
                if (espacoPipa.Estado != ControleEspacoPipa.Modo.Livre) espacoPipa.Reiniciar();
                if (recolhendoPeloEspaco && pipa.state == EstadoPipa.Recolhendo) pipa.PararRecolher();
                recolhendoPeloEspaco = false; puxoesEspaco = 0;
                if (carretelJogador != null) carretelJogador.noChao = false;
                return;
            }
            espacoPipa.Atualizar(Time.deltaTime, desceu, segurado);
            if (espacoPipa.PuxaoAgora) { puxoesEspaco++; PipaVerse.Audio.SomCarretel.Puxao(jogador.PosicaoMao()); }
            if (espacoPipa.Recolher && (pipa.state == EstadoPipa.Voando || pipa.state == EstadoPipa.Caida)) { pipa.Recolher(); recolhendoPeloEspaco = true; }
            else if (!espacoPipa.Recolher && recolhendoPeloEspaco && pipa.state == EstadoPipa.Recolhendo) { pipa.PararRecolher(); recolhendoPeloEspaco = false; }
            if (pipa.state != EstadoPipa.Recolhendo) recolhendoPeloEspaco = false;
            if (carretelJogador != null) carretelJogador.noChao = espacoPipa.CarretelNoChao;
        }
        /// <summary>Última vez (Time.time) em que a pipa do jogador enroscada já foi tratada.</summary>
        float enroscouVisto = -999f;

        /// <summary>Marca no save: o jogador já soltou uma pipa (o aviso "F soltar a pipa" passa a aparecer).</summary>
        public const string JA_SOLTOU_PIPA = "ja_soltou_pipa";

        bool PertoDaPipa() => pipa.state == EstadoPipa.Perdida && Vector3.Distance(pipa.position, jogador.Posicao) < 3f;

        void AtualizarDigo(float dt)
        {
            var npc = npcDigo;
            if (npc == null) return;
            float d = Vector3.Distance(npc.transform.position, jogador.Posicao);
            npc.alvoOlhar = d < 12f ? jogador.Posicao + Vector3.up * 1.6f : (Vector3?)null;
            // 20/10/2026 (Eduardo: "quando o Digo fica parado ele fica travado parecendo estátua"): com a missão da demo apagada, a
            // fase fica Inativa durante todo o Prólogo, e aqui se trocava a animação do Digo TODO quadro brigando com o PersonagemMovel
            // dele (perto: aqui "acenar", lá "idle_peso"; longe: aqui "idle_peso", lá "correr"). Cada troca recria o clipe no instante 0,
            // então o corpo ficava preso no 1º quadro: estátua parado e deslizando sem passos correndo. Quem anima o Digo (parado, andando,
            // correndo) é o PersonagemMovel; aqui fica só o olhar.
            if (missao != null && missao.digo != null) return;
            if (d < 5f)
            {
                if (npc.Animacao == "idle" || npc.Animacao == "idle_peso")
                {
                    npc.Tocar("acenar");
                    npcWaveStart = Time.time;
                }
                else if (npc.Animacao == "acenar" && Time.time - npcWaveStart > 2.5f) npc.Tocar("falar");
            }
            else npc.Tocar(npc.Tem("idle_peso") ? "idle_peso" : "idle");
        }

        void AtualizarAmbiente()
        {
            var w = vento.Amostra(new Vector3(birutaPos.x, 6f, birutaPos.z));
            if (biruta != null)
            {
                float yaw = Tri.YawDe(new Vector3(w.x, 0f, w.z));
                float strength = Mathf.Clamp01(w.magnitude / 10f);
                biruta.rotation = Tri.Rot(yaw) * Quaternion.Euler((1f - strength) * 0.9f * Mathf.Rad2Deg, 0, 0);
            }
        }

        // 04/11/2026 (etapa 2): ao sair da cena (Começar de novo recarrega a ReeloCity) a foto do mapa solta textura, câmera e eventos
        void OnDestroy()
        {
            grupoCidade?.Limpar();
            foto?.Liberar();
            // 05/11/2026 (agente P, sobras ao sair da cidade): o retrato do HUD (retrato_jogador 256x256) ficava vivo no menu
            if (rtRetrato != null) { if (camRetrato != null) camRetrato.targetTexture = null; rtRetrato.Release(); Destroy(rtRetrato); rtRetrato = null; }
        }

        void AlternarMapa()
        {
            gps.Alternar();
            SincronizarComandos();
            if (gps.open) entrada.SoltarMouse();
            else if (!entrada.touchMode && everLocked) entrada.TravarMouse();
        }

        float AlturaChao(float x, float z)
        {
            return Physics.Raycast(new Vector3(x, 80f, z), Vector3.down, out var hit, 200f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
        }

        void AoMudarRota()
        {
            var t = gps.Alvo;
            beacon.gameObject.SetActive(t.HasValue);
            if (t.HasValue)
            {
                beacon.position = t.Value;
                // 04/12/2026 (Eduardo: "o cachorro com a pipa piscando"): o alvo que anda refaz a rota a cada 0,2 s e o rótulo era
                // apagado e criado de novo (nasce escondido) — piscava 5×/s; agora o mesmo rótulo só muda de lugar
                if (rotuloRota != null && rotuloRota.text == gps.RotuloDoAlvo) rotuloRota.position = t.Value;
                else
                {
                    if (rotuloRota != null) rotulos.Remove(rotuloRota);
                    rotuloRota = rotulos.Add("rota", gps.RotuloDoAlvo, t.Value, 2.4f);   // item 4 (29/10/2026): "Cachorro" na perseguição
                    rotulos.SetVisible(rotuloRota, true);
                }
            }
            else if (rotuloRota != null) { rotulos.Remove(rotuloRota); rotuloRota = null; }
        }

        void AtualizarMapa(float dt)
        {
            foto.Update();
            if (!foto.pronto && mapCaptures < 2)
            {
                mapCaptureAt -= dt;
                if (mapCaptureAt <= 0f)
                {
                    foto.Capturar();
                    mapCaptures++;
                    mapCaptureAt = 6f;
                }
            }
            var ks = pipa.state;
            gps.Atualizar(new GpsMapa.Estado
            {
                player = jogador.Posicao,
                yaw = rig.yaw,
                kite = pipa.InWorld ? pipa.position : (Vector3?)null,
                rival = rival != null && rival.kite.InWorld ? rival.kite.position : (Vector3?)null,
            });
            bool showKite = ks == EstadoPipa.Cortada || ks == EstadoPipa.Perdida || ks == EstadoPipa.Caida;
            if (showKite && rotuloPipa == null)
            {
                rotuloPipa = rotulos.Add("pipa", "Sua pipa", pipa.position, 0.6f);
                rotulos.SetVisible(rotuloPipa, true);
            }
            else if (!showKite && rotuloPipa != null)
            {
                rotulos.Remove(rotuloPipa);
                rotuloPipa = null;
            }
            if (rotuloPipa != null) rotuloPipa.position = pipa.position;
            if (beacon.gameObject.activeSelf)
            {
                float t = (Time.time % 1.6f) / 1.6f;
                beaconAnel.localScale = Vector3.one * 2.3f * (1f + t * 0.9f);
                var c = beaconAnelMat.GetColor("_BaseColor");
                c.a = 0.6f * (1f - t);
                beaconAnelMat.SetColor("_BaseColor", c);
            }
            rotulos.enabled_ = marcadores;
            rotulos.Atualizar(rig.camera, jogador.Posicao);
            if (metrosPipa != null) metrosPipa.Atualizar(rig.camera, pipa, marcadores);   // 22/11/2026 (T25)
        }

        void AtualizarHud()
        {
            var windDir = vento.DirecaoBase();
            float angle = Mathf.Atan2(Vector3.Dot(windDir, rig.Direita()), Vector3.Dot(windDir, rig.Frente()));
            var probe = pipa.Active ? pipa.position : jogador.PosicaoMao();
            float speed = vento.Amostra(probe).magnitude;
            if (entrada.touchMode) hud.dicaControleToque = dicaControle != null && dicaControle.Visivel ? dicaControle.TextoToque : null;
            hud.Atualizar(new HudUI.Estado
            {
                showStart = tela == TelaDemo.Jogo && !entrada.pointerLocked && (!everLocked || entrada.recapturarMouse) && !entrada.touchMode,   // 11/11/2026 (item 7): volta depois de sair da janela
                empinando = empinando,
                kite = pipa,
                pickupNear = PertoDaPipa(),
                pipaLiberada = !DentroDeLoja && !LojaVitrineRodas.JogadorDentro && !(inventario != null && inventario.Aberto) && !(pedalar != null && pedalar.Ativo) && !(skate != null && skate.Ativo) // na loja e na bike não se solta pipa
                               // 16/10/2026 (Eduardo): o aviso "F soltar a pipa" só na hora da primeira pipa e depois que ela já foi solta
                               && estado.Tem(JA_SOLTOU_PIPA),
                dicaBike = "",                                    // a bike usa o aviso do E (hud.Prompt)
                contact = combate.EmContato(pipa) || (missao != null && missao.EmContato(pipa)),
                windScreenAngle = angle,
                windSpeed = speed,
            });
        }
    }
}

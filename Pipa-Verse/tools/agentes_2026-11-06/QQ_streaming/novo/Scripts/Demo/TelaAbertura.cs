using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Menu inicial leve (04/11/2026, Eduardo: "o menu não devia usar nada de RAM, menu usando 4 GB é inaceitável").
    /// A cena "Abertura" (a 1ª do build) agora É o menu inicial: fundo, logo, Continuar explorando / Começar / Começar de novo /
    /// Configurações / Sair — o mesmo <see cref="MenuInicial"/> de antes, mas SEM a cidade carregada (antes ela carregava a
    /// ReeloCity inteira e o menu era desenhado por cima, 3,9–4,0 GB já no menu). A ReeloCity só começa a carregar quando o
    /// jogador escolhe Continuar ou Começar: a barra (<see cref="TelaCarregando"/>) mostra a leitura da cena até
    /// <see cref="PARTE_CENA"/> e a tela de carregamento da cidade (JogoDemo.Carregamento: avatar, moradores, shaders) continua
    /// dali. A escolha vai para a cidade por <see cref="TomarPedido"/>.
    /// Os sistemas da cidade que nascem por [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] só rodam depois da 1ª cena
    /// (e saem se ela não for a ReeloCity), então são chamados de novo assim que a cidade carrega (<see cref="AoCarregar"/>).
    /// No editor, Play com a ReeloCity aberta continua indo direto para a cidade com o menu antigo por cima.
    /// </summary>
    public class TelaAbertura : MonoBehaviour
    {
        public const string CIDADE = "ReeloCity", CENA = "Abertura", CAMINHO = "Assets/PipaVerse/Cenas/Abertura.unity";
        /// <summary>Parte da barra que é a leitura da cena da cidade (o resto é avatar, moradores e shaders, na cidade).</summary>
        const float PARTE_CENA = 0.45f;

        /// <summary>O que o jogador escolheu no menu leve (a cidade lê uma vez em JogoDemo.IniciarDemo).</summary>
        public enum Escolha { Nenhuma, Continuar, Comecar, ComecarDeNovo, MenuNaCidade }

        static Escolha pedido;
        static float progressoEntregue;
        static TelaAbertura atual;
        static bool jaAbriu;

        MenuInicial menu;
        TelaCarregando carregando;
        GameObject eventos;
        bool indo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()   // Play sem recarregar o domínio
        {
            pedido = Escolha.Nenhuma; progressoEntregue = 0f; atual = null; jaAbriu = false; iniciadores = null; raizesMenu = null; cenaMenu = default;
            // 05/11/2026 (agente HH): inscrito o mais cedo possível (antes da CargaCidade e dos instaladores) — com a cidade
            // carregada por cima do menu (aditiva) a cena ativa só vira a cidade quando alguém chama SetActiveScene
            SceneManager.sceneLoaded -= AtivarCidade; SceneManager.sceneLoaded += AtivarCidade;
        }

        /// <summary>
        /// 05/11/2026 (agente HH): a cidade entra por cima do menu (<see cref="LoadSceneMode.Additive"/>) e a Abertura sai depois,
        /// por baixo da barra. No modo Single a Unity descarregava o menu DENTRO do quadro da ativação (GC.Collect ~0,5 s no
        /// editor + limpeza de assets ~0,1 s na build). Comparação A/B: <c>-cidade-single</c> (build) ou SessionState
        /// <c>PV_CidadeSingle</c> = "1" (editor) carrega como antes.
        /// </summary>
        public static bool Single
        {
            get
            {
                if (Arg("-cidade-single")) return true;
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetString("PV_CidadeSingle", "") == "1") return true;
#endif
                return false;
            }
        }

        /// <summary>Cena do menu (Abertura) enquanto a cidade entra por cima, e os objetos que já eram dela antes da ativação.</summary>
        static Scene cenaMenu;
        static HashSet<int> raizesMenu;
        Camera camMenu;

        /// <summary>A escolha feita no menu leve (uma vez; depois volta a <see cref="Escolha.Nenhuma"/>).</summary>
        public static Escolha TomarPedido() { var p = pedido; pedido = Escolha.Nenhuma; return p; }

        /// <summary>Até onde a barra chegou aqui; a tela de carregamento da cidade começa daí (uma vez; depois 0).</summary>
        public static float TomarProgresso() { var p = progressoEntregue; progressoEntregue = 0f; return p; }

        /// <summary>O menu leve está na tela, esperando a escolha (percurso de teste).</summary>
        public static bool MenuAberto => atual != null && !atual.indo && atual.menu != null && atual.menu.Aberto;

        /// <summary>Percurso de teste: o mesmo que clicar em "Continuar explorando".</summary>
        public static void PercursoContinuar() { if (atual != null) atual.Ir(Escolha.Continuar); }
        /// <summary>
        /// 06/11/2026 (agente JJ): a tela de carregamento do menu leve está na frente da cidade que está entrando (Continuar/Começar)?
        /// Só então o Jogo.Start pode deixar a interface para os quadros seguintes — a cidade não aparece crua por baixo.
        /// </summary>
        public static bool CobrindoCidade => atual != null && atual.indo;

        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;

        void Start()
        {
            atual = this;
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            if (PercursoTeste.Pedido) PercursoTeste.Comecar(false);

            var cam = camMenu = new GameObject("camera_menu").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;
            // a câmera só limpa a tela (o menu é UI): sem MSAA, HDR, profundidade e pós — medido no editor, a câmera vazia
            // alocava ~64 MB de alvos MSAA 4× do perfil Alta
            cam.allowMSAA = false; cam.allowHDR = false; cam.depthTextureMode = DepthTextureMode.None;
            var dc = cam.GetUniversalAdditionalCameraData();
            dc.renderPostProcessing = false; dc.requiresDepthTexture = false; dc.requiresColorTexture = false;
            dc.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None; dc.renderShadows = false;
            cam.gameObject.AddComponent<AudioListener>();
            if (FindFirstObjectByType<EventSystem>() == null)
                eventos = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            // o mesmo canvas dos menus da cidade (JogoDemo.IniciarDemo): 1280×720, escala responsiva
            var cgo = new GameObject("Menus", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 35;   // na passagem para a cidade fica por cima dos menus dela (30) e abaixo da cutscene (40)
            var sc = cgo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<EscalaResponsiva>();

            // dia/noite escolhido antes (o CicloDiaNoite só lê o PlayerPrefs quando a cidade carrega)
            CicloDiaNoite.DefinirModo((CicloDiaNoite.ModoDiaNoite)Mathf.Clamp(PlayerPrefs.GetInt(CicloDiaNoite.CHAVE_MODO, 0), 0, 2));
            menu = gameObject.AddComponent<MenuInicial>();
            menu.Configurar(canvas);
            carregando = gameObject.AddComponent<TelaCarregando>();
            carregando.Configurar(canvas);
            menu.aoContinuar = () => Ir(Escolha.Continuar);
            menu.aoComecar = () => Ir(Escolha.Comecar);
            menu.aoReiniciar = () => Ir(Escolha.ComecarDeNovo);
            menu.aoMudarQualidade = q => Mundo.PerfilGrafico.AplicarUrp(q);   // na cidade o JogoDemo.Qualidade aplica o resto
            menu.AplicarSalvas();
            menu.Mostrar(true, false, !string.IsNullOrEmpty(EstadoDemo.Carregar().nome));

            // medições automáticas antigas (-medir, -revisao) entram pelo menu da cidade, como antes
            // (05/11/2026, agente N: não depois de um reinício — o processo novo veio da volta ao menu, fica no menu)
            if ((Arg("-medir") || Arg("-revisao")) && !ReinicioMenu.DepoisDoReinicio) Ir(Escolha.MenuNaCidade);
            // 05/11/2026 (agente N): processo novo da volta ao menu (ReinicioMenu, -direto-menu) — tira a tela preta devagar
            ReinicioMenu.ClarearSeReiniciou();
            // voltou da cidade (percurso: reinício): solta o que ela deixou sem dono
            if (jaAbriu) StartCoroutine(Liberar());
            jaAbriu = true;
            Debug.Log("[MenuLeve] menu inicial sem a cidade carregada" + (ReinicioMenu.DepoisDoReinicio ? " (processo novo, depois de voltar da cidade)" : ""));
        }

        IEnumerator Liberar()
        {
            yield return Resources.UnloadUnusedAssets();
            System.GC.Collect();
        }

        void OnDestroy() { if (atual == this) atual = null; }

        // "Sair" no menu leve é um fechamento normal: sem isto a próxima abertura achava que o jogo tinha caído (QualidadeAuto
        // "recuperado" → Baixa), porque quem confirmava era só o Jogo da cidade
        void OnApplicationQuit() => QualidadeAuto.Confirmar();

        /// <summary>Escolheu Continuar/Começar: tela de carregamento e a ReeloCity carregando (o menu leve some com ela).</summary>
        void Ir(Escolha e)
        {
            if (indo) return;
            indo = true;
            // "Começar de novo" apaga o save (como o Reiniciar de JogoDemo) — nunca num teste (SemGravar/SemGravarTeste)
            if (e == Escolha.ComecarDeNovo && !EstadoDemo.SemGravar && !EstadoDemo.SemGravarTeste) EstadoDemo.Apagar();
            pedido = e;
            menu.Mostrar(false);
            carregando.Mostrar();
            carregando.Progresso(0f, "Abrindo a Reelo City...");
            DontDestroyOnLoad(gameObject);   // a barra fica na frente até a tela da cidade (ou a cutscene) aparecer por baixo
            StartCoroutine(Carregar());
        }

        IEnumerator Carregar()
        {
            yield return null;   // a tela de carregamento aparece antes de começar a ler o disco
            bool aditiva = !Single;
            cenaMenu = SceneManager.GetActiveScene();   // a Abertura (este objeto já está no DontDestroyOnLoad)
            // 06/11/2026 (agente QQ): na build otimizada a cidade vem do Addressables (CargaCidade.Enderecavel); no editor, das cenas do build
            var ini = CargaCidade.Iniciar();
            while (!ini.IsDone) yield return null;
            var carga = new CargaCidade.Carga(CIDADE, aditiva ? LoadSceneMode.Additive : LoadSceneMode.Single);
            float Progresso() => carga.Progresso;
            // leitura de 0 a 0,9 → barra até PARTE_CENA; a ativação (montar a cidade) trava alguns segundos com a barra parada
            // 05/11/2026 (agente I): a lista dos iniciadores AfterSceneLoad (reflexão sobre o Assembly-CSharp inteiro) é montada
            // aqui, aos poucos, com a barra andando — antes saía dentro do quadro da ativação da cidade (AoCarregar)
            var prep = PrepararIniciadores(); bool prepFalta = true;
            while (true)
            {
                if (prepFalta) prepFalta = prep.MoveNext();
                if (!prepFalta && Progresso() >= 0.9f && carregando.Mostrado >= PARTE_CENA - 0.01f) break;
                carregando.Progresso(Progresso() / 0.9f * PARTE_CENA, "Abrindo a Reelo City...");
                yield return null;
            }
            carregando.Progresso(PARTE_CENA, "Montando as ruas...");
            // aditiva: o que os AfterSceneLoad criaram na Abertura quando o menu abriu (IaNpc_GTA4, GTA4_CorpoAtivo...) sai agora,
            // como no Single (que destruía a Abertura antes do sceneLoaded) — senão o "já existe" deles achava a cópia do menu, a
            // cidade ficava sem a sua e a cópia sumia junto com a Abertura. Fica só a câmera do menu (desliga no AtivarCidade).
            if (aditiva)
                foreach (var r in cenaMenu.GetRootGameObjects())
                    if (camMenu == null || r != camMenu.gameObject) Destroy(r);
            yield return null; yield return null;
            progressoEntregue = pedido == Escolha.MenuNaCidade ? 0f : carregando.Mostrado;
            if (eventos != null) Destroy(eventos);   // a cidade cria o dela (HudUI)
            // o que já é do menu agora; o que nascer na Abertura durante a ativação (cena ativa ainda é ela no Awake/OnEnable da
            // cidade) vai para a cidade antes de a Abertura sair (MoverSobras)
            if (aditiva) { raizesMenu = new HashSet<int>(); foreach (var r in cenaMenu.GetRootGameObjects()) raizesMenu.Add(r.GetInstanceID()); }
            else raizesMenu = null;
            MedidorAtivacao.Comecar($"Continuar: cena lida, ativando a ReeloCity ({(aditiva ? "aditiva, por cima do menu" : "Single, como antes")}; o quadro seguinte monta a cidade)");
            var op = carga.Ativar();
            while (!op.isDone) { MedidorAtivacao.Quadro("ativação da cena"); yield return null; }
            // 06/11/2026 (agente JJ): o resto do Jogo.Start (interface, IniciarDemo — que monta a tela de carregamento da cidade)
            // anda pela FilaCarga nos quadros seguintes; esta tela fica na frente até a da cidade existir
            for (float tm = 0f; Jogo.MontandoInicio && tm < 60f; tm += Time.unscaledDeltaTime) { MedidorAtivacao.Quadro("ativação da cena (resto do Jogo.Start)"); yield return null; }
            // Jogo.Start já rodou: a tela de carregamento da cidade (mesmo visual, mesmo ponto da barra) ou a cutscene está por baixo
            MedidorAtivacao.Quadro("ativação da cena"); yield return null;
            MedidorAtivacao.Quadro("ativação da cena"); yield return null;
            if (aditiva) SoltarMenu();
            Destroy(gameObject);
        }

        /// <summary>
        /// 05/11/2026 (agente HH): logo que a cidade (aditiva) termina de integrar — antes da CargaCidade, dos instaladores e do
        /// Jogo.Start — ela vira a cena ativa (luz, céu e névoa dela; objetos novos nascem nela) e a câmera do menu desliga.
        /// </summary>
        static void AtivarCidade(Scene cena, LoadSceneMode modo)
        {
            if (cena.name != CIDADE || modo != LoadSceneMode.Additive || raizesMenu == null) return;
            if (SceneManager.GetActiveScene() != cena) SceneManager.SetActiveScene(cena);
            if (atual != null && atual.camMenu != null)
            {
                atual.camMenu.enabled = false;   // a câmera da cidade já existe; a do menu (só limpa a tela) não desenha por cima
                var al = atual.camMenu.GetComponent<AudioListener>(); if (al != null) al.enabled = false;
            }
            MoverSobras(cena);
        }

        /// <summary>Objetos que nasceram soltos na Abertura depois do Continuar (Awake/OnEnable da cidade) vão para a cidade.</summary>
        static int MoverSobras(Scene cidade)
        {
            if (raizesMenu == null || !cenaMenu.IsValid() || !cenaMenu.isLoaded || !cidade.IsValid() || cidade == cenaMenu) return 0;
            int n = 0;
            foreach (var r in cenaMenu.GetRootGameObjects())
            {
                if (raizesMenu.Contains(r.GetInstanceID())) continue;
                SceneManager.MoveGameObjectToScene(r, cidade);
                Debug.Log($"[MenuLeve] '{r.name}' nasceu na Abertura durante a ativação da cidade: movido para a ReeloCity");
                n++;
            }
            return n;
        }

        /// <summary>Jogo.Start já rodou e a tela da cidade está por baixo: a Abertura (só a câmera do menu) sai, sem limpar assets.</summary>
        void SoltarMenu()
        {
            var cidade = SceneManager.GetSceneByName(CIDADE);
            int n = MoverSobras(cidade);
            if (cenaMenu.IsValid() && cenaMenu.isLoaded && cenaMenu != cidade && SceneManager.sceneCount > 1)
                SceneManager.UnloadSceneAsync(cenaMenu);
            Debug.Log($"[Ativacao] cidade aditiva: Abertura descarregada por baixo da barra ({n} sobras movidas agora)");
            raizesMenu = null; cenaMenu = default;
        }

        /// <summary>Chama de novo os AfterSceneLoad do jogo, agora com a ReeloCity ativa (no mesmo momento em que a Unity chamaria: depois do Awake, antes do Start).</summary>
        static void AoCarregar(Scene cena, LoadSceneMode modo)
        {
            if (cena.name != CIDADE) return;
            // fica inscrito: "Começar de novo" recarrega a cidade e os AfterSceneLoad precisam rodar de novo.
            // 04/11/2026: os 19 sistemas ligados no Mundo/CargaCidade (moradores, animais, trânsito, multidão, ciclo dia/noite…)
            // já rodam uma vez por carga sozinhos — aqui eles não duplicam (CargaCidade.Primeira). Isto continua necessário para
            // os AfterSceneLoad que não estão nele: DiretorPopulacao (GTA4), InstaladorIaNpc e GatilhosCorpo/MontagemCorpo
            // (todos com guarda contra duplicar). Os Instalador* com sceneLoaded próprio também têm guarda.
            SceneManager.SetActiveScene(cena);
            // 05/11/2026 (agente I): lista pronta desde a leitura da cena (PrepararIniciadores); sem ela (editor, recarga direta) monta aqui
            if (iniciadores == null) { var e = PrepararIniciadores(); while (e.MoveNext()) { } }
            foreach (var m in iniciadores)
            {
                float ti = Time.realtimeSinceStartup;   // 06/11/2026 (agente JJ): quem pesa entre os iniciadores (só ≥ 15 ms no log)
                try { m.Invoke(null, null); }
                catch (System.Exception e) { Debug.LogException(e); }
                MedidorAtivacao.Sistema("iniciador " + m.DeclaringType?.Name + "." + m.Name, (Time.realtimeSinceStartup - ti) * 1000f);
            }
            MedidorAtivacao.Marcar($"iniciadores AfterSceneLoad ({iniciadores.Count})");
        }

        /// <summary>Métodos [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] do jogo (sem parâmetros), na ordem do assembly.</summary>
        static List<MethodInfo> iniciadores;

        /// <summary>
        /// Monta <see cref="iniciadores"/> uma vez por sessão, ~200 tipos por quadro (05/11/2026: antes a reflexão sobre o assembly
        /// inteiro rodava dentro do quadro da ativação da cidade, a cada carga). Mesma lista e mesma ordem de antes.
        /// </summary>
        static IEnumerator PrepararIniciadores()
        {
            if (iniciadores != null) yield break;
            var tipos = typeof(TelaAbertura).Assembly.GetTypes();
            var lista = new List<MethodInfo>();
            for (int i = 0; i < tipos.Length; i++)
            {
                var tipo = tipos[i];
                if (tipo.Name == "TesteGenies" || tipo.Name == "LodPersonagens") continue;   // não dependem da cena (já rodaram)
                foreach (var m in tipo.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var a = m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
                    if (a == null || a.loadType != RuntimeInitializeLoadType.AfterSceneLoad || m.GetParameters().Length > 0) continue;
                    lista.Add(m);
                }
                if (i % 200 == 199) yield return null;
            }
            iniciadores = lista;
        }
    }
}

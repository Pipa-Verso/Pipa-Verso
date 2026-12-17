# PP (06/11/2026): aplica a passagem de cena (menu → quarto, quarto → cidade) no TelaAbertura.cs
import sys
p = sys.argv[1]
s = open(p, encoding='utf-8', newline='').read()


def rep(a, b):
    global s
    CR, LF = chr(13), chr(10)
    for eol in (CR + LF, LF):
        aa, bb = a.replace(LF, eol), b.replace(LF, eol)
        if s.count(aa) == 1: s = s.replace(aa, bb); return
    raise SystemExit(f'trecho nao achado 1 vez: {a[:80]!r}')


rep('''        public const string CIDADE = "ReeloCity", CENA = "Abertura", CAMINHO = "Assets/PipaVerse/Cenas/Abertura.unity";''',
'''        public const string CIDADE = "ReeloCity", CENA = "Abertura", CAMINHO = "Assets/PipaVerse/Cenas/Abertura.unity";
        /// <summary>
        /// 06/11/2026 (agente PP, LEI do Eduardo: "a cena do quarto abre SÓ o quarto"): o quarto do Prólogo é uma cena própria, sem a
        /// cidade. Jogo novo (Começar / Começar de novo) e Continuar com o Prólogo por fazer abrem só ela; ao sair pela porta do quarto
        /// a cidade carrega por <see cref="Passar"/> (o quarto sai da memória antes de a cidade começar a ser lida).
        /// </summary>
        public const string QUARTO = "Quarto", CAMINHO_QUARTO = "Assets/PipaVerse/Cenas/Quarto.unity";''')
rep('''        public enum Escolha { Nenhuma, Continuar, Comecar, ComecarDeNovo, MenuNaCidade }''',
'''        public enum Escolha { Nenhuma, Continuar, Comecar, ComecarDeNovo, MenuNaCidade,
            /// <summary>06/11/2026 (PP): veio do quarto do Prólogo pela porta — a cidade continua o Prólogo na calçada (reencontro).</summary>
            PrologoNaRua }''')
rep('''        static TelaAbertura atual;
        static bool jaAbriu;
''', '''        static TelaAbertura atual;
        static bool jaAbriu;
        /// <summary>06/11/2026 (PP): passagem pedida por <see cref="Passar"/> (cena e escolha) para o próximo TelaAbertura que nascer.</summary>
        static string cenaPassagem; static Escolha pedidoPassagem;
        /// <summary>Cena que está sendo carregada agora (a cidade ou o quarto).</summary>
        static string alvoCarga = CIDADE;
        string alvo = CIDADE;
        bool passagem;
''')
rep('''            pedido = Escolha.Nenhuma; progressoEntregue = 0f; atual = null; jaAbriu = false; iniciadores = null; raizesMenu = null; cenaMenu = default;''',
'''            pedido = Escolha.Nenhuma; progressoEntregue = 0f; atual = null; jaAbriu = false; iniciadores = null; raizesMenu = null; cenaMenu = default;
            cenaPassagem = null; pedidoPassagem = Escolha.Nenhuma; alvoCarga = CIDADE;''')
rep('''        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;

        void Start()
        {
            atual = this;
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            if (PercursoTeste.Pedido) PercursoTeste.Comecar(false);
''', '''        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;

        /// <summary>06/11/2026 (PP): a cena do quarto do Prólogo está na build (sem ela tudo segue pela cidade, como antes).</summary>
        public static bool QuartoNoBuild => Application.CanStreamedLevelBeLoaded(QUARTO);

        /// <summary>
        /// 06/11/2026 (PP): troca de cena com a mesma tela de carregamento do menu leve, de dentro do jogo (quarto → cidade). Tudo o
        /// que é da cena atual sai e a memória é liberada ANTES de a próxima começar a ser lida; a próxima entra por cima e a anterior
        /// (vazia) é descarregada. A escolha <paramref name="e"/> chega ao Jogo da cena nova por <see cref="TomarPedido"/>.
        /// Devolve false se a cena não está na build.
        /// </summary>
        public static bool Passar(string cena, Escolha e)
        {
            if (atual != null && atual.indo) return true;
            if (!Application.CanStreamedLevelBeLoaded(cena)) { Debug.LogError($"[MenuLeve] cena {cena} não está na build"); return false; }
            cenaPassagem = cena; pedidoPassagem = e;
            new GameObject("PassagemDeCena").AddComponent<TelaAbertura>();   // o Start dele monta a tela e carrega
            return true;
        }

        /// <summary>
        /// 06/11/2026 (PP): para onde vai a escolha do menu. Jogo novo e Continuar com o Prólogo por fazer vão para o quarto (sem a
        /// cidade); o resto (e o percurso de teste, que mede a cidade) vai para a cidade.
        /// </summary>
        static string CenaDaEscolha(Escolha e)
        {
            if (!QuartoNoBuild) return CIDADE;
            if (e == Escolha.Comecar || e == Escolha.ComecarDeNovo) return QUARTO;
            if (e == Escolha.Continuar && !PercursoTeste.Pedido)
            {
                var s = EstadoDemo.Carregar();
                if (s.campanha == null || !s.campanha.prologoConcluido) return QUARTO;
            }
            return CIDADE;
        }

        string TextoAbrindo => alvo == QUARTO ? "Abrindo o quarto..." : "Abrindo a Reelo City...";

        void Start()
        {
            atual = this;
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            if (cenaPassagem != null) { ComecarPassagem(); return; }
            if (PercursoTeste.Pedido) PercursoTeste.Comecar(false);
''')
old_cam = '''            var cam = camMenu = new GameObject("camera_menu").AddComponent<Camera>();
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
'''
rep(old_cam, '''            var canvas = CameraECanvas();
''')
rep('''        IEnumerator Liberar()
        {''', '''        /// <summary>Câmera que só limpa a tela e o canvas da tela (menu e carregamento).</summary>
        Canvas CameraECanvas()
        {
''' + old_cam + '''            return canvas;
        }

        /// <summary>06/11/2026 (PP): passagem de dentro do jogo (<see cref="Passar"/>): sem menu, só a tela de carregamento.</summary>
        void ComecarPassagem()
        {
            var cena = cenaPassagem; var e = pedidoPassagem;
            cenaPassagem = null; pedidoPassagem = Escolha.Nenhuma;
            passagem = true;
            var canvas = CameraECanvas();
            carregando = gameObject.AddComponent<TelaCarregando>();
            carregando.Configurar(canvas);
            Debug.Log($"[MenuLeve] passagem de {SceneManager.GetActiveScene().name} para {cena} ({e})");
            Ir(e, cena);
        }

        IEnumerator Liberar()
        {''')
rep('''        void Ir(Escolha e)
        {
            if (indo) return;
            indo = true;
            // "Começar de novo" apaga o save (como o Reiniciar de JogoDemo) — nunca num teste (SemGravar/SemGravarTeste)
            if (e == Escolha.ComecarDeNovo && !EstadoDemo.SemGravar && !EstadoDemo.SemGravarTeste) EstadoDemo.Apagar();
            pedido = e;
            menu.Mostrar(false);
            carregando.Mostrar();
            carregando.Progresso(0f, "Abrindo a Reelo City...");''', '''        void Ir(Escolha e, string cena = null)
        {
            if (indo) return;
            indo = true;
            // "Começar de novo" apaga o save (como o Reiniciar de JogoDemo) — nunca num teste (SemGravar/SemGravarTeste)
            if (e == Escolha.ComecarDeNovo && !EstadoDemo.SemGravar && !EstadoDemo.SemGravarTeste) EstadoDemo.Apagar();
            alvo = cena ?? CenaDaEscolha(e);   // 06/11/2026 (PP): jogo novo → só o quarto do Prólogo
            pedido = e;
            if (menu != null) menu.Mostrar(false);
            carregando.Mostrar();
            carregando.Progresso(0f, TextoAbrindo);''')
rep('''            yield return null;   // a tela de carregamento aparece antes de começar a ler o disco
            bool aditiva = !Single;
            cenaMenu = SceneManager.GetActiveScene();   // a Abertura (este objeto já está no DontDestroyOnLoad)
            var op = SceneManager.LoadSceneAsync(CIDADE, aditiva ? LoadSceneMode.Additive : LoadSceneMode.Single);''', '''            yield return null;   // a tela de carregamento aparece antes de começar a ler o disco
            bool aditiva = !Single;
            cenaMenu = SceneManager.GetActiveScene();   // a Abertura (este objeto já está no DontDestroyOnLoad)
            alvoCarga = alvo;
            if (passagem)
            {
                // 06/11/2026 (PP): saindo do quarto (ou de outra cena do jogo): tudo dela sai e a memória é liberada ANTES de ler a
                // cidade — o pico de RAM/vídeo é o da cidade sozinha, não quarto + cidade. Fica só a câmera desta tela.
                var t0 = Time.realtimeSinceStartup;
                foreach (var r in cenaMenu.GetRootGameObjects())
                    if (camMenu == null || r != camMenu.gameObject) Destroy(r);
                yield return null;
                yield return Resources.UnloadUnusedAssets();
                System.GC.Collect();
                Debug.Log($"[MenuLeve] {cenaMenu.name} esvaziada e memória liberada em {(Time.realtimeSinceStartup - t0) * 1000f:F0} ms antes de ler {alvo}");
                yield return null;
            }
            var op = SceneManager.LoadSceneAsync(alvo, aditiva ? LoadSceneMode.Additive : LoadSceneMode.Single);''')
rep('''                carregando.Progresso(op.progress / 0.9f * PARTE_CENA, "Abrindo a Reelo City...");''',
    '''                carregando.Progresso(op.progress / 0.9f * PARTE_CENA, TextoAbrindo);''')
rep('''            carregando.Progresso(PARTE_CENA, "Montando as ruas...");''',
    '''            carregando.Progresso(PARTE_CENA, alvo == QUARTO ? "Arrumando o quarto..." : "Montando as ruas...");''')
rep('''            MedidorAtivacao.Comecar($"Continuar: cena lida, ativando a ReeloCity ({(aditiva ? "aditiva, por cima do menu" : "Single, como antes")}; o quadro seguinte monta a cidade)");''',
    '''            MedidorAtivacao.Comecar($"{pedido}: cena lida, ativando a {alvo} ({(aditiva ? "aditiva, por cima do menu" : "Single, como antes")}; o quadro seguinte monta a cena)");''')
rep('''            if (cena.name != CIDADE || modo != LoadSceneMode.Additive || raizesMenu == null) return;''',
    '''            if (cena.name != alvoCarga || modo != LoadSceneMode.Additive || raizesMenu == null) return;''')
rep('''                Debug.Log($"[MenuLeve] '{r.name}' nasceu na Abertura durante a ativação da cidade: movido para a ReeloCity");''',
    '''                Debug.Log($"[MenuLeve] '{r.name}' nasceu na {cenaMenu.name} durante a ativação de {cidade.name}: movido para lá");''')
rep('''            var cidade = SceneManager.GetSceneByName(CIDADE);
            int n = MoverSobras(cidade);
            if (cenaMenu.IsValid() && cenaMenu.isLoaded && cenaMenu != cidade && SceneManager.sceneCount > 1)
                SceneManager.UnloadSceneAsync(cenaMenu);
            Debug.Log($"[Ativacao] cidade aditiva: Abertura descarregada por baixo da barra ({n} sobras movidas agora)");''', '''            var cidade = SceneManager.GetSceneByName(alvo);
            int n = MoverSobras(cidade);
            string nomeMenu = cenaMenu.IsValid() ? cenaMenu.name : "?";
            if (cenaMenu.IsValid() && cenaMenu.isLoaded && cenaMenu != cidade && SceneManager.sceneCount > 1)
                SceneManager.UnloadSceneAsync(cenaMenu);
            Debug.Log($"[Ativacao] {alvo} aditiva: {nomeMenu} descarregada por baixo da barra ({n} sobras movidas agora)");''')
open(p, 'w', encoding='utf-8', newline='').write(s)
print('ok')

# ganchos de teste e passagem para a cidade sem checar a build (a cidade pode vir por Addressables, buildIndex -1)
s = open(p, encoding='utf-8', newline='').read()
rep('''            if (!Application.CanStreamedLevelBeLoaded(cena)) { Debug.LogError($"[MenuLeve] cena {cena} não está na build"); return false; }''',
    '''            if (cena != CIDADE && !Application.CanStreamedLevelBeLoaded(cena)) { Debug.LogError($"[MenuLeve] cena {cena} não está na build"); return false; }''')
rep('''        public static void PercursoContinuar() { if (atual != null) atual.Ir(Escolha.Continuar); }''',
    '''        public static void PercursoContinuar() { if (atual != null) atual.Ir(Escolha.Continuar); }
        /// <summary>06/11/2026 (PP, teste do quarto): o mesmo que clicar em "Começar".</summary>
        public static void PercursoComecar() { if (atual != null) atual.Ir(Escolha.Comecar); }''')
open(p, 'w', encoding='utf-8', newline='').write(s)
print('ok ganchos')

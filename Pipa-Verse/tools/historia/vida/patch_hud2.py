import os
AQUI = os.path.dirname(os.path.abspath(__file__))
N = os.path.join(AQUI, "novo")


def ed(p, a, b, n=1):
    p = os.path.join(N, p)
    s = open(p, encoding="utf-8-sig").read()
    assert s.count(a) == n, (p, s.count(a), a[:70])
    open(p, "w", encoding="utf-8-sig").write(s.replace(a, b))


H = "HudUI.cs"
# ---------------- 1) missão atual: embaixo, 5 s quando a missão começa
ed(H, '''            objetivoRt = Pv.CartaoEm(root, "objetivo", new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(560, 62), null, 20f, 5f);   // abaixo do Réelo Rubi''',
   '''            // 16/10/2026 (Eduardo): a missão aparece embaixo, por 5 s, quando começa
            objetivoRt = Pv.CartaoEm(root, "objetivo", new Vector2(0.5f, 0f), new Vector2(0, 160), new Vector2(560, 62), null, 20f, 5f);''')
# ---------------- 4) dica creme: embaixo
ed(H, '''            dicaRt = Pv.CartaoEm(root, "dica", new Vector2(0.5f, 1f), new Vector2(0, -142), new Vector2(580, 34), Pv.Creme, 17f, 3f);''',
   '''            dicaRt = Pv.CartaoEm(root, "dica", new Vector2(0.5f, 0f), new Vector2(0, 116), new Vector2(580, 34), Pv.Creme, 17f, 3f);   // embaixo (16/10/2026)''')
ed(H, '''        public void Objetivo(string texto)
        {
            objetivoTxt.text = texto;
            objetivoRt.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        }''', '''        /// <summary>Segundos que o cartão da missão fica na tela quando aparece (16/10/2026: 5 s, só no começo da missão).</summary>
        public const float OBJETIVO_S = 5f;
        float objetivoTimer;
        /// <summary>Objetivo atual (continua valendo mesmo com o cartão escondido).</summary>
        public string ObjetivoAtual => objetivoTxt.text;

        /// <summary>
        /// Objetivo da missão. Texto novo com <paramref name="mostrar"/> aparece embaixo por 5 s e some; "" esconde.
        /// O motor da campanha só mostra o primeiro objetivo de cada missão (o começo dela).
        /// </summary>
        public void Objetivo(string texto, bool mostrar = true)
        {
            bool novo = texto != objetivoTxt.text;
            objetivoTxt.text = texto;
            if (string.IsNullOrEmpty(texto)) { objetivoRt.gameObject.SetActive(false); objetivoTimer = 0f; return; }
            if (novo && mostrar) { objetivoRt.gameObject.SetActive(true); objetivoTimer = OBJETIVO_S; }
        }''')
ed(H, '''        void Update()
        {
            if (toastTimer > 0f)''', '''        void Update()
        {
            if (objetivoTimer > 0f)
            {
                objetivoTimer -= Time.deltaTime;
                if (objetivoTimer <= 0f) objetivoRt.gameObject.SetActive(false);
            }
            if (toastTimer > 0f)''')
# ---------------- 2) aviso de tecla: o cartão cresce com o texto (quebra em linhas, até 620 de largura)
ed(H, '''        public void Prompt(string texto)
        {
            if (promptTxt.text != texto) promptTxt.text = texto;
            promptRt.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        }''', '''        public void Prompt(string texto)
        {
            if (promptTxt.text != texto)
            {
                promptTxt.text = texto;
                // 16/10/2026: o texto não sai mais do cartão — largura pelo texto (máx. 620) e altura pelas linhas
                promptTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                float w = Mathf.Min(promptTxt.preferredWidth + 40f, 620f);
                promptTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                promptRt.sizeDelta = new Vector2(w, 34f);
                var g = promptTxt.cachedTextGeneratorForLayout;
                var cfg = promptTxt.GetGenerationSettings(new Vector2(w - 24f, 0f));
                float h = g.GetPreferredHeight(texto, cfg) / promptTxt.pixelsPerUnit;
                promptRt.sizeDelta = new Vector2(w, Mathf.Max(34f, h + 14f));
            }
            promptRt.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        }''')
# ---------------- 3) "Sua pipa": pequeno, da largura do GPS (168), logo acima dele (e da pílula da distância da rota)
ed(H, '''            kitePanel = Pv.CartaoEm(root, "kite", new Vector2(0f, 1f), new Vector2(16, -112), new Vector2(244, 214), null, 18f, 5f);''',
   '''            kitePanel = Pv.CartaoEm(root, "kite", new Vector2(1f, 0f), new Vector2(-16, 16 + 168 + 48), new Vector2(244, 214), null, 18f, 5f);
            kitePanel.localScale = Vector3.one * (168f / 244f);   // 16/10/2026: mesma largura do minimapa, em cima dele''')

# ---------------- motor da campanha: só o primeiro objetivo da missão aparece
M = "MotorHistoria.cs"
ed(M, '''        int geracao;''', '''        int geracao;
        /// <summary>A missão acabou de começar: o próximo objetivo aparece na tela (5 s); os seguintes só ficam guardados.</summary>
        bool mostrarObjetivo;''')
ed(M, '''            emMissao = true;
            geracao++;''', '''            emMissao = true;
            geracao++;
            mostrarObjetivo = true;''')
ed(M, '''                case "objetivo":
                    hud?.Objetivo(Texto((string)p["texto"]));''', '''                case "objetivo":
                    hud?.Objetivo(Texto((string)p["texto"]), mostrarObjetivo); mostrarObjetivo = false;''')
ed(M, '''                    if (p["objetivo"] != null) hud?.Objetivo(Texto((string)p["objetivo"]));
                    if ((bool?)p["gps"] ?? true)''', '''                    if (p["objetivo"] != null) { hud?.Objetivo(Texto((string)p["objetivo"]), mostrarObjetivo); mostrarObjetivo = false; }
                    if ((bool?)p["gps"] ?? true)''')
ed(M, '''                    if (p["objetivo"] != null) hud?.Objetivo(Texto((string)p["objetivo"]));
                    interativo =''', '''                    if (p["objetivo"] != null) { hud?.Objetivo(Texto((string)p["objetivo"]), mostrarObjetivo); mostrarObjetivo = false; }
                    interativo =''')

# ---------------- controles da bike/skate: só nos 5 s depois de montar
J = "JogoDemo.cs"
ed(J, '''        void DemoDepoisDaEntrada()
        {''', '''        /// <summary>16/10/2026: os controles da bike/skate aparecem só nos 5 s depois de montar.</summary>
        const float DICA_MONTAR_S = 5f;
        float montouBikeEm = -99f, montouSkateEm = -99f;
        bool estavaNaBike, estavaNoSkate;

        void DemoDepoisDaEntrada()
        {
            bool naBike = pedalar != null && pedalar.Ativo && !pedalar.Animando, noSkate = skate != null && skate.Ativo;
            if (naBike && !estavaNaBike) montouBikeEm = Time.time;
            if (noSkate && !estavaNoSkate) montouSkateEm = Time.time;
            estavaNaBike = naBike; estavaNoSkate = noSkate;''')
ed(J, '''                hud.Prompt(pedalar.Animando ? "" : "E  descer da bike   ·   W pedala   ·   S freia   ·   A/D vira   ·   Shift acelera   ·   Espaço pula (A/D = de lado)   ·   C empina");   // montando/descendo: sem dica''',
   '''                hud.Prompt(pedalar.Animando || Time.time - montouBikeEm > DICA_MONTAR_S ? "" : "E  descer da bike   ·   W pedala   ·   S freia   ·   A/D vira   ·   Shift acelera   ·   Espaço pula (A/D = de lado)   ·   C empina");   // montando/descendo: sem dica''')
ed(J, '''                hud.Prompt("E  descer do skate   ·   Shift rema   ·   S freia   ·   A/D vira   ·   Espaço ollie");''',
   '''                hud.Prompt(Time.time - montouSkateEm > DICA_MONTAR_S ? "" : "E  descer do skate   ·   Shift rema   ·   S freia   ·   A/D vira   ·   Espaço ollie");''')
print("ok")

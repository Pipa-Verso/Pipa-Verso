TROCAS = [
("""            UIUtil.Ancorar(cc, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(470, 384));""",
"""            UIUtil.Ancorar(cc, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(470, 472));   // 08/12/2026: + linha Tela cheia (era 384)"""),
("""            LinhaDiaNoite(cp, -204);
""",
"""            LinhaDiaNoite(cp, -204);
            Pv.LinhaTracejada(cp, -292, 420);
            LinhaTelaCheia(cp, -300);   // 08/12/2026 (Eduardo: "tá faltando a opção de deixar no modo tela cheia")
"""),
("""        void AbrirConfig(bool v) { config.gameObject.SetActive(v); if (v) { config.SetAsLastSibling(); MarcarModo(); } }""",
"""        void AbrirConfig(bool v) { config.gameObject.SetActive(v); if (v) { config.SetAsLastSibling(); MarcarModo(); MarcarTela(TelaCheiaAgora); } }

        // ------------------------------------------------ tela cheia (08/12/2026, Eduardo: "tá faltando a opção de deixar no modo tela cheia")
        /// <summary>Escolha guardada: 1 = tela cheia, 0 = janela (a própria Unity também lembra o modo entre as sessões).</summary>
        public const string CHAVE_TELA = "pipaverse.telacheia";
        readonly Image[] faceTela = new Image[2];
        /// <summary>A janela está em tela cheia agora (qualquer modo que não seja janela).</summary>
        public static bool TelaCheiaAgora => Screen.fullScreenMode != FullScreenMode.Windowed;

        /// <summary>Linha "Tela cheia": dois botões (Tela cheia, Janela); o escolhido fica amarelo. Mouse e toque.</summary>
        void LinhaTelaCheia(Transform pai, float y)
        {
            var r = Pv.Texto(pai, "rot_telacheia", "Tela", 15, Pv.Tinta);
            UIUtil.Ancorar(r.rectTransform, new Vector2(0, 1), new Vector2(26, y), new Vector2(210, 30));
            string[] nomes = { "Tela cheia", "Janela" };
            for (int i = 0; i < 2; i++)
            {
                bool cheia = i == 0;
                var b = Pv.Botao(pai, "tela_" + i, nomes[i], Color.white, () => EscolherTela(cheia), 202, 44, 18);
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(26 + i * 214, y - 36), new Vector2(202, 44));
                faceTela[i] = (Image)b.targetGraphic;
            }
            MarcarTela(TelaCheiaAgora);
        }

        /// <summary>Tela cheia na resolução do monitor (janela sem bordas, como o jogo abre) ou janela com 80 % do monitor.</summary>
        public static void AplicarTela(bool cheia)
        {
            // resolução do monitor (Display.main; se vier estranha, a resolução atual da tela)
            int w = Display.main.systemWidth, h = Display.main.systemHeight;
            if (w < 640 || h < 480) { w = Screen.currentResolution.width; h = Screen.currentResolution.height; }
            if (cheia) Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(Mathf.RoundToInt(w * 0.8f), Mathf.RoundToInt(h * 0.8f), FullScreenMode.Windowed);
            Debug.Log($"[Tela] {(cheia ? "tela cheia" : "janela")} pedida ({w}x{h})");
        }

        /// <summary>Ao abrir o .exe: vale a escolha guardada (sem escolha, fica como o jogo abre: tela cheia).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TelaGuardada()
        {
#if !UNITY_EDITOR
            int v = PlayerPrefs.GetInt(CHAVE_TELA, -1);
            if (v >= 0 && (v == 1) != TelaCheiaAgora) AplicarTela(v == 1);
#endif
        }

        void EscolherTela(bool cheia)
        {
            AplicarTela(cheia);
            if (!EstadoDemo.SemGravar && !EstadoDemo.SemGravarTeste) { PlayerPrefs.SetInt(CHAVE_TELA, cheia ? 1 : 0); PlayerPrefs.Save(); }   // teste não muda a escolha dele
            MarcarTela(cheia);
        }

        /// <summary>Botão escolhido em amarelo (a troca de modo só vale no quadro seguinte, então quem chama diz qual).</summary>
        void MarcarTela(bool cheia)
        {
            if (faceTela[0] != null) faceTela[0].color = cheia ? Pv.Amarelo : Color.white;
            if (faceTela[1] != null) faceTela[1].color = cheia ? Color.white : Pv.Amarelo;
        }"""),
]

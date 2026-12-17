import os
AQUI = os.path.dirname(os.path.abspath(__file__))
N = os.path.join(AQUI, "novo")


def ed(p, a, b, n=1):
    p = os.path.join(N, p)
    s = open(p, encoding="utf-8-sig").read()
    assert s.count(a) == n, (p, s.count(a), a[:70])
    open(p, "w", encoding="utf-8-sig").write(s.replace(a, b))


H = "HudUI.cs"
ed(H, '''        RectTransform objetivoRt, dicaRt, promptRt, moedasRt;
        Text objetivoTxt, dicaTxt, promptTxt, moedasTxt;''', '''        RectTransform objetivoRt, dicaRt, promptRt;
        Text objetivoTxt, dicaTxt, promptTxt;
        // 16/10/2026 — status do jogador igual à imagem do Eduardo: retrato do avatar, barra de vida ao lado,
        // Réelo Coin embaixo dela (alto à esquerda) e Réelo Rubi no alto do meio
        RectTransform statusRt, vidaCheio, rubiRt;
        Text coinRotulo, coinValor, rubiRotulo, rubiValor;
        /// <summary>Retrato do avatar (o Jogo põe a foto do personagem aqui).</summary>
        public RawImage retrato;
        const float VIDA_X0 = 40f, VIDA_X1 = 250f;''')

ed(H, '''            // painel da pipa (alto à esquerda)
            kitePanel = Pv.CartaoEm(root, "kite", new Vector2(0f, 1f), new Vector2(16, -16), new Vector2(244, 214), null, 18f, 5f);''',
   '''            // painel da pipa (alto à esquerda, abaixo do retrato e das barras do status)
            kitePanel = Pv.CartaoEm(root, "kite", new Vector2(0f, 1f), new Vector2(16, -112), new Vector2(244, 214), null, 18f, 5f);''')
ed(H, '''            objetivoRt = Pv.CartaoEm(root, "objetivo", new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(560, 62), null, 20f, 5f);''',
   '''            objetivoRt = Pv.CartaoEm(root, "objetivo", new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(560, 62), null, 20f, 5f);   // abaixo do Réelo Rubi''')
ed(H, '''            dicaRt = Pv.CartaoEm(root, "dica", new Vector2(0.5f, 1f), new Vector2(0, -86), new Vector2(580, 34), Pv.Creme, 17f, 3f);''',
   '''            dicaRt = Pv.CartaoEm(root, "dica", new Vector2(0.5f, 1f), new Vector2(0, -142), new Vector2(580, 34), Pv.Creme, 17f, 3f);''')
ed(H, '''            // moedas (ao lado do vento)
            moedasRt = Pv.CartaoEm(root, "moedas", new Vector2(1f, 1f), new Vector2(-182, -16), new Vector2(250, 38), null, 19f, 4f);
            moedasTxt = Pv.Texto(moedasRt, "t", "", 14, Pv.Tinta, TextAnchor.MiddleCenter);
            UIUtil.Esticar(moedasTxt.rectTransform, 8);
            ConfigurarToque(root);''', '''            ConstruirStatus(root);
            ConfigurarToque(root);''')

ed(H, '''        public void Moedas(int coins, int rubis)
        {
            moedasTxt.text = $"<color=#ed7e2e>●</color> {coins} Reelo Coins   <color=#5a93ea>◆</color> {rubis} Reelo Rubi";
        }''', '''        public void Moedas(int coins, int rubis)
        {
            coinValor.text = coins.ToString();
            rubiValor.text = rubis.ToString();
            // o número vem logo depois do rótulo, como na imagem
            var r = coinValor.rectTransform; r.anchoredPosition = new Vector2(42f + coinRotulo.preferredWidth + 9f, r.anchoredPosition.y);
            var q = rubiValor.rectTransform; q.anchoredPosition = new Vector2(45f + rubiRotulo.preferredWidth + 22f, q.anchoredPosition.y);
        }

        /// <summary>Barra de vida (0..1): o verde encolhe da direita para a esquerda.</summary>
        public void Vida(float v)
        {
            float w = Mathf.Lerp(18f, VIDA_X1 - VIDA_X0, Mathf.Clamp01(v));
            vidaCheio.sizeDelta = new Vector2(w, vidaCheio.sizeDelta.y);
            vidaCheio.gameObject.SetActive(v > 0.001f);
        }

        /// <summary>Mostra/esconde o status (retrato, vida, Coin e Rubi).</summary>
        public void MostrarStatus(bool v) { if (statusRt.gameObject.activeSelf != v) statusRt.gameObject.SetActive(v); }

        static Font nunito700, nunito800;
        static Sprite SpriteHud(string nome, Vector4 borda = default)
        {
            var t = Resources.Load<Texture2D>("Hud/" + nome);
            if (t == null) { Debug.LogWarning($"[HUD] falta Resources/Hud/{nome}"); return null; }
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect, borda);
        }

        static Image ImagemHud(Transform pai, string nome, Sprite s, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(pai, false);
            var im = go.GetComponent<Image>(); im.sprite = s; im.raycastTarget = false;
            UIUtil.Ancorar(im.rectTransform, new Vector2(0f, 1f), pos, tam);
            return im;
        }

        static Text TextoHud(Transform pai, string nome, string texto, Font f, int tam, Vector2 pos, Vector2 caixa)
        {
            var go = new GameObject(nome, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(pai, false);
            var t = go.GetComponent<Text>(); t.text = texto; t.font = f != null ? f : UIUtil.Fonte; t.fontSize = tam; t.color = Color.white;
            t.alignment = TextAnchor.MiddleLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.raycastTarget = false;
            UIUtil.Ancorar(t.rectTransform, new Vector2(0f, 1f), pos, caixa);
            return t;
        }

        /// <summary>
        /// Medidas da imagem do Eduardo (1600×900) × 0,8 = referência do HUD (1280×720): retrato 84×84 a 20/16 do canto;
        /// vida 260×36 ao lado; Réelo Coin 176×40 embaixo; Réelo Rubi 170×42 centrado no alto.
        /// </summary>
        void ConstruirStatus(Transform root)
        {
            nunito700 ??= Resources.Load<Font>("Fontes/Nunito-Bold");
            nunito800 ??= Resources.Load<Font>("Fontes/Nunito-ExtraBold");
            statusRt = UIUtil.Vazio(root, "status");
            UIUtil.Esticar(statusRt);
            // retrato: foto do avatar no miolo arredondado + moldura azul-marinho
            var mascara = ImagemHud(statusRt, "retrato", SpriteHud("hud_retrato_mascara"), new Vector2(25f, -21f), new Vector2(74f, 74f));
            mascara.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            mascara.color = new Color(0.56f, 0.76f, 0.94f);   // céu atrás do avatar enquanto a foto não chega
            var rgo = new GameObject("foto", typeof(RectTransform), typeof(RawImage));
            rgo.transform.SetParent(mascara.transform, false);
            retrato = rgo.GetComponent<RawImage>(); retrato.raycastTarget = false; retrato.color = new Color(1, 1, 1, 0);
            UIUtil.Esticar(retrato.rectTransform);
            ImagemHud(statusRt, "moldura", SpriteHud("hud_retrato_moldura"), new Vector2(20f, -16f), new Vector2(84f, 84f));
            // vida
            var vida = ImagemHud(statusRt, "vida", SpriteHud("hud_vida"), new Vector2(111f, -21f), new Vector2(260f, 36f));
            var cheio = ImagemHud(vida.transform, "cheio", SpriteHud("hud_vida_cheio", new Vector4(36f, 0f, 36f, 0f)), new Vector2(VIDA_X0, -9f), new Vector2(VIDA_X1 - VIDA_X0, 18f));
            cheio.type = Image.Type.Sliced;
            vidaCheio = cheio.rectTransform;
            // Réelo Coin
            var coin = ImagemHud(statusRt, "coin", SpriteHud("hud_coin"), new Vector2(111f, -59f), new Vector2(176f, 40f));
            coinRotulo = TextoHud(coin.transform, "rotulo", "Réelo Coin", nunito700, 14, new Vector2(42f, -2f), new Vector2(90f, 40f));
            coinValor = TextoHud(coin.transform, "valor", "0", nunito800, 20, new Vector2(120f, -1f), new Vector2(60f, 40f));
            // Réelo Rubi (alto, no meio)
            var rubi = ImagemHud(statusRt, "rubi", SpriteHud("hud_rubi"), Vector2.zero, new Vector2(170f, 42f));
            UIUtil.Ancorar(rubi.rectTransform, new Vector2(0.5f, 1f), new Vector2(3f, -21f), new Vector2(170f, 42f));
            rubiRt = rubi.rectTransform;
            rubiRotulo = TextoHud(rubi.transform, "rotulo", "Réelo Rubi", nunito700, 14, new Vector2(45f, -2f), new Vector2(90f, 42f));
            rubiValor = TextoHud(rubi.transform, "valor", "0", nunito800, 20, new Vector2(140f, -1f), new Vector2(30f, 42f));
            Vida(1f);
        }''')

# o Prólogo esconde o status junto com vento e relógio (antes: a pílula "moedas")
ed("JogoPrologo.cs", '''                    if (t.name == "moedas" || t.name == "wind") lista.Add(t.gameObject);''',
   '''                    if (t.name == "status" || t.name == "wind") lista.Add(t.gameObject);   // 16/10/2026: "status" (retrato, vida, Coin, Rubi) substituiu "moedas"''')

# ---------------- JogoVida: usa a barra do HUD e põe a foto do avatar no retrato
V = "JogoVida.cs"
ed(V, '''        BarraPv barraVida;
        Image coracao;
        RectTransform barraVidaRt;''', '''        bool vidaPronta;''')
ed(V, '''        void ConfigurarVida()
        {
            barraVidaRt = (RectTransform)UIUtil.Vazio(hud.canvas.transform, "vida");
            UIUtil.Ancorar(barraVidaRt, new Vector2(1f, 0f), new Vector2(-16f, 192f), new Vector2(168f, 22f));
            coracao = UIUtil.Imagem(barraVidaRt, "coracao", UIUtil.Circulo(), new Color(0.86f, 0.2f, 0.25f));
            UIUtil.Ancorar(coracao.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
            var t = Pv.Texto(coracao.rectTransform, "mais", "+", 18, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(t.rectTransform);
            barraVida = Pv.Barra(barraVidaRt, "barra", 140f, 14f, new Color(0.86f, 0.2f, 0.25f));
            UIUtil.Ancorar((RectTransform)barraVida.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(140f, 14f));
            barraVida.Valor = 1f;
        }''', '''        void ConfigurarVida()
        {
            vidaPronta = true;
            hud.Vida(1f);
        }''')
ed(V, '''            if (barraVida == null) return;''', '''            if (!vidaPronta) return;''')
ed(V, '''            barraVida.Valor = vida / VIDA_MAX;
            bool mostrar = tela == TelaDemo.Jogo && !DentroDeLoja;
            if (barraVidaRt.gameObject.activeSelf != mostrar) barraVidaRt.gameObject.SetActive(mostrar);
            // pouca vida: o coração pulsa
            float s = vida < 30f ? 1f + 0.15f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 1f;
            coracao.rectTransform.localScale = Vector3.one * s;
        }''', '''            hud.Vida(vida / VIDA_MAX);
            AtualizarRetrato();
        }

        // ------------------------------------------------------------ retrato do avatar (foto do rosto e ombros)
        Camera camRetrato;
        RenderTexture rtRetrato;
        float proximaFoto;

        /// <summary>
        /// Tira a foto do avatar para o retrato do HUD: câmera própria, desligada, que só desenha a camada do jogador
        /// (fundo de céu) quando chamada — a cada 2 s, para acompanhar roupa, cabelo e barbearia.
        /// </summary>
        void AtualizarRetrato()
        {
            if (hud.retrato == null || jogador == null || Time.time < proximaFoto) return;
            proximaFoto = Time.time + 2f;
            Transform cabeca = null;
            foreach (var a in jogador.GetComponentsInChildren<Animator>())
                if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.Head) is Transform h && h.GetComponentInParent<Animator>() == a) { cabeca = h; break; }
            if (cabeca == null) return;
            if (camRetrato == null)
            {
                rtRetrato = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "retrato_jogador" };
                var go = new GameObject("CameraRetrato");
                go.transform.SetParent(transform, false);
                camRetrato = go.AddComponent<Camera>();
                camRetrato.enabled = false;
                camRetrato.clearFlags = CameraClearFlags.SolidColor;
                camRetrato.backgroundColor = new Color(0.56f, 0.76f, 0.94f, 1f);
                camRetrato.cullingMask = 1 << Tri.CamadaJogador;
                camRetrato.fieldOfView = 26f; camRetrato.nearClipPlane = 0.05f; camRetrato.farClipPlane = 5f;
                camRetrato.targetTexture = rtRetrato;
                hud.retrato.texture = rtRetrato;
            }
            // de frente para o rosto, um pouco acima, enquadrando cabeça e ombros (como na imagem)
            var frente = Tri.Frente(jogador.facing);
            var alvo = cabeca.position - Vector3.up * 0.1f;
            camRetrato.transform.position = alvo + frente * 1.05f + Vector3.up * 0.06f;
            camRetrato.transform.rotation = Quaternion.LookRotation(alvo - camRetrato.transform.position, Vector3.up);
            camRetrato.Render();
            hud.retrato.color = Color.white;
        }''')
ed(V, '''using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;''', '''using UnityEngine;''')
print("ok")

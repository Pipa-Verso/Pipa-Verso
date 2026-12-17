using System.Collections.Generic;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Caixa de diálogo curta: nome de quem fala, texto (aparece letra a
    /// letra) e "continuar" (E, A do controle, toque ou botão). Falas ficam
    /// numa fila; ao terminar, avisa quem pediu.
    /// </summary>
    public class Dialogo : MonoBehaviour
    {
        public struct Fala
        {
            public string quem, texto;
        }

        RectTransform painel;
        Text quemEl, textoEl, dicaEl;
        RectTransform tagNome;
        readonly Queue<Fala> fila = new Queue<Fala>();
        System.Action aoTerminar;
        string textoCompleto = "";
        float letras;
        RectTransform camada;
        bool mostrando, modoToque;
        string respostaUm, respostaDois;

        void MostrarCamada(bool ativa)
        {
            mostrando = ativa;
            if (camada == null) return;
            camada.gameObject.SetActive(ativa);
            if (!ativa) return;
            AtualizarModo();
        }

        void AtualizarModo()
        {
            modoToque = Entrada.ModoToque;
            camada.GetComponent<Image>().raycastTarget = modoToque;
            if (perguntando)
            {
                opcao1.GetComponentInChildren<Text>(true).text = modoToque ? respostaUm : "1  " + respostaUm;
                opcao2.GetComponentInChildren<Text>(true).text = modoToque ? respostaDois : "2  " + respostaDois;
            }
            dicaEl.text = modoToque ? "Toque em Continuar" : "E  continuar";
            cantoDica.text = modoToque ? "Toque para continuar" : dicaEl.text;
            CamadaToque.Elevar(camada, 15);
        }

        Entrada entrada;
        Button botao;
        int quadroAberto;
        BalaoCartoon balao;                // 09/10: balão em cima da cabeça (17/10: não é mais usado pelas falas da história — só moradores)
        // 17/10/2026 (Eduardo): fala de personagem da história longe da câmera = cartão no alto à direita, ao lado do vento e do
        // relógio (o balão do Digo ficava em cima de coisas importantes do jogo); balão só para os moradores (VidaNpc)
        RectTransform canto, cantoTag;
        Text cantoQuem, cantoTexto;
        bool noCanto;
        // 18/11/2026 (T12, Eduardo): "Essa legenda ai tem que ficar em baixo centralizado na horizontal com o gps e na vertical com
        // toda a tela" — o cartão saiu do alto à direita (ficava por cima do Réelo Rubi e do HUD) e vai embaixo, no meio da largura,
        // com o centro na altura do centro do GPS (HudUI.CENTRO_GPS_Y; o HudUI o põe na pilha do rodapé). Mais largo (430 → 560) e
        // letra 16 → 18 (a mesma do cartão de baixo) para ler como legenda; cabe entre os cantos até em 4:3 (o arco das manobras
        // começa a ~248 da borda direita).
        const float CANTO_L = 560f;
        // 17/10/2026 (Eduardo): nas MISSÕES, quem fala é enquadrado pela câmera (da cintura para cima) e a fala vai no cartão de baixo,
        // alinhado ao GPS. Balão só fora das missões ou com quem fala longe (ex.: o Digo vindo de longe até o jogador).
        const float DIST_CINEMA = 14f;
        Transform foco, focoCabeca, focoQuadril;   // quem a câmera enquadra agora (null = câmera do jogo)
        float focoTopo;                    // topo da malha (cabelo) acima do osso da cabeça
        Vector3 camDe; Quaternion camRotDe; float focoT;
        Vector3 camAlvoSuave; bool temAlvo;

        public bool Ativo => mostrando;
        /// <summary>10/11/2026 (TesteGuardaRoupa): o mesmo que apertar E na fala (avança/termina a fala).</summary>
        /// <summary>10/11/2026 (TesteGuardaRoupa): o mesmo que apertar 1 ou 2 numa pergunta.</summary>
        public void TesteEscolher(int n) { if (mostrando && perguntando) Escolher(n); }
        public void TesteAvancar() { if (mostrando && !perguntando) Avancar(); }
        /// <summary>29/10/2026 (item 2): o jogador usou a tecla/botão de seguir a fala (E, Espaço, Enter, A, Continuar).</summary>
        public static event System.Action AoAvancar;
        Text cantoDica;

        /// <summary>Fecha a fala sem chamar o fim (a missão foi reiniciada — vida zerada).</summary>
        public void Cancelar()
        {
            fila.Clear(); aoTerminar = null; aoPular = null; aoOpcao1 = aoOpcao2 = null; perguntando = false;
            MostrarCamada(false);
            if (painel != null) painel.gameObject.SetActive(false);
            if (balao != null) { balao.Esconder(); balao = null; }
            EsconderCanto();
            foco = null;
        }

        /// <summary>12/10/2026: opção de pular (tecla P) enquanto as falas atuais estão abertas; some quando elas terminam.</summary>
        System.Action aoPular;
        public void OfertarPular(System.Action ao) => aoPular = ao;

        // 13/10/2026 (Eduardo: "o Digo tem que perguntar no final da fala se o jogador quer fazer o tutorial ou pular"):
        // pergunta com duas respostas — botões no cartão e teclas 1 / 2
        Button opcao1, opcao2;
        System.Action aoOpcao1, aoOpcao2;
        bool perguntando;
        public bool Perguntando => perguntando;

        public void Configurar(Canvas canvas, Entrada entrada)
        {
            this.entrada = entrada;
            camada = UIUtil.Painel(canvas.transform, "camadaDialogo", Color.clear);
            UIUtil.Esticar(camada);
            // visual Pipaverso (08/10): cartão de papel embaixo, nome numa etiqueta laranja, texto em tinta, botão gordinho
            painel = Pv.CartaoEm(camada, "dialogo", new Vector2(0.5f, 0f), new Vector2(0, 74), new Vector2(680, 134), null, 22f, 6f);
            tagNome = Pv.Arredondado(painel, "nome", Pv.Laranja, 14f).rectTransform;
            UIUtil.Ancorar(tagNome, new Vector2(0, 1), new Vector2(20, 14), new Vector2(150, 30));
            quemEl = Pv.Texto(tagNome, "quem", "", 17, Pv.Tinta, TextAnchor.MiddleCenter, true);   // 18/11/2026: nome em tinta (7,2:1; branco dava 2,1:1)
            UIUtil.Esticar(quemEl.rectTransform, 6);
            textoEl = Pv.Texto(painel, "texto", "", 18, Pv.Tinta, TextAnchor.UpperLeft);
            textoEl.fontStyle = FontStyle.Normal;
            textoEl.rectTransform.anchorMin = new Vector2(0, 0);
            textoEl.rectTransform.anchorMax = new Vector2(1, 1);
            textoEl.rectTransform.offsetMin = new Vector2(22, 60);
            textoEl.rectTransform.offsetMax = new Vector2(-22, -26);
            dicaEl = Pv.Texto(painel, "dica", "E  continuar", 12, Pv.Mudo, TextAnchor.MiddleRight);
            // 08/12/2026 (pente fino de design): centro da dica na altura do rótulo do "Continuar" (38 un.; estava 4 un. abaixo)
            UIUtil.Ancorar(dicaEl.rectTransform, new Vector2(1, 0), new Vector2(-172, 26), new Vector2(160, 24));
            botao = Pv.Botao(painel, "continuar", "Continuar", Pv.Laranja, Avancar, 140, 40, 18);
            UIUtil.Ancorar((RectTransform)botao.transform, new Vector2(1, 0), new Vector2(-18, 18), new Vector2(140, 40));
            opcao1 = Pv.Botao(painel, "opcao1", "", Pv.Laranja, () => Escolher(1), 300, 40, 16);
            UIUtil.Ancorar((RectTransform)opcao1.transform, new Vector2(0, 0), new Vector2(18, 16), new Vector2(310, 40));
            opcao2 = Pv.Botao(painel, "opcao2", "", Pv.Tinta, () => Escolher(2), 300, 40, 16);
            UIUtil.Ancorar((RectTransform)opcao2.transform, new Vector2(1, 0), new Vector2(-18, 16), new Vector2(310, 40));
            opcao1.gameObject.SetActive(false);
            opcao2.gameObject.SetActive(false);
            painel.gameObject.SetActive(false);
            // cartão de fala embaixo, no meio da tela, centro na altura do centro do GPS (18/11/2026; era no alto à esquerda do "Vento")
            canto = Pv.CartaoEm(camada, "fala_canto", new Vector2(0.5f, 0f), new Vector2(0f, HudUI.BaseFalaNoGps(92f)), new Vector2(CANTO_L, 92f), null, 18f, 4f);
            cantoTag = Pv.Arredondado(canto, "nome", Pv.Laranja, 12f).rectTransform;
            UIUtil.Ancorar(cantoTag, new Vector2(0, 1), new Vector2(16, 10), new Vector2(120, 26));
            cantoQuem = Pv.Texto(cantoTag, "quem", "", 15, Pv.Tinta, TextAnchor.MiddleCenter, true);   // 18/11/2026: nome em tinta (7,2:1)
            UIUtil.Esticar(cantoQuem.rectTransform, 4);
            cantoTexto = Pv.Texto(canto, "texto", "", 18, Pv.Tinta, TextAnchor.UpperLeft);
            cantoTexto.fontStyle = FontStyle.Normal;
            cantoTexto.horizontalOverflow = HorizontalWrapMode.Wrap;
            cantoTexto.rectTransform.anchorMin = Vector2.zero; cantoTexto.rectTransform.anchorMax = Vector2.one;
            cantoTexto.rectTransform.offsetMin = new Vector2(18, 30); cantoTexto.rectTransform.offsetMax = new Vector2(-18, -22);
            var dica = cantoDica = Pv.Texto(canto, "dica", "E  continuar", 12, Pv.Mudo, TextAnchor.MiddleRight);
            UIUtil.Ancorar(dica.rectTransform, new Vector2(1, 0), new Vector2(-16, 8), new Vector2(160, 20));
            var b = canto.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(Avancar);
            canto.gameObject.SetActive(false);
            camada.gameObject.SetActive(false);
        }

        /// <summary>Mostra a fala no cartão do alto (altura cresce com o texto completo, para não pular enquanto as letras aparecem).</summary>
        void MostrarCanto(string quem, string texto)
        {
            noCanto = true;
            cantoQuem.text = quem;
            cantoTag.sizeDelta = new Vector2(Mathf.Max(80f, cantoQuem.preferredWidth + 28f), 26f);
            var cfg = cantoTexto.GetGenerationSettings(new Vector2(CANTO_L - 36f, 0f));
            float h = cantoTexto.cachedTextGeneratorForLayout.GetPreferredHeight(texto, cfg) / cantoTexto.pixelsPerUnit;
            canto.sizeDelta = new Vector2(CANTO_L, Mathf.Max(84f, h + 58f));
            canto.anchoredPosition = new Vector2(0f, HudUI.BaseFalaNoGps(canto.sizeDelta.y));   // o HudUI confirma na pilha do rodapé
            cantoTexto.text = "";
            canto.gameObject.SetActive(true);
        }

        void EsconderCanto() { noCanto = false; if (canto != null) canto.gameObject.SetActive(false); }

        /// <summary>
        /// 08/12/2026 (pente fino de design): o cartão de baixo cresce para cima com a fala longa (3 linhas ou mais: aviso da
        /// moderação, falas do tutorial de 140+ letras) em vez de o texto passar por baixo do "E  continuar"/"Continuar" (a faixa do
        /// texto tinha 48 un. fixas = 2 linhas). A altura sai do texto completo, então o cartão não pula enquanto as letras aparecem.
        /// <paramref name="baseTexto"/> = margem de baixo do texto (60 com o Continuar, 64 com as respostas).
        /// </summary>
        void AjustarAlturaPainel(string texto, float baseTexto)
        {
            const float ALT_MIN = 134f, TOPO = 26f;
            var cfg = textoEl.GetGenerationSettings(new Vector2(painel.sizeDelta.x - 44f, 0f));
            float h = textoEl.cachedTextGeneratorForLayout.GetPreferredHeight(texto ?? "", cfg) / textoEl.pixelsPerUnit;
            painel.sizeDelta = new Vector2(painel.sizeDelta.x, Mathf.Max(ALT_MIN, Mathf.Ceil(h) + baseTexto + TOPO));
        }

        /// <summary>
        /// Pergunta de quem fala com duas respostas (1 e 2, ou clique). O cartão de baixo mostra a pergunta e os botões; o mouse
        /// fica solto até a escolha.
        /// </summary>
        public void Perguntar(string quem, string texto, string resposta1, System.Action ao1, string resposta2, System.Action ao2)
        {
            fila.Clear();
            aoTerminar = null;
            aoPular = null;
            if (balao != null) { balao.Esconder(); balao = null; }
            EsconderCanto();
            var quemOrador = Orador(quem);
            Focar(quemOrador != null && EmMissao() && Perto(quemOrador) ? quemOrador : null);
            quemEl.text = quem;
            tagNome.gameObject.SetActive(!string.IsNullOrEmpty(quem));   // 08/12/2026 (pente fino de design): sem etiqueta laranja vazia
            tagNome.sizeDelta = new Vector2(Mathf.Max(90f, quemEl.preferredWidth + 34f), 30f);
            textoCompleto = texto;
            letras = texto.Length;
            textoEl.text = texto;
            textoEl.rectTransform.offsetMin = new Vector2(22, 64);
            AjustarAlturaPainel(texto, 64f);   // 08/12/2026 (pente fino de design): pergunta longa não desce sobre as respostas
            respostaUm = resposta1;
            respostaDois = resposta2;
            aoOpcao1 = ao1; aoOpcao2 = ao2;
            opcao1.gameObject.SetActive(true);
            opcao2.gameObject.SetActive(true);
            botao.gameObject.SetActive(false);
            dicaEl.gameObject.SetActive(false);
            perguntando = true;
            MostrarCamada(true);
            quadroAberto = Time.frameCount;
            painel.gameObject.SetActive(true);
            entrada?.SoltarMouse();
        }

        void Escolher(int i)
        {
            if (!perguntando) return;
            perguntando = false;
            MostrarCamada(false);
            opcao1.gameObject.SetActive(false);
            opcao2.gameObject.SetActive(false);
            botao.gameObject.SetActive(true);
            dicaEl.gameObject.SetActive(true);
            textoEl.rectTransform.offsetMin = new Vector2(22, 60);
            painel.gameObject.SetActive(false);
            foco = null;
            var cb = i == 1 ? aoOpcao1 : aoOpcao2;
            aoOpcao1 = aoOpcao2 = null;
            if (entrada != null && !entrada.touchMode) entrada.TravarMouse();
            cb?.Invoke();
        }

        /// <summary>Enfileira falas e mostra a primeira.</summary>
        public void Falar(System.Action aoTerminar, params Fala[] falas)
        {
            this.aoTerminar = aoTerminar;
            fila.Clear();
            foreach (var f in falas) fila.Enqueue(f);
            Proxima();
        }

        public static Fala F(string quem, string texto) => new Fala { quem = quem, texto = texto };

        void Proxima()
        {
            if (fila.Count == 0)
            {
                aoPular = null;
                MostrarCamada(false);
                painel.gameObject.SetActive(false);
                if (balao != null) { balao.Esconder(); balao = null; }
                EsconderCanto();
                foco = null;
                var cb = aoTerminar;
                aoTerminar = null;
                cb?.Invoke();
                return;
            }
            var f = fila.Dequeue();
            quemEl.text = f.quem;
            // 08/12/2026 (pente fino de design): narração (quem = "", Prólogo) não mostra a etiqueta laranja vazia de 90 un.
            tagNome.gameObject.SetActive(!string.IsNullOrEmpty(f.quem));
            tagNome.sizeDelta = new Vector2(Mathf.Max(90f, quemEl.preferredWidth + 34f), 30f);
            textoCompleto = f.texto;
            AjustarAlturaPainel(f.texto, 60f);   // 08/12/2026 (pente fino de design): fala longa cresce o cartão (ver AjustarAlturaPainel)
            letras = 0f;
            textoEl.text = "";
            MostrarCamada(true);
            quadroAberto = Time.frameCount;
            // quem fala está na cena: balão em cima da cabeça; senão, o cartão de baixo (como antes)
            var orador = Orador(f.quem);
            // 17/10/2026: troca de quem fala esconde o balão de quem falou antes (ficava a fala velha do Digo na tela)
            if (balao != null) { balao.Esconder(); balao = null; }
            bool cinema = orador != null && EmMissao() && Perto(orador);
            // perto, na missão: câmera em quem fala + cartão de baixo; longe (ou fora da missão): cartão "fala_canto" (embaixo desde 18/11), sem balão
            bool alto = orador != null && !cinema;
            if (alto) MostrarCanto(f.quem, f.texto); else EsconderCanto();
            painel.gameObject.SetActive(!alto);
            Focar(cinema ? orador : null);
        }

        void Avancar()
        {
            if (!mostrando || perguntando) return;
            AoAvancar?.Invoke();   // 29/10/2026 (item 2): a instrução do começo some quando o jogador já usou a tecla
            if (letras < textoCompleto.Length) { letras = textoCompleto.Length; textoEl.text = textoCompleto; if (noCanto) cantoTexto.text = textoCompleto; return; }
            Proxima();
        }

        void Update()
        {
            if (!mostrando) return;
            if (modoToque != Entrada.ModoToque) AtualizarModo();
            if (perguntando) return;
            letras = Mathf.Min(textoCompleto.Length, letras + Time.deltaTime * 45f);
            textoEl.text = textoCompleto.Substring(0, Mathf.FloorToInt(letras));
            if (noCanto) cantoTexto.text = textoEl.text;
        }

        /// <summary>Quem fala, na cena (o Digo da missão; senão um objeto com o nome).</summary>
        static Missao missaoCache;
        static readonly System.Collections.Generic.Dictionary<string, GameObject> oradores = new System.Collections.Generic.Dictionary<string, GameObject>();
        static Transform Orador(string quem)
        {
            if (string.IsNullOrEmpty(quem)) return null;
            if (quem == "Digo")
            {
                if (missaoCache == null) missaoCache = FindFirstObjectByType<Missao>();   // 29/10/2026 (60 fps): guardada
                var m = missaoCache;
                if (m != null && m.digo != null && m.digo.gameObject.activeInHierarchy) return m.digo.transform;
            }
            // 29/10/2026 (60 fps): guardado pelo nome — GameObject.Find a cada fala varria a cidade inteira (engasgo de 22 ms)
            if (!oradores.TryGetValue(quem, out var go) || go == null || !go.activeInHierarchy || go.name != quem) oradores[quem] = go = GameObject.Find(quem);
            if (go == null) { var k = "Empinador_" + quem; if (!oradores.TryGetValue(k, out go) || go == null || !go.activeInHierarchy || go.name != k) oradores[k] = go = GameObject.Find(k); }   // crianças com nome (Marreco etc.)
            return go != null && go.activeInHierarchy ? go.transform : null;
        }

        static bool EmMissao() => Jogo.EmCena;

        static PipaVerse.Jogador jogadorCache;
        /// <summary>Quem fala está perto do jogador (a câmera pode ainda estar vindo de longe).</summary>
        static bool Perto(Transform orador)
        {
            if (jogadorCache == null) jogadorCache = PipaVerse.Jogador.Atual;
            var refPos = jogadorCache != null ? jogadorCache.transform.position : Camera.main != null ? Camera.main.transform.position : orador.position;
            return Vector3.Distance(refPos, orador.position) <= DIST_CINEMA;
        }

        /// <summary>Começa a enquadrar quem fala (null volta para a câmera do jogo). A mesma pessoa falando de novo não refaz o corte.</summary>
        void Focar(Transform orador)
        {
            if (orador == foco) return;
            var cam = Camera.main;
            if (cam != null) { camDe = cam.transform.position; camRotDe = cam.transform.rotation; }
            foco = orador;
            focoCabeca = orador != null ? BalaoCartoon.Cabeca(orador) : null;
            MedirFoco();
            focoT = 0f; temAlvo = false;
        }

        /// <summary>Quadril (cintura) e topo da cabeça com o cabelo de quem fala, medidos na malha visível.</summary>
        void MedirFoco()
        {
            focoQuadril = null; focoTopo = 0.3f;
            if (foco == null || focoCabeca == null) return;
            var an = focoCabeca.GetComponentInParent<Animator>();
            if (an != null && an.isHuman) focoQuadril = an.GetBoneTransform(HumanBodyBones.Hips);
            float topo = float.MinValue;
            foreach (var r in foco.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                if (r.enabled && r.gameObject.activeInHierarchy) topo = Mathf.Max(topo, r.bounds.max.y);
            if (topo > float.MinValue) focoTopo = Mathf.Clamp(topo - focoCabeca.position.y, 0.12f, 0.45f);
        }

        /// <summary>
        /// Câmera da fala na missão: quem fala de frente, da cintura para cima, um pouco de lado (câmera de conversa).
        /// Roda depois da câmera do jogo (LateUpdate) e a substitui só enquanto a fala está aberta; nunca atravessa parede.
        /// </summary>
        /// <summary>A câmera está enquadrando quem fala (os rótulos do mundo somem: ficariam por cima do rosto).</summary>
        public static bool EmConversa { get; private set; }
        /// <summary>28/11/2026 (BUG1 b18): Time.time do último quadro com uma fala na tela (o E/Espaço que avança ou fecha a fala não pode virar salto duplo/planar).</summary>
        public static float UltimaFala { get; private set; } = -99f;

        void LateUpdate()
        {
            if (mostrando) UltimaFala = Time.time;
            EmConversa = mostrando && foco != null && foco.gameObject.activeInHierarchy;
            if (!EmConversa) return;
            var cam = Camera.main;
            if (cam == null) return;
            if (focoCabeca == null || !focoCabeca.gameObject.activeInHierarchy) focoCabeca = BalaoCartoon.Cabeca(foco);
            var cabeca = focoCabeca != null ? focoCabeca.position : foco.position + Vector3.up * 1.25f;
            // da cintura (osso do quadril) até o topo do cabelo, com 4 cm de folga
            float yCintura = focoQuadril != null && focoQuadril.gameObject.activeInHierarchy ? focoQuadril.position.y + 0.04f : cabeca.y - 0.38f;
            if (cabeca.y - yCintura < 0.2f) yCintura = cabeca.y - 0.38f;
            var cintura = new Vector3(cabeca.x, yCintura, cabeca.z);
            var topo = cabeca.y + focoTopo + 0.04f;
            // da cintura para cima: a cintura na borda de baixo da tela e o topo do cabelo a 90 % (o rosto fica acima do cartão da fala)
            const float Y_CINTURA = 0.02f, Y_TOPO = 0.90f;
            float tg = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float dist = (topo - cintura.y) / (2f * (Y_TOPO - Y_CINTURA) * tg);
            var alvo = new Vector3(cabeca.x, cintura.y + (0.5f - Y_CINTURA) * 2f * dist * tg, cabeca.z);   // altura do centro da tela
            // de frente para quem fala, 25° para o lado de onde a câmera do jogo estava (o corte não "pula" de lado)
            var frente = foco.forward; frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward;
            frente.Normalize();
            var deCam = camDe - foco.position; deCam.y = 0f;
            float lado = Vector3.Dot(Vector3.Cross(Vector3.up, frente), deCam) >= 0f ? 1f : -1f;
            var dir = Quaternion.AngleAxis(25f * lado, Vector3.up) * frente;
            var desejada = alvo + dir * dist;
            var raio = desejada - alvo; float len = raio.magnitude;
            if (Physics.SphereCast(alvo, 0.12f, raio / len, out var h, len, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
            {
                // parede atrás da câmera: tenta o outro lado; senão chega mais perto
                var d2 = alvo + (Quaternion.AngleAxis(-50f * lado, Vector3.up) * dir) * dist;
                var r2 = d2 - alvo;
                if (!Physics.SphereCast(alvo, 0.12f, r2.normalized, out _, r2.magnitude, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) desejada = d2;
                else desejada = alvo + raio / len * Mathf.Max(0.35f, h.distance - 0.1f);
            }
            // quem fala se mexe (respira, gesticula): a câmera acompanha suave, sem tremer
            camAlvoSuave = temAlvo ? Vector3.Lerp(camAlvoSuave, alvo, 1f - Mathf.Exp(-6f * Time.deltaTime)) : alvo;
            temAlvo = true;
            var rot = Quaternion.LookRotation(camAlvoSuave - desejada, Vector3.up);
            focoT = Mathf.Min(1f, focoT + Time.deltaTime / 0.35f);
            float k = focoT * focoT * (3f - 2f * focoT);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(camDe, desejada, k), Quaternion.Slerp(camRotDe, rot, k));
        }

        /// <summary>Chamado pelo Jogo logo depois de ler a entrada (evita pular a fala no mesmo quadro em que abriu).</summary>
        public void LerEntrada()
        {
            if (!mostrando || Time.frameCount == quadroAberto) return;
            if (perguntando)
            {
                if (entrada == null) return;
                if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Digit1) || entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Numpad1)) Escolher(1);
                else if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Digit2) || entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Numpad2)) Escolher(2);
                return;
            }
            if (aoPular != null && entrada != null && entrada.TeclaPressionada(UnityEngine.InputSystem.Key.P))
            {
                var p = aoPular; aoPular = null;
                fila.Clear(); aoTerminar = null; MostrarCamada(false);
                painel.gameObject.SetActive(false);
                if (balao != null) { balao.Esconder(); balao = null; }
                EsconderCanto();
                foco = null;
                p();
                return;
            }
            // 28/11/2026 (Eduardo: "Espaço nunca deveria ser usado pra avançar nada, é uma tecla exclusiva para o pulo"): só E, Enter ou o botão do controle
            if (entrada != null && (entrada.acoes.interact || entrada.PadPressionado(0) || entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Enter)))
                Avancar();
        }
    }

    // Mesmo padrão do mapa (13), abaixo da pausa (30). O Canvas filho e seu
    // raycaster precisam acompanhar a HUD quando o menu a desliga.
    sealed class CamadaToque : MonoBehaviour
    {
        Canvas hud, camada;
        GraphicRaycaster cliques;

        public static void Elevar(RectTransform raiz, int ordem)
        {
            bool toque = Entrada.ModoToque;
            if (!raiz.TryGetComponent<CamadaToque>(out var controle))
            {
                if (!toque) return;
                controle = raiz.gameObject.AddComponent<CamadaToque>();
                controle.hud = raiz.parent.GetComponentInParent<Canvas>();
                controle.camada = raiz.gameObject.AddComponent<Canvas>();
                controle.cliques = raiz.gameObject.AddComponent<GraphicRaycaster>();
            }
            controle.camada.overrideSorting = toque;
            if (toque) controle.camada.sortingOrder = ordem;
            controle.Sincronizar();
        }

        void LateUpdate() => Sincronizar();

        void Sincronizar()
        {
            if (hud == null) return;
            if (camada.enabled != hud.enabled) camada.enabled = hud.enabled;
            if (cliques.enabled != hud.enabled) cliques.enabled = hud.enabled;
        }
    }
}

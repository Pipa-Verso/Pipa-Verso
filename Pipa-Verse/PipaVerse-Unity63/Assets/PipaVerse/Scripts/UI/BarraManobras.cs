using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Botões das manobras em cima do minimapa (17/10/2026, Eduardo, "exatamente como no print"): quatro círculos azul-marinho
    /// de aro azul num arco em volta do minimapa, com o ícone da manobra equipada em branco. Aparecem só de bike, de skate ou
    /// empinando.
    /// 20/10/2026 (Eduardo): os círculos NÃO são clicáveis — cada um é uma tecla (Q, E, R, T = vagas 1–4, Entrada.TECLAS_MANOBRAS)
    /// e mostra a letra dela. Vaga vazia: a tecla abre o seletor desta barra para pôr a manobra; vaga com manobra: a tecla faz a
    /// manobra. Trocar uma manobra já colocada é só pelo inventário; o aviso disso fica sempre em cima do minimapa enquanto a barra
    /// aparece. O "+" laranja, o clique e o Tab saíram. Quem decide o que a tecla faz é o Jogo (JogoManobras.cs).
    /// </summary>
    public class BarraManobras : MonoBehaviour
    {
        public const int VAGAS = 4;
        // medidas do print (círculo ≈ 0,32 do minimapa de 168) em volta do minimapa do GpsMapa (168, a 16 do canto)
        const float TAM = 54f, MINI = 168f, MARGEM = 16f, RAIO_ARCO = 124f;
        static readonly float[] ANGULOS = { 100f, 131f, 162f, 193f };
        /// <summary>
        /// Quanto o painel "Sua pipa" e a distância da rota sobem para dar lugar ao arco. 20/10/2026: 66 → 88 (o aviso de trocar
        /// pelo inventário fica entre o arco e a distância da rota).
        /// </summary>
        // 08/12/2026 (pente fino de design): 88 → 93 e o aviso 254 → 257 — os vãos aro da vaga 1 → aviso → distância → "Sua pipa"
        // eram 5 / 6 / 8 un. (com as sombras, 2 / 3 / 5: colados); agora 8 / 8 / 8.
        const float SOBE = 93f;
        /// <summary>20/10/2026: aviso "Para trocar as manobras, abra o inventário": base logo acima do círculo da vaga 1 (topo ≈ 249).</summary>
        const float AVISO_Y = 257f, AVISO_L = 300f, AVISO_A = 24f;
        static readonly Color AroAzul = new Color(0.17f, 0.6f, 0.96f), Marinho = new Color(0.09f, 0.13f, 0.33f);

        RectTransform raiz, seletor, listaSel, aviso;
        Text tituloSel, rodapeSel, avisoTxt;
        readonly Image[] aros = new Image[VAGAS], progresso = new Image[VAGAS];
        readonly RawImage[] icones = new RawImage[VAGAS];
        readonly Text[] vazias = new Text[VAGAS], nomes = new Text[VAGAS], letras = new Text[VAGAS];
        readonly List<GameObject> itensSel = new List<GameObject>();
        string modo;
        readonly string[] ids = new string[VAGAS];
        RectTransform painelPipa, distancia;
        Vector2 painelPipa0, distancia0;
        Canvas canvas;
        int vagaSeletor = -1;

        public bool Visivel => raiz != null && raiz.gameObject.activeSelf;
        public bool SeletorAberto => seletor != null && seletor.gameObject.activeSelf;
        /// <summary>Vaga com o seletor aberto (−1 = nenhum).</summary>
        public int VagaSeletor => SeletorAberto ? vagaSeletor : -1;
        public string Modo => modo;

        public void Configurar(Canvas canvas)
        {
            this.canvas = canvas;
            raiz = UIUtil.Vazio(canvas.transform, "manobras");
            UIUtil.Esticar(raiz);
            var centro = new Vector2(-MARGEM - MINI / 2f, MARGEM + MINI / 2f);
            for (int i = 0; i < VAGAS; i++)
            {
                float a = ANGULOS[i] * Mathf.Deg2Rad;
                var pos = centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * RAIO_ARCO;
                var vaga = UIUtil.Vazio(raiz, "vaga" + (i + 1));
                vaga.anchorMin = vaga.anchorMax = new Vector2(1f, 0f);
                vaga.pivot = new Vector2(0.5f, 0.5f);
                vaga.anchoredPosition = pos;
                vaga.sizeDelta = new Vector2(TAM, TAM);
                // sombra suave, aro azul, miolo azul-marinho
                var sombra = UIUtil.Imagem(vaga, "sombra", UIUtil.Circulo(), new Color(0, 0, 0, 0.28f));
                UIUtil.Ancorar(sombra.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -3), new Vector2(TAM + 2, TAM + 2));
                aros[i] = UIUtil.Imagem(vaga, "aro", UIUtil.Circulo(), AroAzul);
                UIUtil.Ancorar(aros[i].rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TAM, TAM));
                var miolo = UIUtil.Imagem(vaga, "miolo", UIUtil.Circulo(), Marinho);
                UIUtil.Ancorar(miolo.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TAM - 8, TAM - 8));
                // andamento da manobra: o aro enche em amarelo
                progresso[i] = UIUtil.Imagem(vaga, "andamento", UIUtil.Anel(), Pv.Amarelo);
                UIUtil.Ancorar(progresso[i].rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TAM + 4, TAM + 4));
                progresso[i].type = Image.Type.Filled; progresso[i].fillMethod = Image.FillMethod.Radial360; progresso[i].fillOrigin = 2;
                progresso[i].fillAmount = 0f;
                var igo = new GameObject("icone", typeof(RectTransform), typeof(RawImage));
                igo.transform.SetParent(vaga, false);
                icones[i] = igo.GetComponent<RawImage>();
                UIUtil.Ancorar(icones[i].rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TAM * 0.7f, TAM * 0.7f));
                // vaga vazia: "+" azul no miolo (só indica; quem põe a manobra é a tecla)
                vazias[i] = Pv.Texto(vaga, "vazia", "+", 26, new Color(AroAzul.r, AroAzul.g, AroAzul.b, 0.9f), TextAnchor.MiddleCenter, true);
                UIUtil.Esticar(vazias[i].rectTransform);
                // 20/10/2026: tecla da vaga (Q, E, R, T) num disquinho azul-marinho de aro branco, embaixo à esquerda (era o número 1–4)
                var disco = UIUtil.Imagem(vaga, "tecla_disco", UIUtil.Circulo(), Color.white);
                UIUtil.Ancorar(disco.rectTransform, new Vector2(0f, 0f), new Vector2(-4, -4), new Vector2(22, 22));
                var discoMiolo = UIUtil.Imagem(disco.rectTransform, "miolo", UIUtil.Circulo(), Marinho);
                UIUtil.Ancorar(discoMiolo.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
                letras[i] = Pv.Texto(disco.rectTransform, "tecla", Entrada.LetraVaga(i), 13, Color.white, TextAnchor.MiddleCenter, true);
                UIUtil.Ancorar(letras[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(22, 22));
                // nome curto embaixo (aparece enquanto o seletor está aberto)
                nomes[i] = Pv.Texto(vaga, "nome", "", 11, Color.white, TextAnchor.UpperCenter, true);
                UIUtil.Ancorar(nomes[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(0, -16), new Vector2(110, 16));
                var on = nomes[i].gameObject.AddComponent<Outline>(); on.effectColor = Marinho; on.effectDistance = new Vector2(1.5f, -1.5f);
                SemClique(vaga);   // 20/10/2026: o círculo não recebe clique (nada de Button, raycastTarget desligado)
            }
            // 20/10/2026: aviso permanente em cima do minimapa (pílula escura do HUD, como a distância da rota)
            aviso = Pv.PilulaTinta(raiz, "aviso_trocar", new Vector2(1f, 0f), new Vector2(-MARGEM, AVISO_Y), new Vector2(AVISO_L, AVISO_A), out avisoTxt, 12);
            avisoTxt.text = $"Para trocar as manobras, abra o inventário ({Entrada.NomeTeclaInventario})";
            // 08/12/2026 (pente fino de design, visto no Play: o aviso quebrava em 2 linhas e o texto vazava da pílula de 1 linha): a
            // frase a 12 tem ~290 un. e a caixa do texto era 284 × 8 (margem de 8 nos 4 lados de uma pílula de 24); o melhor-encaixe
            // não olha a altura, então quebrava em vez de encolher. Agora a letra fica em 12, o texto tem margem só dos lados e a
            // pílula acompanha a frase numa linha (cresce para a esquerda; o seletor se afasta junto, AbrirSeletor)
            avisoTxt.resizeTextForBestFit = false;
            avisoTxt.rectTransform.offsetMin = new Vector2(Pv.E3, 0f); avisoTxt.rectTransform.offsetMax = new Vector2(-Pv.E3, 0f);
            Pv.AcompanharTexto(aviso, avisoTxt, 0f, 5f, AVISO_L, 420f, AVISO_A);
            SemClique(aviso);
            ConstruirSeletor();
            MostrarNomes(false);   // os nomes só aparecem com o seletor aberto
            raiz.gameObject.SetActive(false);
        }

        /// <summary>Desliga o clique de tudo dentro do RectTransform (os botões das vagas viraram só teclas, 20/10/2026).</summary>
        static void SemClique(RectTransform rt)
        {
            foreach (var g in rt.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false; cg.interactable = false;
        }

        void ConstruirSeletor()
        {
            // 20/10/2026: 40 px mais à esquerda para não cobrir o aviso de trocar pelo inventário
            seletor = Pv.CartaoEm(raiz, "seletor", new Vector2(1f, 0f), new Vector2(-MARGEM - MINI - 136f, MARGEM), new Vector2(300, 340), null, 20f, 5f);
            tituloSel = Pv.Texto(seletor, "titulo", "", 18, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(tituloSel.rectTransform, new Vector2(0, 1), new Vector2(14, -8), new Vector2(272, 28));
            var rolagem = UIUtil.Vazio(seletor, "rolagem");
            rolagem.anchorMin = new Vector2(0, 0); rolagem.anchorMax = new Vector2(1, 1);
            rolagem.offsetMin = new Vector2(10, 84); rolagem.offsetMax = new Vector2(-10, -40);
            var fundo = rolagem.gameObject.AddComponent<Image>(); fundo.color = new Color(0, 0, 0, 0); fundo.raycastTarget = true;
            rolagem.gameObject.AddComponent<RectMask2D>();
            listaSel = UIUtil.Vazio(rolagem, "lista");
            listaSel.anchorMin = new Vector2(0, 1); listaSel.anchorMax = new Vector2(1, 1); listaSel.pivot = new Vector2(0, 1);
            listaSel.anchoredPosition = Vector2.zero; listaSel.sizeDelta = Vector2.zero;
            var sr = rolagem.gameObject.AddComponent<ScrollRect>();
            sr.content = listaSel; sr.viewport = rolagem; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30f;
            rodapeSel = Pv.Texto(seletor, "rodape", "", 12, Pv.Mudo, TextAnchor.MiddleLeft);
            UIUtil.Ancorar(rodapeSel.rectTransform, new Vector2(0, 0), new Vector2(14, 52), new Vector2(272, 28));
            rodapeSel.horizontalOverflow = HorizontalWrapMode.Wrap;
            seletor.gameObject.SetActive(false);
        }

        /// <summary>Opção do seletor: manobra da coleção (equipada em outra vaga ou não).</summary>
        public struct Opcao { public string id, nome, detalhe; public bool nestaVaga; }
        Button botaoFechar;

        /// <summary>
        /// Abre a lista da coleção para pôr uma manobra na vaga VAZIA (20/10/2026: aberto pela tecla da vaga; o "Tirar da vaga"
        /// saiu daqui — trocar/tirar é só no inventário). A linha da lista ainda é clicada com o mouse (é o menu, não o botão da vaga).
        /// </summary>
        public void AbrirSeletor(int vaga, string titulo, List<Opcao> opcoes, string rodape, System.Action<string> escolher, System.Action fechar)
        {
            foreach (var g in itensSel) Destroy(g);
            itensSel.Clear();
            // 08/12/2026 (pente fino de design): o aviso de trocar acompanha a frase (pode passar de 300): o seletor fica sempre 4 un. à
            // esquerda dele (com o aviso de 300 é o mesmo lugar de antes, −320)
            var caixaAviso = aviso.GetComponent<CaixaDoTexto>(); if (caixaAviso != null) caixaAviso.Ajustar();   // largura do texto deste quadro
            seletor.anchoredPosition = new Vector2(-MARGEM - Mathf.Max(MINI + 136f, aviso.sizeDelta.x + Pv.E1), MARGEM);
            vagaSeletor = vaga;
            tituloSel.text = titulo;
            rodapeSel.text = rodape;
            float y = 0f;
            foreach (var o in opcoes)
            {
                var linha = Pv.Arredondado(listaSel, "op_" + o.id, o.nestaVaga ? Pv.Amarelo : Pv.Creme, 12f).rectTransform;
                UIUtil.Ancorar(linha, new Vector2(0, 1), new Vector2(0, -y), new Vector2(280, 44));
                linha.GetComponent<Image>().raycastTarget = true;
                var b = linha.gameObject.AddComponent<Button>();
                string id = o.id;
                b.onClick.AddListener(() => escolher?.Invoke(id));
                var disco = UIUtil.Imagem(linha, "disco", UIUtil.Circulo(), Marinho);
                UIUtil.Ancorar(disco.rectTransform, new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(36, 36)); disco.raycastTarget = false;
                var igo = new GameObject("icone", typeof(RectTransform), typeof(RawImage));
                igo.transform.SetParent(disco.rectTransform, false);
                var ic = igo.GetComponent<RawImage>(); ic.raycastTarget = false; ic.texture = Icone(modo, o.id);
                UIUtil.Ancorar(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
                var n = Pv.Texto(linha, "n", o.nome, 15, Pv.Tinta, TextAnchor.MiddleLeft, true);
                UIUtil.Ancorar(n.rectTransform, new Vector2(0, 1), new Vector2(50, -2), new Vector2(226, 24)); n.raycastTarget = false;
                var d = Pv.Texto(linha, "d", o.detalhe, 11, Pv.Mudo, TextAnchor.MiddleLeft);
                UIUtil.Ancorar(d.rectTransform, new Vector2(0, 0), new Vector2(50, 2), new Vector2(226, 18)); d.raycastTarget = false;
                // 08/12/2026 (pente fino de design): "na coleção · animação em produção · precisa de pegs" (~280 un.) quebra em 2 linhas nos
                // 226 e saía por baixo da linha da lista (e encostava no nome): a linha cresce o que a 2ª linha do detalhe precisa
                float extra = Mathf.Max(0f, Mathf.Ceil(d.cachedTextGeneratorForLayout.GetPreferredHeight(o.detalhe ?? "", d.GetGenerationSettings(new Vector2(226f, 0f))) / d.pixelsPerUnit) - 18f);
                if (extra > 0f) { linha.sizeDelta = new Vector2(280, 44 + extra); d.rectTransform.sizeDelta = new Vector2(226, 18 + extra); }
                itensSel.Add(linha.gameObject);
                y += 50f + extra;
            }
            if (opcoes.Count == 0)
            {
                var t = Pv.Texto(listaSel, "vazio", "Nenhuma manobra na coleção ainda.", 14, Pv.Mudo, TextAnchor.MiddleCenter, true);
                UIUtil.Ancorar(t.rectTransform, new Vector2(0, 1), new Vector2(0, -10), new Vector2(280, 40));
                itensSel.Add(t.gameObject);
                y = 60f;
            }
            listaSel.sizeDelta = new Vector2(0, y);
            listaSel.anchoredPosition = Vector2.zero;
            if (botaoFechar != null) Destroy(botaoFechar.gameObject);
            botaoFechar = Pv.Botao(seletor, "fechar", $"Fechar ({Entrada.LetraVaga(vaga)} ou Esc)", Pv.Laranja, () => fechar?.Invoke(), 276, 36, 14);
            UIUtil.Ancorar((RectTransform)botaoFechar.transform, new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(276, 36));
            seletor.gameObject.SetActive(true);
            for (int i = 0; i < VAGAS; i++) aros[i].color = i == vaga ? Pv.Amarelo : AroAzul;
        }

        public void FecharSeletor()
        {
            vagaSeletor = -1;
            if (seletor != null) seletor.gameObject.SetActive(false);
            for (int i = 0; i < VAGAS; i++) aros[i].color = AroAzul;
        }

        /// <summary>Mostra os nomes embaixo dos círculos (com o seletor aberto).</summary>
        public void MostrarNomes(bool v) { for (int i = 0; i < VAGAS; i++) nomes[i].gameObject.SetActive(v); }

        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        /// <summary>Ícone da manobra (Resources/Manobras/&lt;modo&gt;_&lt;id&gt;, branco em fundo transparente).</summary>
        public static Texture2D Icone(string modo, string id)
        {
            if (string.IsNullOrEmpty(modo) || string.IsNullOrEmpty(id)) return null;
            string chave = modo + "_" + id;
            if (cache.TryGetValue(chave, out var t)) return t;
            t = Resources.Load<Texture2D>("Manobras/" + chave);
            if (t == null) Debug.LogWarning($"[Manobras] falta Resources/Manobras/{chave}");
            cache[chave] = t;
            return t;
        }

        /// <summary>
        /// Mostra a barra (modo "bike", "skate" ou "pipa"; null esconde) com as manobras das vagas e o nome de cada uma.
        /// Chamar a cada quadro: só refaz o que mudou.
        /// </summary>
        public void Mostrar(string novoModo, IList<string> vagas, System.Func<string, string> nome)
        {
            bool ver = !Entrada.ModoToque && !string.IsNullOrEmpty(novoModo);
            if (raiz.gameObject.activeSelf != ver)
            {
                raiz.gameObject.SetActive(ver);
                if (!ver) FecharSeletor();
                AbrirEspaco(ver);
            }
            if (!ver) { modo = null; return; }
            bool trocouModo = novoModo != modo;
            modo = novoModo;
            // 02/12/2026 (item 14): a pé (roda "ape") o aviso fala dos itens da bag, não de trocar manobras
            if (trocouModo) avisoTxt.text = modo == "ape" ? $"Roda a pé: itens da sua bag ({Entrada.NomeTeclaInventario})" : $"Para trocar as manobras, abra o inventário ({Entrada.NomeTeclaInventario})";
            for (int i = 0; i < VAGAS; i++)
            {
                string id = vagas != null && i < vagas.Count ? vagas[i] : "";
                if (!trocouModo && id == ids[i]) continue;
                ids[i] = id;
                bool vazia = string.IsNullOrEmpty(id);
                icones[i].texture = vazia ? null : Icone(modo, id);
                icones[i].color = vazia || icones[i].texture == null ? new Color(1, 1, 1, 0) : Color.white;
                vazias[i].gameObject.SetActive(vazia);
                nomes[i].text = vazia ? "vazia" : nome?.Invoke(id) ?? id;
            }
        }

        /// <summary>Aro amarelo enchendo na vaga da manobra em andamento (−1 = nenhuma).</summary>
        public void Andamento(int vaga, float frac)
        {
            for (int i = 0; i < VAGAS; i++) progresso[i].fillAmount = i == vaga ? Mathf.Clamp01(frac) : 0f;
        }

        /// <summary>O painel "Sua pipa" e a distância da rota ficam em cima do minimapa: sobem enquanto o arco aparece.</summary>
        void AbrirEspaco(bool abrir)
        {
            if (painelPipa == null) { painelPipa = canvas.transform.Find("kite") as RectTransform; if (painelPipa != null) painelPipa0 = painelPipa.anchoredPosition; }
            if (distancia == null) { distancia = canvas.transform.Find("distanciaRota") as RectTransform; if (distancia != null) distancia0 = distancia.anchoredPosition; }
            if (painelPipa != null) painelPipa.anchoredPosition = painelPipa0 + (abrir ? new Vector2(0, SOBE) : Vector2.zero);
            if (distancia != null) distancia.anchoredPosition = distancia0 + (abrir ? new Vector2(0, SOBE) : Vector2.zero);
        }
    }
}

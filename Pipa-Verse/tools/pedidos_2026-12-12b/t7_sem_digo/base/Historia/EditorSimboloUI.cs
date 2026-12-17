using System.Collections.Generic;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Missão 2.3 "A assinatura" (roteiro APROVADO em 17/10/2026): editor do símbolo da primeira pipa. Até 3 recortes de papel de
    /// seda (forma, cor, tamanho, posição, giro), com a pipa grande, parada de frente, mudando a cada ajuste (SimboloPipa cola os
    /// recortes na malha do papel). A Bia avisa quando o recorte tem a cor do papel embaixo ("Essa cor some no papel.").
    /// Mouse solto enquanto o editor está aberto.
    /// </summary>
    public class EditorSimboloUI : MonoBehaviour
    {
        /// <summary>As 9 cores do papel de seda (as mesmas da construção, missão 2.2).</summary>
        public static readonly (string nome, Color cor)[] Cores =
        {
            ("Vermelho", new Color(0.80f, 0.07f, 0.06f)), ("Azul", new Color(0.06f, 0.25f, 0.78f)), ("Amarelo", new Color(0.97f, 0.78f, 0.08f)),
            ("Verde", new Color(0.12f, 0.58f, 0.22f)), ("Laranja", new Color(0.95f, 0.42f, 0.05f)), ("Roxo", new Color(0.42f, 0.12f, 0.62f)),
            ("Branco", new Color(0.95f, 0.95f, 0.93f)), ("Preto", new Color(0.12f, 0.12f, 0.13f)), ("Rosa", new Color(0.93f, 0.35f, 0.6f)),
        };
        const float TAM_MIN = 0.06f, TAM_MAX = 0.34f, PASSO_TAM = 0.02f, PASSO_POS = 0.025f, PASSO_GIRO = 15f;

        RectTransform painel;
        RawImage imagem;
        Text formaTxt, corTxt, tamTxt, dicaTxt;
        Image corAmostra;
        readonly List<Button> abas = new List<Button>();
        Entrada entrada;
        OficinaUI oficina;
        GameObject pipa;
        string modelo;
        Color papelCima, papelBaixo;
        float vCruz;
        readonly List<SimboloPipa.Recorte> lista = new List<SimboloPipa.Recorte>();
        int atual;
        System.Action<string> aoConcluir;

        public bool Ativo => painel != null && painel.gameObject.activeSelf;
        public string Simbolo => SimboloPipa.Escrever(lista);

        public void Configurar(Canvas canvas, Entrada entrada, OficinaUI oficina)
        {
            this.entrada = entrada; this.oficina = oficina;
            painel = Pv.CartaoEm(canvas.transform, "editor_simbolo", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(980, 600), null, 22f, 6f);
            // 08/12/2026 (pente fino de design): título centrado no cartão e na faixa de cima (64 un., acima da pipa); antes começava
            // em x = 270 (meio da prévia, nem centrado nem alinhado a uma coluna) e descia até encostar na borda da prévia
            var tit = Pv.Texto(painel, "titulo", "A assinatura da sua pipa", 26, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(tit.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(940, 40));
            // a pipa grande à esquerda (a prévia da oficina, parada de frente)
            var fundo = Pv.Arredondado(painel, "fundo_previa", Pv.Creme, 16f).rectTransform;
            fundo.anchorMin = new Vector2(0f, 0f); fundo.anchorMax = new Vector2(0f, 1f); fundo.pivot = new Vector2(0f, 0.5f);
            fundo.offsetMin = new Vector2(20f, 20f); fundo.offsetMax = new Vector2(520f, -64f);
            var ig = new GameObject("pipa", typeof(RectTransform), typeof(RawImage));
            ig.transform.SetParent(fundo, false);
            imagem = ig.GetComponent<RawImage>();
            var irt = (RectTransform)ig.transform; irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            imagem.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
            // 08/12/2026 (pente fino de design): a prévia (520×558, proporção 0,93) esticava 4 % na largura no fundo de 500×516
            // (o círculo saía oval); agora cabe sem deformar, centrada (as sobras ficam no creme do fundo, a mesma cor da câmera)
            var fit = ig.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 520f / 558f;
            // controles à direita (posições = canto de cima à esquerda de cada peça, dentro do cartão de 980 de largura)
            const float XR = 545f, XB = 660f;   // rótulos | botões
            float y = -86f;
            void Rotulo(string t, float yy) { var r = Pv.Texto(painel, "rot_" + t, t, 17, Pv.Tinta, TextAnchor.MiddleLeft); UIUtil.Ancorar(r.rectTransform, new Vector2(0f, 1f), new Vector2(XR, yy), new Vector2(110, 38)); }
            Button B(string nome, string rot, float x, float yy, float w, System.Action a, bool laranja = false)
            {
                var b = Pv.Botao(painel, nome, rot, laranja ? Pv.Laranja : Pv.Tinta, a, w, 38, 16);
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(x, yy), new Vector2(w, 38));
                return b;
            }
            Text Valor(string nome, float x, float yy, float w) { var t = Pv.Texto(painel, nome, "", 17, Pv.Tinta, TextAnchor.MiddleCenter, true); UIUtil.Ancorar(t.rectTransform, new Vector2(0f, 1f), new Vector2(x, yy), new Vector2(w, 38)); return t; }

            Rotulo("Recorte", y);
            for (int i = 0; i < SimboloPipa.MaxRecortes; i++) { int k = i; abas.Add(B("aba" + i, (i + 1).ToString(), XB + i * 50, y, 44, () => Selecionar(k))); }
            // 08/12/2026 (pente fino de design): vão de 6 un. igual ao das abas (era 10 e 6) e "apagar" 66 → 70 (o rótulo encolhia);
            // a fileira termina no mesmo x = 960 (20 un. da borda do cartão)
            // (rótulos com inicial maiúscula como os outros botões do jogo e o "Pronto, recortar e colar" deste cartão)
            B("novo", "+ Novo", XB + 150, y, 74, Novo);
            B("apagar", "Apagar", XB + 230, y, 70, Apagar);
            y -= 56; Rotulo("Forma", y);
            B("forma_menos", "◀", XB, y, 44, () => Forma(-1)); formaTxt = Valor("forma", XB + 48, y, 160); B("forma_mais", "▶", XB + 212, y, 44, () => Forma(1));
            y -= 56; Rotulo("Cor", y);
            B("cor_menos", "◀", XB, y, 44, () => Cor(-1));
            corAmostra = Pv.Arredondado(painel, "amostra", Color.white, 8f); UIUtil.Ancorar(corAmostra.rectTransform, new Vector2(0f, 1f), new Vector2(XB + 54, y - 5), new Vector2(28, 28));
            corTxt = Valor("cor", XB + 84, y, 124); B("cor_mais", "▶", XB + 212, y, 44, () => Cor(1));
            y -= 56; Rotulo("Tamanho", y);
            B("tam_menos", "−", XB, y, 44, () => Tam(-1)); tamTxt = Valor("tam", XB + 48, y, 160); B("tam_mais", "+", XB + 212, y, 44, () => Tam(1));
            y -= 56; Rotulo("Posição", y);
            B("esq", "◀", XB, y, 44, () => Mover(-1, 0)); B("cima", "▲", XB + 50, y, 44, () => Mover(0, 1));
            B("baixo", "▼", XB + 100, y, 44, () => Mover(0, -1)); B("dir", "▶", XB + 150, y, 44, () => Mover(1, 0));
            y -= 56; Rotulo("Giro", y);
            B("giro_menos", "−15°", XB, y, 70, () => Girar(1)); B("giro_mais", "+15°", XB + 76, y, 70, () => Girar(-1));
            dicaTxt = Pv.Texto(painel, "dica", "", 17, Pv.Tinta, TextAnchor.UpperLeft);
            UIUtil.Ancorar(dicaTxt.rectTransform, new Vector2(0f, 1f), new Vector2(XR, y - 62), new Vector2(415, 70));
            dicaTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            B("pronto", "Pronto, recortar e colar", XR, -536, 415, Concluir, true);
            painel.gameObject.SetActive(false);
        }

        /// <summary>Abre o editor com a pipa do jogador (modelo, cores, imperfeições) e o símbolo inicial (vazio = uma estrela).</summary>
        public void Abrir(string modelo, Color cima, Color baixo, ImperfeicoesPipa imp, string simbolo, float vCruz, System.Action<string> ao)
        {
            this.modelo = modelo; papelCima = cima; papelBaixo = baixo; this.vCruz = vCruz; aoConcluir = ao;
            lista.Clear(); lista.AddRange(SimboloPipa.Ler(simbolo));
            if (lista.Count == 0) lista.Add(new SimboloPipa.Recorte { forma = "estrela", cor = Contraste(cima), tam = 0.16f, u = 0.5f, v = Mathf.Clamp01(vCruz + 0.12f) });
            atual = 0;
            pipa = PipaRealista.Construir(cima, baixo, false, null, 1f, modelo, imp);
            oficina.parado = true;
            oficina.MostrarPrevia(pipa, "", false);
            imagem.texture = oficina.TexturaPrevia;
            // 08/12/2026 (pente fino de design): a proporção da imagem segue a da prévia (sem esticar)
            if (imagem.texture != null && imagem.GetComponent<AspectRatioFitter>() is AspectRatioFitter fit) fit.aspectRatio = imagem.texture.width / (float)Mathf.Max(1, imagem.texture.height);
            painel.gameObject.SetActive(true);
            entrada?.SoltarMouse();
            Atualizar();
        }

        static Color Contraste(Color papel)
        {
            foreach (var (_, c) in Cores) if (Distancia(c, papel) > 0.6f) return c;
            return Color.white;
        }
        static float Distancia(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        SimboloPipa.Recorte R => lista.Count > 0 ? lista[Mathf.Clamp(atual, 0, lista.Count - 1)] : null;

        void Selecionar(int i) { if (i < lista.Count) { atual = i; Atualizar(false); } }
        void Novo()
        {
            if (lista.Count >= SimboloPipa.MaxRecortes) { Dica("Bia: Três recortes já tá bom. Mais que isso ninguém entende lá de baixo."); return; }
            var b = R;
            lista.Add(new SimboloPipa.Recorte { forma = "circulo", cor = Contraste(papelCima), tam = 0.1f, u = b != null ? Mathf.Clamp(b.u + 0.12f, 0.1f, 0.9f) : 0.5f, v = b != null ? b.v : 0.6f });
            atual = lista.Count - 1; Atualizar();
        }
        void Apagar() { if (lista.Count == 0) return; lista.RemoveAt(atual); atual = Mathf.Max(0, atual - 1); Atualizar(); }
        void Forma(int d)
        {
            var r = R; if (r == null) return;
            int i = System.Array.IndexOf(SimboloPipa.Formas, r.forma); i = (i + d + SimboloPipa.Formas.Length) % SimboloPipa.Formas.Length;
            r.forma = SimboloPipa.Formas[i]; Atualizar();
        }
        void Cor(int d)
        {
            var r = R; if (r == null) return;
            int i = 0; for (int k = 0; k < Cores.Length; k++) if (Distancia(Cores[k].cor, r.cor) < 0.02f) i = k;
            i = (i + d + Cores.Length) % Cores.Length; r.cor = Cores[i].cor; Atualizar();
        }
        void Tam(int d) { var r = R; if (r == null) return; r.tam = Mathf.Clamp(r.tam + d * PASSO_TAM, TAM_MIN, TAM_MAX); Atualizar(); }
        void Mover(int dx, int dy) { var r = R; if (r == null) return; r.u = Mathf.Clamp(r.u + dx * PASSO_POS, 0.08f, 0.92f); r.v = Mathf.Clamp(r.v + dy * PASSO_POS, 0.06f, 0.94f); Atualizar(); }
        void Girar(int d) { var r = R; if (r == null) return; r.giro = Mathf.Repeat(r.giro + d * PASSO_GIRO, 360f); Atualizar(); }

        /// <summary>Teste por gancho: define o recorte i (cria se faltar) e redesenha.</summary>
        public void Definir(int i, string forma, Color cor, float tam, float u, float v, float giro)
        {
            while (lista.Count <= i && lista.Count < SimboloPipa.MaxRecortes) lista.Add(new SimboloPipa.Recorte());
            i = Mathf.Min(i, lista.Count - 1);
            lista[i] = new SimboloPipa.Recorte { forma = forma, cor = cor, tam = Mathf.Clamp(tam, TAM_MIN, TAM_MAX), u = u, v = v, giro = giro };
            atual = i; Atualizar();
        }

        void Atualizar(bool redesenhar = true)
        {
            for (int i = 0; i < abas.Count; i++)
            {
                abas[i].gameObject.SetActive(i < lista.Count);
                // 08/12/2026 (pente fino de design): a cor vai na face do botão (targetGraphic); a raiz do Pv.Botao não tem Image,
                // então a aba do recorte escolhido nunca ficava laranja
                var img = abas[i].targetGraphic as Image; if (img != null) img.color = i == atual ? Pv.Laranja : Pv.Tinta;
            }
            var r = R;
            if (r != null)
            {
                formaTxt.text = SimboloPipa.NomesFormas[Mathf.Max(0, System.Array.IndexOf(SimboloPipa.Formas, r.forma))];
                string nomeCor = "—"; foreach (var (n, c) in Cores) if (Distancia(c, r.cor) < 0.02f) nomeCor = n;
                corTxt.text = nomeCor; corAmostra.color = r.cor;
                tamTxt.text = $"{r.tam * 100f:0} cm";
                // a Bia confere se o recorte aparece no papel de baixo dele
                var papel = r.v >= vCruz ? papelCima : papelBaixo;
                Dica(Distancia(r.cor, papel) < 0.3f ? "Bia: Essa cor some no papel." : "Até 3 recortes de seda. Marca boa a gente reconhece de longe.");
            }
            else { formaTxt.text = corTxt.text = tamTxt.text = "—"; Dica("Cole pelo menos um recorte."); }
            if (redesenhar && pipa != null) SimboloPipa.Aplicar(pipa, Simbolo, modelo, true);
        }

        void Dica(string t) => dicaTxt.text = t;

        /// <summary>Pronto: devolve o símbolo e fecha (precisa de pelo menos um recorte).</summary>
        public void Concluir()
        {
            if (lista.Count == 0) { Dica("Cole pelo menos um recorte."); return; }
            var s = Simbolo;
            Fechar();
            var cb = aoConcluir; aoConcluir = null;
            cb?.Invoke(s);
        }

        public void Fechar()
        {
            painel.gameObject.SetActive(false);
            oficina.parado = false;
            oficina.EsconderPrevia();
            pipa = null;
            if (entrada != null && !entrada.touchMode) entrada.TravarMouse();
        }
    }
}

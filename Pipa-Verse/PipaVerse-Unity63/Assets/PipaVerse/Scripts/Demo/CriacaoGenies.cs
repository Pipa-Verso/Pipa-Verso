#if GENIES_SDK
using System;
using System.Collections.Generic;
using System.Threading;
using System.Linq;
using Cysharp.Threading.Tasks;
using PipaVerse.Avatares;
using PipaVerse.AvatarProprio;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Criação do personagem: corpo, pele, cabelo, rosto e roupas do catálogo PRÓPRIO (13/10/2026, engenharia reversa do
    /// Genies — tudo local, sem SDK e sem internet), com o avatar girando numa prévia 3D. O resultado é a ficha do avatar
    /// (JSON no mesmo formato de antes), guardada no progresso. Também serve de barbearia (só cabelo e rosto).
    /// 07/10/2026 (Eduardo: "menu de criação de avatar sem a nova UI"): visual Pipaverso (classe Pv, como o menu inicial):
    /// fundo da tela inicial com véu creme, prévia num cartão, painel de papel, abas/chips em botões gordinhos (amarelo =
    /// ativo), células arredondadas, "Aleatório" roxo e "Confirmar" laranja. A lógica não mudou.
    /// 14/10/2026 (Eduardo: "cheio de bug e completamente desorganizado"): cada aba tem sub-abas sempre visíveis (até duas
    /// fileiras: Roupas mostra as 12 categorias, inclusive Sapatos); traços do corpo e do rosto em controles deslizantes
    /// por grupo (Medidas, Olhos, Sobrancelhas, Nariz, Boca, Queixo); Cabelo separado de Barba e das cores.
    /// </summary>
    public class CriacaoGenies : MonoBehaviour
    {
        enum Aba { Corpo, Pele, Cabelo, Rosto, Roupas }

        RectTransform raiz, grade, chipsRoupa, carregando;
        InputField nomeCampo;
        Text titulo, statusTexto;
        readonly Dictionary<Aba, Button> botoesAba = new Dictionary<Aba, Button>();
        readonly List<Transform> alvosCamadaPreview = new List<Transform>();
        Aba aba = Aba.Corpo;
        string categoriaRoupa = "Shirt";
        /// <summary>Sub-aba atual (14/10: cada aba tem as suas, todas visíveis em até duas fileiras).</summary>
        string sub = "tipo";
        readonly Dictionary<Aba, string> ultimaSub = new Dictionary<Aba, string>();
        bool modoBarbearia;
        int ocupado;
        CancellationTokenSource cts;

        AvatarJogador avatar;
        RoupaGeniesDef[] roupasLocais = Array.Empty<RoupaGeniesDef>();
        GameObject roupaLocalCimaObj, roupaLocalBaixoObj;
        string roupaLocalCimaId = "", roupaLocalBaixoId = "";
        // 20/10/2026 (T4, roupa da loja por cima da peça do catálogo): vagas em que o jogador escolheu peça do CATÁLOGO nesta
        // criação — a roupa da loja que o avatar já vestia (JogoDemo.roupaCimaObj/roupaBaixoObj) sai dessas vagas
        bool catalogoNaCima, catalogoNaBaixo;
        Camera camPreview;
        RawImage preview;
        RenderTexture rt;
        Transform alvo;
        float giro = 0f, zoom, zoomAlvo;
        bool arrastando;

        string genero = "Male";
        string corpo = "";

        /// <summary>(nome, definição JSON) ao confirmar.</summary>
        public Action<string, string> aoConfirmar;
        public Action aoFecharBarbearia;
        /// <summary>20/10/2026 (T4): peça do catálogo escolhida na vaga de cima/baixo — o jogo tira a roupa da loja dessa vaga.</summary>
        public Action<bool, bool> aoCatalogoNaVaga;
        public Action aoSairBarbearia;
        public bool Aberto => raiz != null && raiz.gameObject.activeSelf;

        // 31/10/2026: + Luvas (luvas e munhequeiras), Meias (meião e polainas) e Cinto, das roupas das meninas
        static readonly string[] OrdemCategorias = { "Shirt", "Hoodie", "Jacket", "Pants", "Shorts", "Skirt", "Dress", "Shoes", "Meias", "Luvas", "Cinto", "Earrings", "Glasses", "Hat", "Mask" };
        /// <summary>
        /// 03/11/2026: categorias de ACESSÓRIO opcional — a grade delas começa com a célula "Nenhum". Camiseta, calça/saia,
        /// vestido e sapato ficam fora (são a roupa do corpo; tirar continua sendo clicar na peça vestida).
        /// </summary>
        static readonly HashSet<string> CategoriasOpcionais = new HashSet<string> { "Earrings", "Glasses", "Hat", "Mask", "Luvas", "Meias", "Cinto" };
        static readonly string[] TermosNaoCabelo =
        {
            "jacket", "hoodie", "shirt", "pants", "shorts", "skirt", "dress", "shoe", "sneaker", "boot", "cape",
            "hat", "cap", "beanie", "helmet", "headband", "bandana", "crown", "tiara", "visor", "mask", "glasses",
            "earring", "necklace", "glove", "bag", "backpack",
        };
        static readonly Dictionary<string, string> NomesCategorias = new Dictionary<string, string>
        {
            ["Shirt"] = "Camisetas", ["Hoodie"] = "Moletons", ["Jacket"] = "Jaquetas",
            ["Pants"] = "Calças", ["Shorts"] = "Bermudas", ["Skirt"] = "Saias",
            ["Dress"] = "Vestidos", ["Shoes"] = "Sapatos", ["Earrings"] = "Brincos",
            ["Glasses"] = "Óculos", ["Hat"] = "Chapéus", ["Mask"] = "Máscaras",
            ["Luvas"] = "Luvas", ["Meias"] = "Meias", ["Cinto"] = "Cintos",
        };

        // 31/10/2026 (Eduardo: "uma aba masculino e feminino para separar as roupas", loja e guarda-roupa): na aba Roupas, uma
        // fileira Masculino | Feminino acima das categorias. Abre na do corpo do avatar; depois que o jogador escolhe uma, ela fica
        // até fechar. Peças unissex aparecem nas duas; só aparecem as categorias que têm peça na aba escolhida.
        bool? abaPublicoEscolhida;
        readonly Dictionary<bool, Button> botoesPublico = new Dictionary<bool, Button>();
        bool AbaMasculina
        {
            get
            {
                if (abaPublicoEscolhida.HasValue) return abaPublicoEscolhida.Value;
                var m = avatar != null ? avatar.Montado : null;
                return m != null ? m.Masculino : genero == "Male";
            }
        }
        bool NaAbaPublico(EntradaCatalogo e) => Publico.NaAba(e.publico, AbaMasculina);
        /// <summary>
        /// 02/12/2026 (item 06, Eduardo: "as roupas do modo aleatório são roupas que não tem ali para escolher"): a ÚNICA fonte das
        /// peças de roupa de uma categoria — a grade, as sub-abas e o Aleatório usam esta mesma lista (catálogo do espelho, aba
        /// Masculino/Feminino aberta). Antes o Aleatório filtrava pelo corpo sorteado e a grade pela aba escolhida: vestia peça
        /// que a aba mostrada não tinha.
        /// </summary>
        IEnumerable<EntradaCatalogo> PecasDaGrade(CatalogoAvatar cat, string categoria) =>
            cat == null ? Enumerable.Empty<EntradaCatalogo>() : cat.Lista(TipoPeca.Roupa, categoria).Where(NaAbaPublico);

        bool Autorizada(EntradaCatalogo e) => filtroPosse == null || filtroPosse(e);

        // Na prévia é possível experimentar peças da loja sem comprar ou mudar a bag.
        EntradaCatalogo EmPrevia()
        {
            if (filtroPosse == null || avatar == null || avatar.Montado == null) return null;
            var cat = CatalogoAvatar.Instancia;
            foreach (var id in avatar.Montado.pecas)
            {
                var e = cat.Entrada(id);
                if (e != null && e.tipo == TipoPeca.Roupa && !Autorizada(e)) return e;
            }
            return null;
        }

        /// <summary>12/12/2026 (T3, lobby online): peças que o jogador pode vestir (null = todas, como antes).</summary>
        public System.Func<EntradaCatalogo, bool> filtroPosse;
        readonly List<(string categoria, string nome)> categoriasRoupas = new List<(string, string)>();

        /// <summary>Sub-abas de cada aba (id, rótulo). Roupas usa as categorias do catálogo.</summary>
        List<(string id, string nome)> SubAbas(Aba a)
        {
            switch (a)
            {
                case Aba.Corpo: return new List<(string, string)> { ("tipo", "Corpo"), ("medidas", "Tronco"), ("proporcoes", "Proporções") };
                case Aba.Pele: return new List<(string, string)> { ("tom", "Tom de pele") };
                case Aba.Cabelo: return new List<(string, string)> { ("cabelo", "Cabelo"), ("cor_cabelo", "Cor do cabelo"), ("barba", "Barba"), ("cor_barba", "Cor da barba") };
                case Aba.Rosto: return new List<(string, string)> { ("cor_olhos", "Cor dos olhos"), ("cor_sobr", "Cor sobrancelha"), ("olhos", "Olhos"), ("sobrancelhas", "Sobrancelhas"), ("nariz", "Nariz"), ("boca", "Boca"), ("queixo", "Queixo") };
                default:
                    // 31/10/2026: só as categorias com peça na aba Masculino/Feminino atual (todas, se o catálogo não responder)
                    var cat = CatalogoAvatar.Instancia;
                    var com = cat == null ? categoriasRoupas : categoriasRoupas.Where(c => PecasDaGrade(cat, c.categoria).Any()).ToList();
                    return (com.Count > 0 ? com : categoriasRoupas).Select(c => (c.categoria, c.nome)).ToList();
            }
        }

        // traços por sub-aba (ids do catálogo, AvatarFeatureStat do Genies)
        static readonly Dictionary<string, string[]> TracosDaSub = new Dictionary<string, string[]>
        {
            ["medidas"] = new[] { "Body_NeckThickness", "Body_ShoulderBroadness", "Body_ChestBustline", "Body_ArmsThickness", "Body_WaistThickness" },
            ["proporcoes"] = new[] { "Body_BellyFullness", "Body_HipsThickness", "Body_HipSize", "Body_LegsThickness" },
            ["olhos"] = new[] { "Eyes_Size", "Eyes_VerticalPosition", "Eyes_Spacing", "Eyes_Rotation" },
            ["sobrancelhas"] = new[] { "EyeBrows_Thickness", "EyeBrows_Length", "EyeBrows_VerticalPosition", "EyeBrows_Spacing" },
            ["nariz"] = new[] { "Nose_Width", "Nose_Length", "Nose_VerticalPosition", "Nose_Tilt", "Nose_Projection" },
            ["boca"] = new[] { "Lips_Width", "Lips_Fullness", "Lips_VerticalPosition" },
            ["queixo"] = new[] { "Jaw_Width", "Jaw_Length" },
        };
        RectTransform conteudoChips;
        Text textoAleatorio;

        // 03/11/2026 (Eduardo, vídeo do guarda-roupa: "o avatar no espelho fica todo escuro"): a prévia só desenha a camada do
        // jogador e herdava a luz da cena — dentro do quarto do Prólogo o sol fica desligado e, de noite, o volume escurece a
        // exposição. Agora ela tem luz de estúdio PRÓPRIA (principal + preenchimento + contraluz, direcionais presas na câmera
        // da prévia) e um ambiente próprio, ligados só enquanto a câmera da prévia desenha (RenderPipelineManager) — o resto do
        // jogo não recebe essa luz, e a hora do dia / o clima não mudam a prévia.
        /// <summary>Uma luz de estúdio da prévia: direção em graus relativa à câmera da prévia (x = para baixo, y = para a direita).</summary>
        [Serializable]
        public class LuzPreviaDef
        {
            public string nome;
            public Color cor = Color.white;
            public float intensidade = 1f;
            [Tooltip("Graus relativos à câmera da prévia: x inclina para baixo, y gira para a direita (180 = vem de trás do avatar).")]
            public Vector2 angulos;
            public LuzPreviaDef() { }
            public LuzPreviaDef(string n, Color c, float i, Vector2 a) { nome = n; cor = c; intensidade = i; angulos = a; }
        }

        [Header("Luz da prévia (03/11/2026)")]
        public LuzPreviaDef[] luzesPrevia =
        {
            new LuzPreviaDef("principal",     new Color(1f, 0.95f, 0.88f), 1.15f, new Vector2(30f, 35f)),    // quente, de cima-esquerda da câmera
            new LuzPreviaDef("preenchimento", new Color(0.86f, 0.9f, 1f),  0.5f,  new Vector2(8f, -45f)),    // suave, do outro lado
            new LuzPreviaDef("contraluz",     new Color(0.8f, 0.88f, 1f),  0.75f, new Vector2(25f, 165f)),   // recorte do contorno, de trás
        };
        [Tooltip("Luz ambiente (sem direção) na prévia: as sombras do rosto e da roupa nunca ficam pretas.")]
        public Color ambientePrevia = new Color(0.5f, 0.49f, 0.47f);
        [Tooltip("Desliga as luzes direcionais da cena (sol/lua) só enquanto a prévia desenha: a prévia não depende da hora.")]
        public bool previaSemLuzDaCena = true;
        [Tooltip("A prévia ignora os volumes de pós-processo da cena (exposição da noite, clima).")]
        public bool previaSemVolumes = true;
        [Tooltip("Barbearia: a prévia mostra a loja inteira — por padrão fica com a luz da loja (sem o estúdio).")]
        public bool estudioNaBarbearia = false;
        Light[] luzesEstudio;
        UnityEngine.Rendering.Universal.UniversalAdditionalCameraData dadosPreview;
        LayerMask volumesAntes;
        bool estudioAtivo, estudioLigadoAgora;
        UnityEngine.Rendering.SphericalHarmonicsL2 ambienteAntes;
        readonly List<Light> desligadasNaPrevia = new List<Light>();

        // 03/11/2026 (Eduardo: "deu confirmar sem querer… dei S para voltar, não volta"): "Voltar (Esc)" no espelho/guarda-roupa
        // (desfaz o que mudou nesta abertura) e na barbearia (= Sair)
        Button botaoVoltar;
        Action aoEtapaCancelada;
        bool etapaRoupas;
        /// <summary>18/11/2026 (T10): a etapa aberta é o menu único da primeira vez (físico + roupas, todas as abas).</summary>
        bool etapaCompleta;
        /// <summary>Aviso que o próximo preenchimento mostra no status (o preenchimento limpa o status).</summary>
        string avisoPendente;

        public void Configurar(Canvas canvas, AvatarJogador avatar, Transform alvoPreview, RoupaGeniesDef[] roupasLocais)
        {
            this.avatar = avatar;
            this.roupasLocais = roupasLocais ?? Array.Empty<RoupaGeniesDef>();
            if (avatar != null) avatar.AoCarregar += AoCarregarAvatar;
            alvo = alvoPreview;
            if (alvo != null)
                foreach (var r in alvo.GetComponentsInChildren<Renderer>(true))
                    r.gameObject.layer = Tri.CamadaJogador;
            raiz = UIUtil.Painel(canvas.transform, "criacao_genies", Pv.Papel);
            UIUtil.Esticar(raiz);
            raiz.GetComponent<Image>().raycastTarget = true;
            var texFundo = Resources.Load<Texture2D>("TelaInicial/fundo");
            if (texFundo != null)
            {
                var fundo = new GameObject("fundo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                fundo.transform.SetParent(raiz, false); fundo.texture = texFundo; fundo.raycastTarget = false; UIUtil.Esticar(fundo.rectTransform);
                var fitter = fundo.gameObject.AddComponent<AspectRatioFitter>(); fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fitter.aspectRatio = texFundo.width / (float)texFundo.height;
                var veu = UIUtil.Painel(raiz, "veu", new Color(Pv.Papel.r, Pv.Papel.g, Pv.Papel.b, 0.55f)); UIUtil.Esticar(veu); veu.GetComponent<Image>().raycastTarget = false;
            }
            var molduraPrev = Pv.Cartao(raiz, "moldura_previa", Pv.Creme, 28f, 7f);
            // 08/12/2026 (pente fino de design): a moldura da prévia (496×616 em x -250) e o painel (500×620 em x +250) ficavam a
            // 2 un. um do outro (as bordas dos dois cartões se encostavam) e com o topo/pé desalinhados em 2 un. Agora os dois têm
            // 500×620 e ficam em ±262: vão de 24 entre eles e margens iguais (128) dos dois lados da tela. A prévia (máscara, cantos,
            // "carregando") segue a moldura, com a mesma margem de 8 (raio 28 − 8 = 20, concêntrico)
            UIUtil.Ancorar(molduraPrev, new Vector2(0.5f, 0.5f), new Vector2(-262, -8), new Vector2(500, 620));

            // prévia 3D à esquerda (arrastar gira; roda do mouse aproxima)
            // 06/11/2026 (agente RR, recado do QQ: 32 MB sempre alocados): a RT nasce ao abrir a tela (GarantirRt) e é destruída ao fechar
            // 21/10/2026 (Eduardo: "arredonda o quadro onde é exibido o avatar"): a prévia fica dentro de uma máscara de cantos
            // arredondados, concêntrica com a moldura creme (raio 28 - margem 8 = 20); antes os cantos da imagem eram retos
            var mascaraPrev = Pv.Arredondado(raiz, "mascara_previa", Color.white, 20f);
            mascaraPrev.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            UIUtil.Ancorar(mascaraPrev.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-262, -8), new Vector2(484, 604));   // 08/12/2026: segue a moldura (era -250, 480×600)
            var pgo = new GameObject("preview", typeof(RectTransform), typeof(RawImage), typeof(ArrastoPreview));
            pgo.transform.SetParent(mascaraPrev.rectTransform, false);
            preview = pgo.GetComponent<RawImage>();
            preview.texture = rt;
            UIUtil.Esticar(preview.rectTransform);
            // 21/10/2026 (2ª): o Mask recorta por stencil, sem antisserrilhado (borda em degraus de pixel); por cima, em cada canto,
            // um quarto de moldura creme com o arco suave (mesmo raio 20, mesmo centro) esconde os degraus
            CantosSuaves(raiz, new Vector2(-262, -8), new Vector2(484, 604), 20f, Pv.Creme);   // 08/12/2026: segue a máscara
            var arrasto = pgo.GetComponent<ArrastoPreview>();
            arrasto.aoArrastar = d => giro -= d.x * 0.35f;
            arrasto.aoRolar = r => zoomAlvo = Mathf.Clamp01(zoomAlvo + r * 0.1f);
            var cgo = new GameObject("CamPreviewGenies");
            cgo.transform.SetParent(transform, false);
            camPreview = cgo.AddComponent<Camera>();
            camPreview.targetTexture = rt;
            camPreview.fieldOfView = 35f;
            camPreview.nearClipPlane = 0.05f;
            camPreview.farClipPlane = 60f;
            camPreview.cullingMask = 1 << Tri.CamadaJogador;
            camPreview.clearFlags = CameraClearFlags.SolidColor;
            camPreview.backgroundColor = Pv.Creme;
            var cameraData = cgo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            // A prévia tem profundidade própria; não reutilizar a oclusão em tela da câmera do jogo.
            cameraData.SetRenderer(1);
            dadosPreview = cameraData;
            volumesAntes = cameraData.volumeLayerMask;
            camPreview.enabled = false;
            CriarLuzesEstudio();
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += AntesDeDesenhar;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += DepoisDeDesenhar;
            var dica = Pv.Texto(raiz, "dica", "Arraste para girar · roda do mouse aproxima", 13, Pv.Mudo, TextAnchor.MiddleCenter);   // 08/12/2026 (pente fino): maiúscula no início, como os outros textos da tela
            UIUtil.Ancorar(dica.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-262, -336), new Vector2(480, 20));   // 08/12/2026: centrada sob a moldura (era -250)

            // painel à direita
            var painel = Pv.Cartao(raiz, "painel", Pv.Papel, 28f, 7f);
            UIUtil.Ancorar(painel, new Vector2(0.5f, 0.5f), new Vector2(262, -8), new Vector2(500, 620));   // 08/12/2026: 250 → 262 (vão de 24 para a prévia)
            titulo = Pv.Texto(painel, "titulo", "Crie seu personagem", 30, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0, 1), new Vector2(20, -12), new Vector2(330, 38));   // 03/11: 460 → 330 (cabe o Voltar)
            // 03/11/2026: Voltar (Esc) no canto de cima — sai sem confirmar (espelho/guarda-roupa desfazem; barbearia = Sair)
            botaoVoltar = Pv.Botao(painel, "voltar", "Voltar (Esc)", Color.white, Voltar, 120, 34, 15);
            UIUtil.Ancorar((RectTransform)botaoVoltar.transform, new Vector2(0, 1), new Vector2(360, -14), new Vector2(120, 34));
            botaoVoltar.gameObject.SetActive(false);

            var campoImg = Pv.Arredondado(painel, "campo", Color.white, 14f); var campo = campoImg.rectTransform;
            UIUtil.Ancorar(campo, new Vector2(0, 1), new Vector2(20, -56), new Vector2(460, 38));
            campoImg.raycastTarget = true;
            var contorno = campoImg.gameObject.AddComponent<Outline>(); contorno.effectColor = Pv.Borda; contorno.effectDistance = new Vector2(2, -2);
            nomeCampo = campo.gameObject.AddComponent<InputField>();
            var ct = Pv.Texto(campo, "t", "", 17, Pv.Tinta);
            UIUtil.Esticar(ct.rectTransform, 12);
            ct.supportRichText = false;
            var ph = Pv.Texto(campo, "ph", "Seu nome em Reelo City", 17, Pv.Rotulo);
            UIUtil.Esticar(ph.rectTransform, 12);   // 08/12/2026 (pente fino de design): 10 → 12, a mesma margem do texto digitado (ele pulava 2 un. ao digitar)
            nomeCampo.textComponent = ct;
            nomeCampo.placeholder = ph;
            nomeCampo.characterLimit = 16;

            // abas
            var abas = new[] { (Aba.Corpo, "Corpo"), (Aba.Pele, "Pele"), (Aba.Cabelo, "Cabelo"), (Aba.Rosto, "Rosto"), (Aba.Roupas, "Roupas") };
            for (int i = 0; i < abas.Length; i++)
            {
                var (a, nome) = abas[i];
                // 08/12/2026 (pente fino de design): 86 de largura e passo 92 fechavam a fileira em 474 (margem 26 à direita e 20 à
                // esquerda); o campo do nome e as sub-abas fecham em 480. Agora a largura divide os 460 (vão 6, como as sub-abas)
                var b = Pv.Botao(painel, "aba_" + nome, nome, Color.white, () => MudarAba(a), LARG_ABA, 34, 17);
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * PASSO_ABA, -106), new Vector2(LARG_ABA, 34));
                botoesAba[a] = b;
            }
            // sub-abas: bloco fixo, em até duas fileiras, sempre todas visíveis (14/10: a fileira rolável escondia Sapatos etc.)
            chipsRoupa = UIUtil.Vazio(painel, "sub_abas");
            UIUtil.Ancorar(chipsRoupa, new Vector2(0, 1), new Vector2(20, -146), new Vector2(460, 66));
            foreach (var key in OrdemCategorias)
                categoriasRoupas.Add((key, NomesCategorias.TryGetValue(key, out var nome) ? nome : key));

            // grade de opções (rolável)
            var scrollGo = new GameObject("rolagem", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(painel, false);
            var srt = (RectTransform)scrollGo.transform; areaGrade = srt;
            UIUtil.Ancorar(srt, new Vector2(0, 1), new Vector2(20, -206), new Vector2(460, 330));
            scrollGo.GetComponent<Image>().color = new Color(Pv.Creme.r, Pv.Creme.g, Pv.Creme.b, 0.45f);
            grade = UIUtil.Vazio(srt, "grade");
            grade.anchorMin = new Vector2(0, 1); grade.anchorMax = new Vector2(1, 1); grade.pivot = new Vector2(0.5f, 1);
            grade.anchoredPosition = Vector2.zero;
            grade.sizeDelta = Vector2.zero; // mesma largura da área rolável
            var gl = layoutGrade = grade.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(80, 80);
            gl.spacing = new Vector2(10, 10);
            gl.padding = new RectOffset(10, 10, 10, 10);
            grade.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = grade; sr.horizontal = false; sr.viewport = srt; sr.scrollSensitivity = 30f;

            statusTexto = Pv.Texto(painel, "status", "", 13, Pv.Mudo, TextAnchor.MiddleLeft);
            UIUtil.Ancorar(statusTexto.rectTransform, new Vector2(0, 0), new Vector2(20, 64), new Vector2(460, 20));

            var botaoSecundario = Pv.Botao(painel, "aleatorio", "Aleatório", Pv.Roxo, AcaoBotaoSecundario, 140, 46, 20);
            UIUtil.Ancorar((RectTransform)botaoSecundario.transform, new Vector2(0, 0), new Vector2(20, 16), new Vector2(140, 46));
            textoAleatorio = botaoSecundario.GetComponentInChildren<Text>();
            var ok = Pv.Botao(painel, "ok", "Confirmar e entrar em Reelo City", Pv.Laranja, Confirmar, 306, 46, 19);
            UIUtil.Ancorar((RectTransform)ok.transform, new Vector2(0, 0), new Vector2(174, 16), new Vector2(306, 46));
            okTexto = ok.GetComponentInChildren<Text>();

            // 08/12/2026 (pente fino de design): o véu de "carregando" tinha cantos retos por cima dos cantos redondos da prévia
            // (raio 20) — agora arredondado como a máscara, no mesmo lugar dela; texto com maiúscula e "..." como os outros avisos
            carregando = Pv.Arredondado(raiz, "carregando", new Color(Pv.Papel.r, Pv.Papel.g, Pv.Papel.b, 0.55f), 20f).rectTransform;
            UIUtil.Ancorar(carregando, new Vector2(0.5f, 0.5f), new Vector2(-262, -8), new Vector2(484, 604));
            var ctx = Pv.Texto(carregando, "t", "Carregando...", 22, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(ctx.rectTransform);
            carregando.gameObject.SetActive(false);

            raiz.gameObject.SetActive(false);
        }

        Text okTexto;
        RectTransform areaGrade;
        GridLayoutGroup layoutGrade;
        /// <summary>08/12/2026 (pente fino de design): largura das 5 abas dividindo os 460 do painel, com vão de 6.</summary>
        const float LARG_ABA = (460f - 4f * 6f) / 5f, PASSO_ABA = LARG_ABA + 6f;

        /// <summary>
        /// 08/12/2026 (pente fino de design): as abas visíveis ficam juntas a partir da esquerda, na ordem de sempre. Na barbearia
        /// (só Cabelo e Rosto) elas ficavam soltas no meio da fileira, nas vagas 3 e 4, com o espaço de Corpo e Pele vazio.
        /// </summary>
        void ArrumarAbas()
        {
            int k = 0;
            for (var a = Aba.Corpo; a <= Aba.Roupas; a++)
            {
                if (!botoesAba.TryGetValue(a, out var b) || !b.gameObject.activeSelf) continue;
                var r = (RectTransform)b.transform;
                r.anchoredPosition = new Vector2(20f + k * PASSO_ABA, r.anchoredPosition.y);
                k++;
            }
        }
        public string RoupaCimaLocal => roupaLocalCimaId;
        public string RoupaBaixoLocal => roupaLocalBaixoId;

        public void Mostrar(bool v, string nome = "", bool barbearia = false)
        {
            if (raiz == null) return;
            modoBarbearia = barbearia;
            modoEtapa = false;
            if (barbearia) LimparRoupasLocais();
            raiz.gameObject.SetActive(v);
            camPreview.enabled = v;
            camPreview.cullingMask = barbearia ? ~(1 << Tri.CamadaPipa) : 1 << Tri.CamadaJogador;
            camPreview.nearClipPlane = 0.05f;   // a barbearia ajusta o corte perto a cada quadro (LateUpdate)
            camPreview.clearFlags = barbearia ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            // 03/11/2026: luz de estúdio e sem volumes da cena na prévia do espelho/guarda-roupa/criação (a barbearia segue a loja)
            estudioAtivo = v && (!barbearia || estudioNaBarbearia);
            if (dadosPreview != null) dadosPreview.volumeLayerMask = estudioAtivo && previaSemVolumes ? (LayerMask)0 : volumesAntes;
            if (botaoVoltar != null) botaoVoltar.gameObject.SetActive(v && barbearia);
            aoEtapaCancelada = null;
            // acabamento de tecido do jogador suspenso enquanto o avatar muda ao vivo
            TingirRoupas.CriacaoAberta = v;
            // 05/11/2026 (agente T, RAM): fechada, a prévia 720x900 MSAA 4x (~23–32 MB) é solta; a câmera recria no próximo desenho
            if (!v) { cts?.Cancel(); LimparPreviewRoupasLocais(); SoltarRt(); PipaVerse.AvatarProprio.CatalogoAvatar.SoltarNaoUsadas(); return; }
            GarantirRt();
            catalogoNaCima = catalogoNaBaixo = false;
            abaPublicoEscolhida = null;   // 31/10/2026: a aba Masculino/Feminino volta a seguir o corpo do avatar
            if (!barbearia) SincronizarVagasDeFora();
            nomeCampo.gameObject.SetActive(!barbearia);
            titulo.text = barbearia ? "Barbearia da Quebrada" : "Crie seu personagem";
            okTexto.text = barbearia ? "Salvar e voltar para a rua" : "Confirmar e entrar em Reelo City";
            textoAleatorio.text = barbearia ? "Sair" : "Aleatório";
            nomeCampo.text = nome ?? "";
            botoesAba[Aba.Corpo].gameObject.SetActive(!barbearia);
            botoesAba[Aba.Pele].gameObject.SetActive(!barbearia);
            botoesAba[Aba.Roupas].gameObject.SetActive(!barbearia);
            ArrumarAbas();   // 08/12/2026 (pente fino de design): na barbearia, Cabelo e Rosto a partir da esquerda
            giro = 0f;
            MudarAba(barbearia ? Aba.Cabelo : Aba.Corpo);
        }

        void MudarAba(Aba a)
        {
            aba = a;
            VoltarAoTopo();
            foreach (var kv in botoesAba)
                if (kv.Value.targetGraphic is Image face) face.color = kv.Key == a ? Pv.Amarelo : Color.white;   // amarelo = aba ativa
            var subs = SubAbas(a);
            if (!ultimaSub.TryGetValue(a, out sub) || !subs.Any(x => x.id == sub)) sub = subs.Count > 0 ? subs[0].id : "";
            if (a == Aba.Roupas) categoriaRoupa = sub;
            MontarSubAbas(subs);
            zoomAlvo = a == Aba.Cabelo || a == Aba.Rosto ? 1f : 0f;
            Preencher();
        }

        readonly Dictionary<string, Button> botoesSub = new Dictionary<string, Button>();

        /// <summary>
        /// Sub-abas em até 2 fileiras de 6; com poucas, ficam mais largas. A grade começa logo abaixo.
        /// 31/10/2026: na aba Roupas, a 1ª fileira é Masculino | Feminino, e as categorias (até 15) vão em fileiras de no máximo 6.
        /// </summary>
        void MontarSubAbas(List<(string id, string nome)> subs)
        {
            for (int i = chipsRoupa.childCount - 1; i >= 0; i--) Destroy(chipsRoupa.GetChild(i).gameObject);
            botoesSub.Clear(); botoesPublico.Clear();
            const float largura = 460f, espaco = 6f, altura = 30f;
            int linha0 = 0;
            if (aba == Aba.Roupas)
            {
                linha0 = 1;
                float wp = (largura - espaco) / 2f;
                foreach (var (masc, nome) in new[] { (true, "Masculino"), (false, "Feminino") })
                {
                    var b = Pv.Botao(chipsRoupa, "publico_" + nome, nome, Color.white, () => MudarPublico(masc), wp, altura, 15);
                    if (masc == AbaMasculina && b.targetGraphic is Image fp) fp.color = Pv.Amarelo;   // amarelo = aba ativa, como as abas principais
                    UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(masc ? 0f : wp + espaco, 0f), new Vector2(wp, altura));
                    botoesPublico[masc] = b;
                }
            }
            int porLinha = subs.Count <= 4 ? Mathf.Max(1, subs.Count) : (subs.Count + 1) / 2;
            if (aba == Aba.Roupas && porLinha > 6) { int nl = (subs.Count + 5) / 6; porLinha = (subs.Count + nl - 1) / nl; }
            int linhas = subs.Count == 0 ? 0 : (subs.Count + porLinha - 1) / porLinha;
            float w = Mathf.Min(150f, (largura - espaco * (porLinha - 1)) / porLinha);
            for (int i = 0; i < subs.Count; i++)
            {
                var (id, nome) = subs[i];
                // sempre criado em creme (texto escuro); a escolhida só troca o fundo para amarelo, como as abas principais
                var b = Pv.Botao(chipsRoupa, "sub_" + id, nome, Pv.Creme, () => MudarSub(id), w, altura, 13);
                if (id == sub && b.targetGraphic is Image fc) fc.color = Pv.Amarelo;
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2((i % porLinha) * (w + espaco), -(linha0 + i / porLinha) * (altura + espaco)), new Vector2(w, altura));
                botoesSub[id] = b;
            }
            float topo = 146f + (linha0 + linhas) * (altura + espaco) + 4f;
            if (areaGrade != null) { areaGrade.anchoredPosition = new Vector2(20, -topo); areaGrade.sizeDelta = new Vector2(460, 536f - topo); }
        }

        /// <summary>31/10/2026: troca a aba Masculino/Feminino das roupas (as categorias sem peça na aba somem).</summary>
        void MudarPublico(bool masculina)
        {
            abaPublicoEscolhida = masculina;
            MudarAba(Aba.Roupas);
        }

        void VoltarAoTopo()
        {
            if (areaGrade == null || grade == null) return;
            areaGrade.GetComponent<ScrollRect>().StopMovement();
            grade.anchoredPosition = Vector2.zero;
        }

        void MudarSub(string id)
        {
            VoltarAoTopo();
            sub = id; ultimaSub[aba] = id;
            if (aba == Aba.Roupas) categoriaRoupa = id;
            foreach (var kv in botoesSub) if (kv.Value.targetGraphic is Image face) face.color = kv.Key == id ? Pv.Amarelo : Pv.Creme;
            Preencher();
        }

        // ------------------------------------------------------------ opções
        void Limpar()
        {
            for (int i = grade.childCount - 1; i >= 0; i--) Destroy(grade.GetChild(i).gameObject);
        }

        void Preencher()
        {
            cts?.Cancel();
            cts = new CancellationTokenSource();
            Limpar();
            PreencherAsync(aba, cts.Token).Forget();
        }

        void AoCarregarAvatar(bool ok)
        {
            if (!Aberto) return;
            if (ok)
            {
                ReaplicarRoupasLocais();
                if (!modoBarbearia) SincronizarVagasDeFora();
                Preencher();
            }
            else statusTexto.text = "Não foi possível montar o avatar.";
        }

        async UniTaskVoid PreencherAsync(Aba a, CancellationToken tk)
        {
            await UniTask.Yield();
            if (tk.IsCancellationRequested || !Aberto || a != aba) return;
            var m = avatar != null ? avatar.Montado : null;
            if (m == null && (a != Aba.Roupas || roupasLocais.Length == 0))
            {
                statusTexto.text = "Preparando o avatar...";   // 08/12/2026 (pente fino): "..." como as telas de carregamento
                return;
            }
            var cat = CatalogoAvatar.Instancia;
            statusTexto.text = avisoPendente ?? "";   // 03/11/2026: aviso do Aleatório sobrevive ao preenchimento
            avisoPendente = null;
            try
            {
                ModoGrade(TracosDaSub.ContainsKey(sub) ? 1 : 0);
                if (TracosDaSub.TryGetValue(sub, out var tracos))
                {
                    foreach (var id in tracos) if (cat.atributos.Any(x => x.id == id)) LinhaTraco(m, id);
                    if (tracos.Length * 58 + 12 > areaGrade.rect.height)
                        statusTexto.text = "Role para ver todas as medidas.";
                }
                else switch (sub)
                {
                    case "tipo":
                        genero = m.genero; corpo = m.tamanho;
                        foreach (var (g, nome) in new[] { ("Male", "Menino"), ("Female", "Menina"), ("Androgynous", "Neutro") })
                            CelulaTexto(nome, genero == g, () => { genero = g; Aplicar(() => m.DefinirCorpo(genero, corpo), Preencher); });
                        foreach (var (t, nome) in new[] { ("Skinny", "Magro"), ("Medium", "Médio"), ("Heavy", "Forte") })
                            CelulaTexto(nome, corpo == t, () => { corpo = t; Aplicar(() => m.DefinirCorpo(genero, corpo), Preencher); });
                        break;
                    case "tom":
                        if (Cores("Skin") == 0) statusTexto.text = "Nenhum tom de pele no catálogo.";
                        break;
                    case "cabelo":
                        foreach (var h in cat.Lista(TipoPeca.Cabelo, "Hair").OrderBy(x => x.nome))
                        {
                            var id = h.id;
                            CelulaIcone(h, h.nome, m.Vestida(id), () => Aplicar(() => m.Vestir(id), Preencher));
                        }
                        break;
                    case "cor_cabelo": Cores("Hair"); break;
                    case "barba":
                        CelulaTexto("Sem barba", !cat.Lista(TipoPeca.Barba).Any(b => m.Vestida(b.id)), () => Aplicar(() => m.TirarTipo(TipoPeca.Barba), Preencher));
                        foreach (var bb in cat.Lista(TipoPeca.Barba))
                        {
                            var id = bb.id;
                            CelulaIcone(bb, bb.nome, m.Vestida(id), () => Aplicar(() => m.Vestir(id), Preencher));
                        }
                        break;
                    case "cor_barba": Cores("FacialHair"); break;
                    case "cor_olhos": Cores("Eyes"); break;
                    case "cor_sobr": Cores("Eyebrow"); break;
                    default:   // roupas: sub = categoria
                        int total = 0;
                        // 14/10: as 24 roupas próprias antigas (coleções de exemplo do Genies, RoupaGeniesDef) não encaixam no esqueleto
                        // do catálogo próprio (ficam em pose T, sem textura): fora da criação até serem convertidas em peças do catálogo
                        // 03/11/2026 (Eduardo: o jogador não sabe que clicar na peça vestida tira ela): acessório opcional começa
                        // com a célula "Nenhum", marcada quando nada da categoria está vestido; o clique tira tudo da categoria
                        if (m != null && CategoriasOpcionais.Contains(categoriaRoupa))
                        {
                            var catNenhum = categoriaRoupa;
                            CelulaNenhum(NadaVestido(m, cat, catNenhum),() => Aplicar(() =>
                            {
                                if (m.pecas.RemoveAll(p => DaCategoria(cat, p, catNenhum)) > 0) m.Remontar();
                            }, Preencher));
                        }
                        if (m != null)
                            foreach (var w in PecasDaGrade(cat, categoriaRoupa))   // 31/10/2026: aba Masculino/Feminino
                            {
                                var id = w.id;
                                CelulaIcone(w, w.nome, m.Vestida(id), () => Aplicar(() =>
                                {
                                    LimparRoupaLocalDaCategoria(categoriaRoupa);
                                    MarcarVagaDoCatalogo(categoriaRoupa);
                                    if (m.Vestida(id)) m.Tirar(id); else m.Vestir(id);
                                    SincronizarVagasDeFora();
                                }, Preencher), !Autorizada(w));
                                total++;
                            }
                        if (EmPrevia() != null) statusTexto.text = "Só prévia. Troque a peça da loja antes de salvar.";
                        else if (total == 0) statusTexto.text = "Nenhuma peça nesta categoria.";
                        break;
                }
            }
            catch (Exception e)
            {
                statusTexto.text = "Não deu para mostrar as opções.";   // 08/12/2026 (pente fino): maiúscula e ponto, como os outros avisos desta linha
                Debug.LogWarning("AvatarProprio: opções " + a + ": " + e);
            }
        }

        // nomes dos traços em português (AvatarFeatureStat do Genies)
        static readonly Dictionary<string, string> NomesTracos = new Dictionary<string, string>
        {
            ["Body_NeckThickness"] = "Pescoço", ["Body_ShoulderBroadness"] = "Ombros", ["Body_ChestBustline"] = "Peito",
            ["Body_ArmsThickness"] = "Braços", ["Body_WaistThickness"] = "Cintura", ["Body_BellyFullness"] = "Barriga",
            ["Body_HipsThickness"] = "Quadril", ["Body_LegsThickness"] = "Pernas", ["Body_HipSize"] = "Bumbum",
            ["EyeBrows_Thickness"] = "Sobrancelha grossa", ["EyeBrows_Length"] = "Sobrancelha comprida", ["EyeBrows_VerticalPosition"] = "Sobrancelha alta",
            ["EyeBrows_Spacing"] = "Sobrancelhas afastadas", ["Eyes_Size"] = "Olhos grandes", ["Eyes_VerticalPosition"] = "Olhos altos",
            ["Eyes_Spacing"] = "Olhos afastados", ["Eyes_Rotation"] = "Olhos puxados", ["Jaw_Width"] = "Queixo largo", ["Jaw_Length"] = "Queixo comprido",
            ["Lips_Width"] = "Boca larga", ["Lips_Fullness"] = "Lábios cheios", ["Lips_VerticalPosition"] = "Boca alta",
            ["Nose_Width"] = "Nariz largo", ["Nose_Length"] = "Nariz comprido", ["Nose_VerticalPosition"] = "Nariz alto",
            ["Nose_Tilt"] = "Nariz empinado", ["Nose_Projection"] = "Nariz saliente",
        };

        /// <summary>Ícone das roupas próprias antigas (gerado no editor em Resources/AvatarProprio/IconesLocais/&lt;id&gt;).</summary>
        static Sprite IconeLocal(RoupaGeniesDef r)
        {
            var t = r != null ? Resources.Load<Texture2D>("AvatarProprio/IconesLocais/" + r.id) : null;
            if (t == null) return null;
            if (!sprites.TryGetValue(t, out var sp) || sp == null) sprites[t] = sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
            return sp;
        }


        /// <summary>0 = células 80×80 (cores, peças); 1 = linhas inteiras (controles deslizantes).</summary>
        void ModoGrade(int modo)
        {
            if (layoutGrade == null) return;
            layoutGrade.cellSize = modo == 1 ? new Vector2(440, 50) : new Vector2(80, 80);
            layoutGrade.spacing = modo == 1 ? new Vector2(0, 8) : new Vector2(10, 10);
        }

        /// <summary>Um traço numa linha: nome, "−", controle deslizante de −1 a +1 e "+". Muda o corpo ao vivo enquanto arrasta.</summary>
        void LinhaTraco(AvatarMontado m, string id)
        {
            var nome = NomesTracos.TryGetValue(id, out var n) ? n : id;
            m.atributos.TryGetValue(id, out var v);
            var linha = new GameObject("traco_" + id, typeof(RectTransform), typeof(Image));
            linha.transform.SetParent(grade, false);
            var fundo = linha.GetComponent<Image>(); fundo.sprite = Pv.Redondo(); fundo.type = Image.Type.Sliced; fundo.pixelsPerUnitMultiplier = 48f / 16f; fundo.color = Color.white;
            var sombra = linha.AddComponent<Shadow>(); sombra.effectColor = Pv.Sombra; sombra.effectDistance = new Vector2(0, -3);
            var rotulo = Pv.Texto(linha.transform, "nome", nome, 15, Pv.Tinta, TextAnchor.MiddleLeft, true);
            UIUtil.Ancorar(rotulo.rectTransform, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(150, 40));
            var menos = Pv.Texto(linha.transform, "menos", "−", 18, Pv.Mudo, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(menos.rectTransform, new Vector2(0, 0.5f), new Vector2(166, 0), new Vector2(20, 40));
            var mais = Pv.Texto(linha.transform, "mais", "+", 18, Pv.Mudo, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(mais.rectTransform, new Vector2(0, 0.5f), new Vector2(408, 0), new Vector2(20, 40));
            // controle deslizante no visual Pipaverso: trilho creme, preenchimento amarelo a partir do meio, botão branco
            var sgo = new GameObject("deslizante", typeof(RectTransform));
            sgo.transform.SetParent(linha.transform, false);
            UIUtil.Ancorar((RectTransform)sgo.transform, new Vector2(0, 0.5f), new Vector2(190, 0), new Vector2(214, 24));   // altura = largura do botão (redondo)
            var trilho = Pv.Arredondado(sgo.transform, "trilho", Pv.Creme, 7f);
            UIUtil.Ancorar(trilho.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(214, 12));
            var meio = UIUtil.Imagem(sgo.transform, "meio", null, Pv.Mudo);
            UIUtil.Ancorar(meio.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2, 16));
            var areaPegador = UIUtil.Vazio(sgo.transform, "area");
            UIUtil.Esticar(areaPegador); areaPegador.offsetMin = new Vector2(11, 0); areaPegador.offsetMax = new Vector2(-11, 0);
            // o Slider estica a altura do "handleRect": o círculo fica num filho de tamanho fixo (24×24), sempre redondo
            var alca = UIUtil.Vazio(areaPegador, "alca"); alca.sizeDelta = new Vector2(24, 0);
            var pegador = UIUtil.Imagem(alca, "pegador", UIUtil.Circulo(), Color.white);
            UIUtil.Ancorar(pegador.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
            var sombraP = pegador.gameObject.AddComponent<Shadow>(); sombraP.effectColor = Pv.Sombra; sombraP.effectDistance = new Vector2(0, -2);
            var borda = pegador.gameObject.AddComponent<Outline>(); borda.effectColor = Pv.Amarelo; borda.effectDistance = new Vector2(2, -2);
            var sl = sgo.AddComponent<Slider>();
            sl.targetGraphic = pegador; sl.handleRect = alca; sl.direction = Slider.Direction.LeftToRight;
            sl.minValue = -1f; sl.maxValue = 1f; sl.SetValueWithoutNotify(Mathf.Clamp(v, -1f, 1f));
            sl.onValueChanged.AddListener(x =>
            {
                if (Mathf.Abs(x) < 0.06f) x = 0f;   // encaixa no normal
                ultimaMudancaTraco = Time.unscaledTime;   // T5 (12/12/2026): enquanto o traço muda, a câmera da prévia não se reenquadra
                Aplicar(() => m.DefinirAtributo(id, x));
            });
            // 16/10/2026 (Eduardo: "nenhum desses controles dá pra mexer e eles não estão modificando nada"): as imagens do
            // controle saem do UIUtil.Imagem com raycastTarget desligado, então o clique caía no fundo da linha e o Slider nunca
            // recebia o mouse. Área de toque transparente atrás do trilho (um pouco mais alta que ele) + pegador clicável.
            var toque = UIUtil.Imagem(sgo.transform, "toque", null, new Color(1f, 1f, 1f, 0f));
            toque.raycastTarget = true;
            toque.transform.SetAsFirstSibling();
            UIUtil.Esticar(toque.rectTransform); toque.rectTransform.offsetMin = new Vector2(0, -10); toque.rectTransform.offsetMax = new Vector2(0, 10);
            pegador.raycastTarget = true;
            // "−" e "+" também mexem (um quarto do caminho por clique)
            foreach (var (txt, passo) in new[] { (menos, -0.25f), (mais, 0.25f) })
            {
                txt.raycastTarget = true;
                txt.gameObject.AddComponent<Button>().onClick.AddListener(() => sl.value = Mathf.Clamp(Mathf.Round((sl.value + passo) * 4f) / 4f, -1f, 1f));
            }
        }

        static readonly Dictionary<Texture2D, Sprite> sprites = new Dictionary<Texture2D, Sprite>();
        static Sprite Icone(EntradaCatalogo e)
        {
            var t = e?.icone;
            if (t == null) return null;
            if (!sprites.TryGetValue(t, out var sp) || sp == null)
                sprites[t] = sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
            return sp;
        }

        static bool CategoriaLocal(RoupaGeniesDef roupa, string categoria) =>
            roupa != null && !string.IsNullOrEmpty(roupa.id) &&
            roupa.id.StartsWith("roupa_" + categoria.ToLowerInvariant() + "_", StringComparison.OrdinalIgnoreCase);

        static bool EhCabelo(EntradaCatalogo asset)
        {
            if (asset == null || string.IsNullOrWhiteSpace(asset.nome)) return false;
            var palavras = asset.nome.Split(new[] { ' ', '-', '_', '/', '\\', '.', '(', ')' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var palavra in palavras)
                foreach (var termo in TermosNaoCabelo)
                    if (string.Equals(palavra, termo, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        RoupaGeniesDef RoupaLocal(string id) =>
            string.IsNullOrEmpty(id) ? null : Array.Find(roupasLocais, r => r != null && r.id == id);

        GameObject VestirRoupaLocal(RoupaGeniesDef roupa)
        {
            var obj = RoupasGenies.Vestir(avatar.Raiz, roupa.modelo, Tri.CamadaJogador);
            if (obj == null) statusTexto.text = $"Não foi possível vestir {roupa.nome} neste avatar.";
            return obj;
        }

        void EquiparRoupaLocal(RoupaGeniesDef roupa)
        {
            if (avatar == null || !avatar.Pronto)
            {
                statusTexto.text = "Aguarde o avatar terminar de carregar para vestir esta peça.";
                return;
            }
            if (roupa.parte == "inteira")
            {
                if (roupaLocalCimaId == roupa.id)
                {
                    LimparRoupasLocais();
                    Preencher();
                    return;
                }
                LimparRoupasLocais();
                roupaLocalCimaObj = VestirRoupaLocal(roupa);
                if (roupaLocalCimaObj != null) roupaLocalCimaId = roupa.id;
            }
            else if (roupa.parte == "cima")
            {
                if (roupaLocalCimaId == roupa.id)
                {
                    LimparRoupaLocalCima();
                    Preencher();
                    return;
                }
                if (RoupaLocal(roupaLocalCimaId)?.parte == "inteira") LimparRoupasLocais();
                else LimparRoupaLocalCima();
                roupaLocalCimaObj = VestirRoupaLocal(roupa);
                if (roupaLocalCimaObj != null) roupaLocalCimaId = roupa.id;
            }
            else
            {
                if (roupaLocalBaixoId == roupa.id)
                {
                    LimparRoupaLocalBaixo();
                    Preencher();
                    return;
                }
                if (RoupaLocal(roupaLocalCimaId)?.parte == "inteira") LimparRoupasLocais();
                else LimparRoupaLocalBaixo();
                roupaLocalBaixoObj = VestirRoupaLocal(roupa);
                if (roupaLocalBaixoObj != null) roupaLocalBaixoId = roupa.id;
            }
            Preencher();
        }

        void ReaplicarRoupasLocais()
        {
            if (avatar == null || !avatar.Pronto) return;
            var cima = RoupaLocal(roupaLocalCimaId);
            var baixo = RoupaLocal(roupaLocalBaixoId);
            LimparPreviewRoupasLocais();
            if (cima != null) roupaLocalCimaObj = VestirRoupaLocal(cima);
            if (baixo != null) roupaLocalBaixoObj = VestirRoupaLocal(baixo);
        }

        void LimparRoupaLocalCima()
        {
            if (roupaLocalCimaObj != null) Destroy(roupaLocalCimaObj);
            roupaLocalCimaObj = null;
            roupaLocalCimaId = "";
        }

        void LimparRoupaLocalBaixo()
        {
            if (roupaLocalBaixoObj != null) Destroy(roupaLocalBaixoObj);
            roupaLocalBaixoObj = null;
            roupaLocalBaixoId = "";
        }

        void LimparPreviewRoupasLocais()
        {
            if (roupaLocalCimaObj != null) Destroy(roupaLocalCimaObj);
            if (roupaLocalBaixoObj != null) Destroy(roupaLocalBaixoObj);
            roupaLocalCimaObj = roupaLocalBaixoObj = null;
        }

        void LimparRoupasLocais()
        {
            LimparPreviewRoupasLocais();
            roupaLocalCimaId = roupaLocalBaixoId = "";
        }

        /// <summary>O jogador escolheu peça do catálogo nesta categoria: a roupa da loja da mesma vaga sai (vestido: as duas).</summary>
        void MarcarVagaDoCatalogo(string categoria)
        {
            var v = AvatarMontado.Vaga(categoria);
            if (v == "cima" || v == "inteira") catalogoNaCima = true;
            if (v == "baixo" || v == "inteira") catalogoNaBaixo = true;
            // o jogo tira a roupa da loja dessa vaga do equipado (e a desveste): ao confirmar, vale o que o jogador escolheu
            if (v == "cima" || v == "baixo" || v == "inteira") aoCatalogoNaVaga?.Invoke(v != "baixo", v != "cima");
        }

        /// <summary>
        /// 20/10/2026 (T4): uma peça por vaga também na criação. A roupa da loja que o avatar já vestia sai da vaga em que o
        /// jogador escolheu peça do catálogo (senão a peça nova ficava escondida debaixo dela, "não trocava"); a que fica
        /// continua escondendo a peça do catálogo da vaga dela e recortando o corpo base (AvatarMontado.VagasDeFora).
        /// </summary>
        void SincronizarVagasDeFora()
        {
            var m = avatar != null ? avatar.Montado : null;
            if (m == null || avatar.Raiz == null) return;
            GameObject cima = null, baixo = null; bool inteira = false;
            foreach (Transform t in avatar.Raiz)
            {
                if (!t.name.StartsWith("roupa_genies_")) continue;
                var d = Array.Find(roupasLocais, r => r != null && r.modelo != null && t.name == "roupa_genies_" + r.modelo.name);
                if (d == null) continue;   // mochila
                bool deCima = d.parte != "baixo";
                bool sai = deCima ? catalogoNaCima || (d.parte == "inteira" && catalogoNaBaixo) : catalogoNaBaixo;
                if (sai) { t.gameObject.SetActive(false); continue; }
                if (!t.gameObject.activeSelf) continue;
                if (deCima) { cima = t.gameObject; inteira = d.parte == "inteira"; } else baixo = t.gameObject;
            }
            m.VagasDeFora(cima, baixo, inteira);
        }

        void LimparRoupaLocalDaCategoria(string categoria)
        {
            if (categoria == "Dress")
            {
                LimparRoupasLocais();
                return;
            }
            if (RoupaLocal(roupaLocalCimaId)?.parte == "inteira")
            {
                if (categoria is "Shirt" or "Hoodie" or "Jacket" or "Pants" or "Shorts" or "Skirt")
                    LimparRoupasLocais();
                return;
            }
            if (categoria is "Shirt" or "Hoodie" or "Jacket")
                LimparRoupaLocalCima();
            else if (categoria is "Pants" or "Shorts" or "Skirt")
                LimparRoupaLocalBaixo();
        }

        /// <summary>Células da paleta padrão de um tipo (Skin, Hair, FacialHair, EyeBrows, Eyes) do catálogo local.</summary>
        int Cores(string tipo)
        {
            var pal = CatalogoAvatar.Instancia.Paleta(tipo);
            var m = avatar != null ? avatar.Montado : null;
            if (pal == null || m == null) return 0;
            foreach (var op in pal.opcoes)
            {
                var o = op;
                CelulaCor(o.amostra, () => Aplicar(() => AplicarCor(m, o)));
            }
            return pal.opcoes.Count;
        }

        static void AplicarCor(AvatarMontado m, OpcaoCor o)
        {
            for (int i = 0; i < o.chaves.Count && i < o.cores.Count; i++) m.cores[o.chaves[i]] = o.cores[i];
            m.AplicarCores();
        }

        Button Celula(bool marcado)
        {
            var go = new GameObject("op", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(grade, false);
            var img = go.GetComponent<Image>();
            img.sprite = Pv.Redondo(); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 48f / 16f;
            img.color = marcado ? Pv.Amarelo : Color.white;
            var sombra = go.AddComponent<Shadow>(); sombra.effectColor = Pv.Sombra; sombra.effectDistance = new Vector2(0, -4);
            return go.GetComponent<Button>();
        }

        void CelulaTexto(string texto, bool marcado, Action clique)
        {
            var b = Celula(marcado);
            var t = Pv.Texto(b.transform, "t", texto, 15, Pv.Tinta, TextAnchor.MiddleCenter);
            UIUtil.Esticar(t.rectTransform, 4);
            b.onClick.AddListener(() => clique());
        }

        void CelulaIcone(EntradaCatalogo entrada, string nome, bool marcado, Action clique, bool previa = false)
        {
            var b = Celula(marcado);
            var icone = Icone(entrada);
            if (!string.IsNullOrEmpty(entrada.miniaturaAndroid))
            {
                var img = new GameObject("miniatura", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                img.transform.SetParent(b.transform, false);
                UIUtil.Esticar(img.rectTransform,6);
                MiniaturaRoupa.Ligar(img,entrada.miniaturaAndroid);
            }
            else if (icone != null)
            {
                var im = UIUtil.Imagem(b.transform, "icone", icone, Color.white);
                im.preserveAspect = true;
                UIUtil.Esticar(im.rectTransform, 6);
            }
            else if (!string.IsNullOrEmpty(nome))
            {
                var t = Pv.Texto(b.transform, "t", nome, 12, Pv.Tinta, TextAnchor.MiddleCenter);
                UIUtil.Esticar(t.rectTransform, 4);
                Pv.Caber(t);   // 08/12/2026 (pente fino de design): nome longo de peça sem ícone fica dentro da célula 80×80 (não vaza para a vizinha)
            }
            if (previa)
            {
                var faixa = UIUtil.Imagem(b.transform, "loja", null, Pv.Roxo);
                UIUtil.Ancorar(faixa.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 3), new Vector2(70, 18));
                var t = Pv.Texto(faixa.transform, "t", "Prévia", 12, Color.white, TextAnchor.MiddleCenter, true);
                UIUtil.Esticar(t.rectTransform);
            }
            b.onClick.AddListener(() => clique());
        }

        /// <summary>Peça da ficha é roupa da categoria (inclusive as que só a loja vende).</summary>
        static bool DaCategoria(CatalogoAvatar cat, string id, string categoria)
        {
            var e = cat.Entrada(id);
            return e != null && e.tipo == TipoPeca.Roupa && e.categoria == categoria;
        }

        /// <summary>Nada da categoria está vestido (a célula "Nenhum" fica marcada).</summary>
        static bool NadaVestido(AvatarMontado m, CatalogoAvatar cat, string categoria) => !m.pecas.Any(p => DaCategoria(cat, p, categoria));

        /// <summary>03/11/2026: célula "Nenhum" dos acessórios — círculo cortado (desenhado aqui) e a palavra embaixo.</summary>
        void CelulaNenhum(bool marcado, Action clique)
        {
            var b = Celula(marcado);
            var im = UIUtil.Imagem(b.transform, "icone_nenhum", IconeNenhum(), Pv.Tinta);
            im.preserveAspect = true; im.raycastTarget = false;
            var r = im.rectTransform;
            r.anchorMin = new Vector2(0.2f, 0.3f); r.anchorMax = new Vector2(0.8f, 0.9f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            var t = Pv.Texto(b.transform, "t", "Nenhum", 12, Pv.Tinta, TextAnchor.MiddleCenter);
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0.3f);
            rt.offsetMin = new Vector2(2f, 2f); rt.offsetMax = new Vector2(-2f, 0f);
            b.onClick.AddListener(() => clique());
        }

        static Sprite iconeNenhum;
        /// <summary>Sinal de "nenhum" (aro com a barra na diagonal), branco com borda suave — a cor vem da Image.</summary>
        static Sprite IconeNenhum()
        {
            if (iconeNenhum != null) return iconeNenhum;
            const int N = 128;
            const float raio = N * 0.44f, espessura = N * 0.085f;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            var c = new Vector2(N * 0.5f, N * 0.5f);
            var diag = new Vector2(1f, -1f).normalized;   // barra de cima-esquerda para baixo-direita
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float aro = Mathf.Abs(p.magnitude - raio) - espessura * 0.5f;
                    float ao = Vector2.Dot(p, diag);
                    float barra = Mathf.Max(Mathf.Abs(p.x * diag.y - p.y * diag.x) - espessura * 0.5f, Mathf.Abs(ao) - raio);
                    float d = Mathf.Min(aro, barra);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d / 1.2f) * 255f));
                }
            tex.SetPixels32(px); tex.Apply(true, true);
            iconeNenhum = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
            return iconeNenhum;
        }

        void CelulaCor(Color cor, Action clique)
        {
            var b = Celula(false);
            var im = UIUtil.Imagem(b.transform, "cor", UIUtil.Circulo(), cor);
            UIUtil.Ancorar(im.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
            b.onClick.AddListener(() => clique());
        }

        /// <summary>Roda uma mudança no avatar (tudo local: é na hora).</summary>
        static Sprite cantoSuave;

        /// <summary>
        /// Quatro cantos "por fora do arco" na cor da moldura (borda antisserrilhada, com mipmaps) sobre um retângulo de cantos
        /// retos: arredonda a prévia com a borda lisa como a da moldura (21/10/2026).
        /// </summary>
        static void CantosSuaves(Transform pai, Vector2 centro, Vector2 tam, float raio, Color cor)
        {
            if (cantoSuave == null)
            {
                const int N = 64;   // quarto de canto: o arco tem centro no canto (0,0) da textura e raio N
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f) * (x + 0.5f) + (y + 0.5f) * (y + 0.5f));
                        px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01((d - N) / 1.5f + 0.5f) * 255f));
                    }
                tex.SetPixels32(px); tex.Apply(true, true);
                cantoSuave = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sy = (i & 2) == 0 ? -1f : 1f;
                var img = new GameObject("canto_previa_" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(pai, false);
                img.sprite = cantoSuave; img.color = cor; img.raycastTarget = false;
                var r = img.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(raio, raio);
                r.anchoredPosition = centro + new Vector2(sx * (tam.x - raio) * 0.5f, sy * (tam.y - raio) * 0.5f);
                r.localScale = new Vector3(sx, sy, 1f);
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        int trocasAndroid;
#endif
        void Aplicar(Action acao, Action depois = null)
        {
            if (avatar == null || avatar.Montado == null) return;
            try { acao(); }
            catch (Exception e) { Debug.LogWarning("AvatarProprio: mudança falhou: " + e); statusTexto.text = "Não deu para aplicar."; }   // 08/12/2026 (pente fino): maiúscula e ponto
            depois?.Invoke();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (depois != null && ++trocasAndroid >= 4)
            {
                trocasAndroid = 0;
                CatalogoAvatar.SoltarNaoUsadas();
            }
#endif
        }

        /// <summary>
        /// Sorteia o personagem. 03/11/2026 (Eduardo: "não consegui botar no aleatório"): antes, com o avatar ainda montando, o
        /// botão não fazia nada e não dizia nada; um erro em qualquer passo (ex.: uma peça) cancelava o sorteio inteiro; e no
        /// espelho ele trocava também a roupa (e no guarda-roupa o corpo). Agora: aviso quando não dá, cada passo isolado, e o
        /// sorteio respeita a etapa aberta — espelho = corpo/pele/cabelo/olhos; guarda-roupa = roupas (na aba Masculino/Feminino
        /// atual); criação completa = tudo.
        /// </summary>
        void Aleatorio()
        {
            var m = avatar != null ? avatar.Montado : null;
            if (m == null) { statusTexto.text = "O avatar ainda está carregando — tente de novo em instantes."; return; }
            var cat = CatalogoAvatar.Instancia;
            if (cat == null) { statusTexto.text = "Catálogo do avatar indisponível."; return; }
            var r = new System.Random();
            T Um<T>(IList<T> l) => l != null && l.Count > 0 ? l[r.Next(l.Count)] : default;
            bool visual = !modoEtapa || etapaCompleta || !etapaRoupas, roupas = !modoEtapa || etapaCompleta || etapaRoupas;
            int falhas = 0;
            void Passo(string nome, Action a)
            {
                try { a(); }
                catch (Exception e) { falhas++; Debug.LogWarning($"AvatarProprio: aleatório ({nome}) falhou: " + e); }
            }
            if (visual)
            {
                Passo("corpo", () =>
                {
                    genero = new[] { "Male", "Female", "Androgynous" }[r.Next(3)];
                    corpo = new[] { "Skinny", "Medium", "Heavy" }[r.Next(3)];
                    m.DefinirCorpo(genero, corpo);
                });
                Passo("cores", () =>
                {
                    foreach (var tipo in new[] { "Skin", "Hair", "Eyes", "Eyebrow" })
                    {
                        var op = Um(cat.Paleta(tipo)?.opcoes);
                        if (op != null) for (int i = 0; i < op.chaves.Count && i < op.cores.Count; i++) m.cores[op.chaves[i]] = op.cores[i];
                    }
                });
                Passo("cabelo", () =>
                {
                    var cabelo = Um(cat.Lista(TipoPeca.Cabelo, "Hair").ToList());
                    if (cabelo != null) m.Vestir(cabelo.id);
                });
            }
            if (roupas)
            {
                // na criação completa a roupa segue o corpo sorteado (a aba Masculino/Feminino volta a seguir o corpo, e a grade
                // abre nela); no guarda-roupa, a aba aberta. 02/12/2026 (item 06): as peças vêm de PecasDaGrade — a mesma lista
                // que a grade mostra; nada que o jogador não ache ali.
                if (visual) abaPublicoEscolhida = null;
                foreach (var grupo in new[] { new[] { "Shirt", "Hoodie", "Jacket" }, new[] { "Pants", "Shorts", "Skirt" }, new[] { "Shoes" } })
                    Passo("roupa " + grupo[0], () =>
                    {
                        var comPeca = grupo.Where(k => PecasDaGrade(cat, k).Any(Autorizada)).ToList();
                        var c = Um(comPeca);
                        if (c == null) return;
                        var w = Um(PecasDaGrade(cat, c).Where(Autorizada).ToList());
                        if (w == null) return;
                        LimparRoupaLocalDaCategoria(c);
                        MarcarVagaDoCatalogo(c);
                        m.Vestir(w.id);
                    });
                Passo("vagas", SincronizarVagasDeFora);
            }
            Passo("cores finais", m.AplicarCores);
            avisoPendente = falhas == 0 ? "Sorteado! Clique de novo para outro." : "Parte do sorteio não deu certo (veja o console).";
            statusTexto.text = avisoPendente;
            // 02/12/2026 (item 06): refaz também as sub-abas — antes só a grade era refeita e o botão Masculino/Feminino e as
            // categorias ficavam os de ANTES do sorteio (vídeo: "Masculino" amarelo com a grade já mostrando as peças femininas)
            MudarAba(aba);
        }

        // 15/10/2026 — Prólogo (Bíblia Mestra): a criação acontece por fragmentos de memória. O espelho define corpo, pele,
        // cabelo e rosto; o guarda-roupa define as roupas. Cada fragmento abre só as abas dele, sem campo de nome.
        bool modoEtapa;
        /// <summary>10/11/2026 (teste do guarda-roupa): o fragmento espelho/guarda-roupa está aberto.</summary>
        public bool EtapaAberta => modoEtapa;
        /// <summary>10/11/2026 (teste do guarda-roupa): o fragmento aberto é o de roupas (guarda-roupa), não o de aparência (espelho).</summary>
        public bool EtapaDeRoupas => modoEtapa && etapaRoupas;
        /// <summary>18/11/2026 (T10, teste do guarda-roupa): a etapa aberta é o menu único da primeira vez (físico + roupas).</summary>
        public bool EtapaCompleta => modoEtapa && etapaCompleta;
        /// <summary>10/11/2026 (teste do guarda-roupa): a aba mostrada agora.</summary>
        public string AbaAtual => aba.ToString();
        /// <summary>10/11/2026 (teste do guarda-roupa): o mesmo que o botão Voltar (Esc).</summary>
        public void TesteVoltar() => Voltar();
        /// <summary>10/11/2026 (teste do guarda-roupa): o mesmo que o botão de confirmar.</summary>
        public void TesteConfirmar() => Confirmar();
        Action aoEtapaPronta;
        Vector2? posRoupas;

        /// <summary>
        /// Abre a criação só com as abas de um fragmento; o botão principal fecha e chama <paramref name="aoPronto"/>.
        /// 03/11/2026: com <paramref name="aoCancelar"/>, aparece "Voltar (Esc)": fecha sem confirmar e chama aoCancelar (quem abriu
        /// desfaz o que mudou). Usado no Prólogo (espelho/guarda-roupa reabrem até sair do quarto) e no quarto da casa.
        /// </summary>
        /// 18/11/2026 (T10, Eduardo: "tem que abrir tudo em um só menu"): com <paramref name="completa"/> é o menu único da primeira
        /// vez — Corpo, Pele, Cabelo, Rosto e Roupas juntos, sem pergunta antes; depois o guarda-roupa abre só as Roupas.
        public void MostrarEtapa(string tituloEtapa, string textoBotao, bool roupas, Action aoPronto, Action aoCancelar = null, bool completa = false)
        {
            Mostrar(true, "", false);
            modoEtapa = true;
            etapaCompleta = completa;
            if (completa) roupas = false;   // todas as abas, começando no Corpo
            etapaRoupas = roupas;
            aoEtapaPronta = aoPronto;
            aoEtapaCancelada = aoCancelar;
            botaoVoltar.gameObject.SetActive(aoCancelar != null);
            nomeCampo.gameObject.SetActive(false);
            titulo.text = tituloEtapa;
            okTexto.text = textoBotao;
            botoesAba[Aba.Corpo].gameObject.SetActive(!roupas);
            botoesAba[Aba.Pele].gameObject.SetActive(!roupas);
            botoesAba[Aba.Cabelo].gameObject.SetActive(!roupas);
            botoesAba[Aba.Rosto].gameObject.SetActive(!roupas);
            botoesAba[Aba.Roupas].gameObject.SetActive(roupas || completa);
            // sozinha, a aba Roupas vai para a primeira posição (não fica solta no fim da fileira)
            var rtRoupas = (RectTransform)botoesAba[Aba.Roupas].transform;
            if (posRoupas == null) posRoupas = rtRoupas.anchoredPosition;
            rtRoupas.anchoredPosition = roupas ? new Vector2(20, posRoupas.Value.y) : posRoupas.Value;
            ArrumarAbas();   // 08/12/2026 (pente fino de design): as visíveis juntas a partir da esquerda (vale para todas as etapas)
            MudarAba(roupas ? Aba.Roupas : Aba.Corpo);
        }

        void Confirmar()
        {
            if (ocupado > 0) return;
            var previa = EmPrevia();
            if (previa != null)
            {
                abaPublicoEscolhida = previa.publico == PublicoPeca.Unissex ? AbaMasculina : previa.publico == PublicoPeca.Masculino;
                ultimaSub[Aba.Roupas] = previa.categoria;
                MudarAba(Aba.Roupas);
                return;
            }
            if (modoEtapa)
            {
                var cb = aoEtapaPronta;
                FecharEtapa();
                cb?.Invoke();
                return;
            }
            if (modoBarbearia) { aoFecharBarbearia?.Invoke(); return; }
            var nome = string.IsNullOrWhiteSpace(nomeCampo.text) ? "Pipeiro" : nomeCampo.text.Trim();
            aoConfirmar?.Invoke(nome, avatar != null ? avatar.Definicao() : "");
        }

        /// <summary>Fecha o fragmento (espelho/guarda-roupa) e devolve as abas ao normal, sem chamar ninguém.</summary>
        void FecharEtapa()
        {
            modoEtapa = false;
            etapaCompleta = false;
            aoEtapaPronta = null; aoEtapaCancelada = null;
            botoesAba[Aba.Cabelo].gameObject.SetActive(true);
            botoesAba[Aba.Rosto].gameObject.SetActive(true);
            if (posRoupas != null) ((RectTransform)botoesAba[Aba.Roupas].transform).anchoredPosition = posRoupas.Value;
            Mostrar(false);
        }

        /// <summary>Há para onde voltar (fragmento aberto com cancelamento, ou barbearia).</summary>
        bool PodeVoltar => modoEtapa ? aoEtapaCancelada != null : modoBarbearia;

        /// <summary>
        /// 03/11/2026: "Voltar (Esc)" — fecha sem confirmar. No espelho/guarda-roupa chama o cancelamento de quem abriu (que
        /// restaura a ficha e as roupas de antes e devolve o controle); na barbearia é o mesmo que "Sair".
        /// </summary>
        void Voltar()
        {
            if (ocupado > 0 || !Aberto) return;
            if (modoEtapa)
            {
                var cb = aoEtapaCancelada;
                if (cb == null) return;
                FecharEtapa();
                cb.Invoke();
                return;
            }
            if (modoBarbearia) AcaoBotaoSecundario();
        }

        void AcaoBotaoSecundario()
        {
            if (modoBarbearia)
            {
                if (aoSairBarbearia != null) aoSairBarbearia.Invoke();
                else Mostrar(false);
            }
            else Aleatorio();
        }

        // ------------------------------------------------------------ prévia
        /// <summary>06/11/2026 (agente RR): cria a RT da prévia (720x900 MSAA 4×) e liga na câmera e na imagem.</summary>
        void GarantirRt()
        {
            if (rt == null) rt = new RenderTexture(720, 900, 24) { antiAliasing = 4, name = "criacao_genies_previa" };   // 05/11 (agente P): nome para o relatório de memória
            if (camPreview != null) camPreview.targetTexture = rt;
            if (preview != null) preview.texture = rt;
        }

        /// <summary>06/11/2026 (agente RR): tela fechada — a RT sai da câmera e da imagem e é destruída (o Release sozinho deixava
        /// o objeto ligado, e a câmera/imagem a recriavam).</summary>
        void SoltarRt()
        {
            if (rt == null) return;
            if (camPreview != null) camPreview.targetTexture = null;
            if (preview != null && preview.texture == rt) preview.texture = null;
            rt.Release(); Destroy(rt); rt = null;
        }

        void LateUpdate()
        {
            // 03/11/2026: Esc = Voltar. No LateUpdate (depois do Update do Jogo): o Jogo, com a tela de criação aberta, ignora o
            // Esc neste quadro e não abre a pausa junto ao fechar; digitando num campo o Esc é do campo.
            if (Aberto && PodeVoltar && !Entrada.Digitando)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame) { Voltar(); return; }
            }
            if (!camPreview.enabled || alvo == null) return;
            var raizVisivel = avatar != null && avatar.Raiz != null ? avatar.Raiz : alvo;
            if (avatar != null && avatar.Raiz != null)
            {
                alvosCamadaPreview.Clear();
                avatar.Raiz.GetComponentsInChildren(true, alvosCamadaPreview);
                foreach (var t in alvosCamadaPreview)
                    if (t.gameObject.layer != Tri.CamadaJogador) t.gameObject.layer = Tri.CamadaJogador;
            }
            if (modoBarbearia && avatar != null && avatar.AnimatorVisivel != null)
            {
                var hips = avatar.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
                var head = avatar.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head);
                if (hips != null && head != null)
                {
                    // 29/10/2026 (Eduardo, print 133634: "a câmera precisa mostrar o jogador de frente"; um objeto escuro atravessava
                    // a frente da câmera): o quadro é um espelho — câmera DE FRENTE para o jogador (só o arrastar gira), mirando rosto e
                    // tronco, a 1,35 m; o plano de corte perto (só desta câmera) fica logo à frente do corpo, então nada que esteja entre
                    // a câmera e ele aparece no quadro (nenhum objeto do jogo é escondido).
                    var center = Vector3.Lerp(hips.position, head.position, 0.62f);
                    var forward = alvo.forward; forward.y = 0f; forward.Normalize();
                    const float DIST = 1.35f;
                    var posCam = center + Quaternion.AngleAxis(giro, Vector3.up) * forward * DIST + Vector3.up * 0.08f;
                    camPreview.nearClipPlane = Mathf.Max(0.05f, DIST - 0.5f);
                    camPreview.transform.position = posCam;
                    camPreview.transform.LookAt(center);
                    return;
                }
            }
            zoom = Mathf.Lerp(zoom, zoomAlvo, Time.unscaledDeltaTime * 6f);
            float altura = AlturaVista(raizVisivel);
            var centro = alvo.position + Vector3.up * Mathf.Lerp(altura * 0.55f, altura * 0.9f, zoom);
            float dist = Mathf.Lerp(altura * 2.8f, altura * 1.25f, zoom);
            var dir = Quaternion.Euler(0f, giro, 0f) * (alvo.rotation * Vector3.back);
            camPreview.transform.position = centro - dir * dist + Vector3.up * altura * 0.05f;
            camPreview.transform.LookAt(centro);
        }

        float alturaCache;
        // T5 (12/12/2026, Eduardo: "ta bugando quando tento arrumar ali ele fica vibrando"): arrastando um traço, a altura das malhas
        // lida no meio do quadro saía até 7 cm maior (sonda t5: 1,576 → 1,647 m) e a câmera pulava 11 cm de uma vez a cada remedição.
        // Agora: sem remedir enquanto um traço muda (e 0,3 s depois), e a câmera vai até a altura nova suave, como o zoom.
        float ultimaMudancaTraco = -10f, alturaVista;
        int quadroVista = -10;
        float AlturaVista(Transform r)
        {
            float a = AlturaPersonagem(r);
            if (alturaVista <= 0.3f || Time.frameCount - quadroVista > 1) alturaVista = a;   // prévia acabou de abrir: já no lugar
            else alturaVista = Mathf.Lerp(alturaVista, a, Time.unscaledDeltaTime * 6f);
            quadroVista = Time.frameCount;
            return alturaVista;
        }

        float AlturaPersonagem(Transform r)
        {
            if (alturaCache > 0.3f && (Time.frameCount % 30 != 0 || Time.unscaledTime - ultimaMudancaTraco < 0.3f)) return alturaCache;
            // altura pelas malhas do avatar visível (o osso da cabeça nem sempre está disponível)
            float topo = 0f;
            bool achou = false;
            foreach (var rr in r.GetComponentsInChildren<Renderer>())
            {
                if (!rr.enabled) continue;
                topo = achou ? Mathf.Max(topo, rr.bounds.max.y) : rr.bounds.max.y;
                achou = true;
            }
            alturaCache = achou ? Mathf.Clamp(topo - alvo.position.y, 0.8f, 2.4f) : 1.6f;
            return alturaCache;
        }

        // ------------------------------------------------------------ luz da prévia (03/11/2026)
        /// <summary>Direcionais filhas da câmera da prévia (seguem o giro e o zoom), desligadas fora do desenho da prévia.</summary>
        void CriarLuzesEstudio()
        {
            luzesEstudio = new Light[luzesPrevia.Length];
            for (int i = 0; i < luzesPrevia.Length; i++)
            {
                var d = luzesPrevia[i];
                var go = new GameObject("LuzPrevia_" + d.nome);
                go.transform.SetParent(camPreview.transform, false);
                go.transform.localRotation = Quaternion.Euler(d.angulos.x, d.angulos.y, 0f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Directional;
                l.color = d.cor; l.intensity = d.intensidade;
                l.shadows = LightShadows.None;
                l.cullingMask = 1 << Tri.CamadaJogador;
                l.enabled = false;
                luzesEstudio[i] = l;
            }
        }

        /// <summary>Só para a câmera da prévia: liga o estúdio, põe o ambiente da prévia e apaga sol/lua da cena.</summary>
        void AntesDeDesenhar(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera c)
        {
            if (c != camPreview || !estudioAtivo || luzesEstudio == null) return;
            for (int i = 0; i < luzesEstudio.Length; i++)
            {
                var l = luzesEstudio[i]; if (l == null) continue;
                var d = i < luzesPrevia.Length ? luzesPrevia[i] : null;
                if (d != null) { l.color = d.cor; l.intensity = d.intensidade; l.transform.localRotation = Quaternion.Euler(d.angulos.x, d.angulos.y, 0f); }   // ajuste ao vivo no Inspector
                l.enabled = true;
            }
            desligadasNaPrevia.Clear();
            if (previaSemLuzDaCena)
                foreach (var l in Light.GetLights(LightType.Directional, Tri.CamadaJogador))
                {
                    if (l == null || !l.enabled || Array.IndexOf(luzesEstudio, l) >= 0) continue;
                    l.enabled = false; desligadasNaPrevia.Add(l);
                }
            ambienteAntes = RenderSettings.ambientProbe;
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
            sh.AddAmbientLight(ambientePrevia);
            RenderSettings.ambientProbe = sh;
            estudioLigadoAgora = true;
        }

        /// <summary>Devolve tudo como estava logo depois da prévia (a câmera do jogo nunca vê o estúdio).</summary>
        void DepoisDeDesenhar(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera c)
        {
            if (c != camPreview || !estudioLigadoAgora) return;
            estudioLigadoAgora = false;
            if (luzesEstudio != null) foreach (var l in luzesEstudio) if (l != null) l.enabled = false;
            foreach (var l in desligadasNaPrevia) if (l != null) l.enabled = true;
            desligadasNaPrevia.Clear();
            RenderSettings.ambientProbe = ambienteAntes;
        }

        void OnDestroy()
        {
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesDeDesenhar;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= DepoisDeDesenhar;
            if (avatar != null) avatar.AoCarregar -= AoCarregarAvatar;
            cts?.Cancel();
            cts?.Dispose();
            // 05/11/2026 (agente P): Release só soltava a GPU; o objeto RenderTexture (720x900) ficava vivo no menu
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
        }
    }

    /// <summary>Arrastar/rolar sobre a prévia 3D.</summary>
    public class ArrastoPreview : MonoBehaviour, IDragHandler, IScrollHandler
    {
        public Action<Vector2> aoArrastar;
        public Action<float> aoRolar;
        public void OnDrag(PointerEventData e) => aoArrastar?.Invoke(e.delta);
        public void OnScroll(PointerEventData e) => aoRolar?.Invoke(e.scrollDelta.y);
    }
}
#endif

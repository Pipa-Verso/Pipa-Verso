using System.Collections;
using PipaVerse.Demo;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PipaVerse
{
    /// <summary>
    /// Cutscene 1 do Prólogo (16/10/2026, Eduardo): "O Adulto" — vídeo feito no Flow (Resources/Cutscenes/Cutscene1.mp4)
    /// que toca logo depois de começar um jogo novo (Começar e Começar de novo), antes do carregamento e do quarto.
    /// Narração aprovada por ele, em legenda no cartão de diálogo do jogo, pelos tempos do vídeo. Segurar Esc pula.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Narração aprovada (16/10): início e fim em segundos do vídeo.</summary>
        static readonly (float de, float ate, string texto)[] NarracaoCutscene1 =
        {
            (0.4f, 7.0f, "Fim de tarde. A cidade inteira com pressa."),
            (8.0f, 14.0f, "Reunião, prazo, mensagem. Tudo pra ontem."),
            (14.2f, 20.0f, "Faz tempo que os dias parecem todos iguais."),
            (20.2f, 29.0f, "O telefone vibra de novo. Você vira ele pra baixo."),
            (30.0f, 35.0f, "Lá longe, em cima do morro, alguém ainda solta pipa."),
            (35.2f, 39.6f, "E, por um instante, você não está mais aqui."),
        };

        const float SEGURAR_ESC_PULAR = 1f;
        /// <summary>06/11/2026 (PP): teste automático (-teste-quarto, editor) — as cutscenes pulam como se o Esc fosse segurado.</summary>
        public static bool PularCutscenesTeste;

        /// <summary>Jogo novo: cutscene do adulto e depois a tela de carregamento (o avatar e os moradores já carregam por baixo).</summary>
        void JogoNovoComCutscene(System.Action depois) => StartCoroutine(Cutscene1(depois));

        IEnumerator Cutscene1(System.Action depois)
        {
            menu.Mostrar(false);
            tela = TelaDemo.Menu;   // câmera parada e entrada neutra enquanto o vídeo toca
            var clipe = CutsceneVideo.Clipe("Cutscene1");
            if (!CutsceneVideo.Existe("Cutscene1")) { Debug.LogWarning("Cutscene1: vídeo não encontrado em Resources/Cutscenes"); ComCarregamento(depois); yield break; }

            // canvas próprio por cima dos menus (30) e da tela de carregamento
            var go = new GameObject("Cutscene1", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var cv = go.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 40;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280, 720);
            sc.matchWidthOrHeight = 0.5f;
            go.AddComponent<EscalaResponsiva>();

            var fundo = new GameObject("fundo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fundo.transform.SetParent(go.transform, false);
            fundo.color = Color.black;
            UIUtil.Esticar(fundo.rectTransform, 0);

            var rt = new RenderTexture(CutsceneVideo.Largura(clipe), CutsceneVideo.Altura(clipe), 0) { name = "Cutscene1_RT" };
            var tela1 = new GameObject("video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            tela1.transform.SetParent(go.transform, false);
            var img = tela1.GetComponent<RawImage>();
            img.texture = rt;
            img.color = new Color(1f, 1f, 1f, 0f);
            UIUtil.Esticar(img.rectTransform, 0);
            var arf = tela1.GetComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = CutsceneVideo.Largura(clipe) / (float)Mathf.Max(1, CutsceneVideo.Altura(clipe));

            // legenda: o mesmo cartão de papel do diálogo (sem etiqueta de nome: é narração)
            var cartao = Pv.CartaoEm(go.transform, "legenda", new Vector2(0.5f, 0f), new Vector2(0, 74), new Vector2(680, 96), null, 22f, 6f);
            var texto = Pv.Texto(cartao, "texto", "", 18, Pv.Tinta, TextAnchor.MiddleCenter);
            texto.fontStyle = FontStyle.Normal;
            UIUtil.Esticar(texto.rectTransform, 22);
            var grupoLegenda = cartao.gameObject.AddComponent<CanvasGroup>();
            grupoLegenda.alpha = 0f;

            Pv.PilulaTinta(go.transform, "pular", new Vector2(1f, 1f), new Vector2(-24, -24), new Vector2(210, 34), out var dicaPular, 14);
            dicaPular.text = "Segure Esc para pular";
            var grupoDica = dicaPular.transform.parent.gameObject.AddComponent<CanvasGroup>();   // a pílula (raiz do texto)

            var fonte = go.AddComponent<AudioSource>();
            fonte.playOnAwake = false; fonte.spatialBlend = 0f;
            PipaVerse.Audio.MusicaCutscene.Proteger(fonte);   // 18/11 (T9): o som do vídeo não abaixa junto com o jogo
            var vp = go.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            CutsceneVideo.Fonte(vp, "Cutscene1");
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.isLooping = false;
            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            vp.EnableAudioTrack(0, true);
            vp.SetTargetAudioSource(0, fonte);
            vp.Prepare();
            float espera = 0f;
            while (!vp.isPrepared && espera < 15f) { espera += Time.unscaledDeltaTime; yield return null; }
            if (vp.isPrepared) vp.Play();
            // 18/11/2026 (T9, Eduardo: música divertida em vez dos barulhos do jogo): bossa nova CC0 com fade e o jogo quase mudo
            PipaVerse.Audio.MusicaCutscene.Iniciar(volume: 0.35f, dono: go);

            bool acabou = !vp.isPrepared;
            vp.loopPointReached += _ => acabou = true;
            float segurando = 0f, dicaT = 0f, letras = 0f;
            int atual = -1;
            float duracao = clipe != null ? (float)clipe.length : (float)vp.length;   // na Web vem do vídeo preparado
            while (!acabou)
            {
                float t = (float)vp.time;
                float dt = Time.unscaledDeltaTime;
                img.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.5f));

                // narração pelo tempo do vídeo, letra a letra como no diálogo
                int k = -1;
                for (int i = 0; i < NarracaoCutscene1.Length; i++)
                    if (t >= NarracaoCutscene1[i].de && t < NarracaoCutscene1[i].ate) { k = i; break; }
                if (k != atual) { atual = k; letras = 0f; if (k >= 0) texto.text = ""; }
                if (k >= 0)
                {
                    var s = NarracaoCutscene1[k].texto;
                    letras = Mathf.Min(s.Length, letras + dt * 45f);
                    // 08/12/2026 (pente fino de design): a legenda é centrada — o resto da frase entra transparente para a linha já
                    // nascer no lugar (letra a letra, o texto centrado escorregava para a esquerda a cada letra nova)
                    int visiveis = Mathf.FloorToInt(letras);
                    texto.text = visiveis < s.Length ? s.Substring(0, visiveis) + "<color=#00000000>" + s.Substring(visiveis) + "</color>" : s;
                }
                grupoLegenda.alpha = Mathf.MoveTowards(grupoLegenda.alpha, k >= 0 ? 1f : 0f, dt * 5f);

                // pular: segurar Esc (ou Start do controle) por 1 s; a dica some sozinha depois de alguns segundos
                var kb = UnityEngine.InputSystem.Keyboard.current;
                var pad = UnityEngine.InputSystem.Gamepad.current;
                bool esc = (kb != null && kb.escapeKey.isPressed) || (pad != null && pad.startButton.isPressed);
                segurando = esc ? segurando + dt : 0f;
                dicaT += dt;
                grupoDica.alpha = esc ? 1f : Mathf.Clamp01(1f - (dicaT - 5f));
                dicaPular.text = esc ? "Pulando..." : "Segure Esc para pular";
                if (segurando >= SEGURAR_ESC_PULAR || PularCutscenesTeste) break;
                if (duracao > 0f && t >= duracao - 0.05f && !vp.isPlaying) break;
                yield return null;
            }

            // some num fade para o preto e segue para o carregamento (que cobre a tela por baixo)
            PipaVerse.Audio.MusicaCutscene.Parar(1.0f);   // 18/11 (T9): música sai com fade e os sons do jogo voltam
            for (float f = 0f; f < 0.6f; f += Time.unscaledDeltaTime)
            {
                img.color = new Color(1f, 1f, 1f, 1f - f / 0.6f);
                grupoLegenda.alpha = Mathf.Min(grupoLegenda.alpha, 1f - f / 0.6f);
                grupoDica.alpha = Mathf.Min(grupoDica.alpha, 1f - f / 0.6f);
                fonte.volume = 1f - f / 0.6f;
                yield return null;
            }
            vp.Stop();
            ComCarregamento(depois);
            yield return null; yield return null;
            Destroy(go);
            rt.Release();
            Destroy(rt);
        }
    }
}

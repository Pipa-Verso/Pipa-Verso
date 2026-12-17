using System.Collections;
using PipaVerse.Demo;
using PipaVerse.Historia;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PipaVerse
{
    /// <summary>
    /// Cutscenes de introdução com o Digo e os NPCs (20/10/2026, Eduardo): vídeos PROVISÓRIOS feitos no Flow até ele
    /// pagar o Higgsfield (Resources/Cutscenes/Intro_&lt;id&gt;_1 e _2, os dois takes em sequência). Tocam quando o jogador
    /// não está controlando e voltam para o jogo na fala certa. Roteiro: cutscenes/intro_jogo/Cutscenes_Intro_Jogo.html.
    ///   P3  — Prólogo, ao abrir a porta do quarto (antes do reencontro na calçada)
    ///   21a — 2.1, no lugar do aviso "No dia seguinte..."
    ///   21b — 2.1, no lugar do aviso "Alguém está vindo..." (a Bia chegando)
    ///   25  — 2.5, antes de Os da Vila chegarem na Pracinha
    /// Segurar Esc pula. Cada uma toca uma vez por campanha (chave cutscene_&lt;id&gt;); retomar a missão não repete.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Toca a cutscene <paramref name="id"/> uma vez por campanha e depois chama <paramref name="depois"/>.</summary>
        void CutsceneIntro(string id, System.Action depois)
        {
            string chave = "cutscene_" + id;
            if (estado.campanha.Escolha(chave) == "vista" || !CutsceneVideo.Existe($"Intro_{id}_1")) { depois?.Invoke(); return; }
            StartCoroutine(TocarCutsceneIntro(id, () => { estado.campanha.Gravar(chave, "vista"); depois?.Invoke(); }));
        }

        /// <summary>Já tocou nesta campanha?</summary>
        bool CutsceneIntroVista(string id) => estado.campanha.Escolha("cutscene_" + id) == "vista";

        /// <summary>Para os eventos do roteiro (corrotinas): toca a cutscene, se ainda não viu, e espera ela acabar.</summary>
        IEnumerator EsperarCutsceneIntro(string id)
        {
            bool fim = false;
            CutsceneIntro(id, () => fim = true);
            while (!fim) yield return null;
        }

        IEnumerator TocarCutsceneIntro(string id, System.Action depois)
        {
            string n1 = $"Intro_{id}_1", n2 = $"Intro_{id}_2";
            var c1 = CutsceneVideo.Clipe(n1);   // null na Web (o vídeo vem por endereço)
            if (!CutsceneVideo.Existe(n1)) { Debug.LogWarning($"Cutscene {id}: vídeo não encontrado em Resources/Cutscenes"); depois?.Invoke(); yield break; }
            var clipes = CutsceneVideo.Existe(n2) ? new[] { n1, n2 } : new[] { n1 };

            var telaAntes = tela;
            tela = TelaDemo.Menu;            // sem câmera solta, sem entrada e sem HUD enquanto o vídeo toca
            bool emCenaAntes = MotorHistoria.EmCena;
            MotorHistoria.EmCena = true;
            AudioListener.pause = true;      // o som do mundo para; o do vídeo ignora a pausa
            float escalaAntes = Time.timeScale;
            Time.timeScale = 0f;             // o mundo congela (pipa no ar, NPCs, carros) e volta igual depois do vídeo

            var go = new GameObject("CutsceneIntro_" + id, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
            fundo.color = new Color(0f, 0f, 0f, 0f);
            UIUtil.Esticar(fundo.rectTransform, 0);

            var rt = new RenderTexture(CutsceneVideo.Largura(c1), CutsceneVideo.Altura(c1), 0) { name = "CutsceneIntro_RT" };
            var telaVideo = new GameObject("video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            telaVideo.transform.SetParent(go.transform, false);
            var img = telaVideo.GetComponent<RawImage>();
            img.texture = rt;
            img.color = new Color(1f, 1f, 1f, 0f);
            UIUtil.Esticar(img.rectTransform, 0);
            var arf = telaVideo.GetComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = CutsceneVideo.Largura(c1) / (float)Mathf.Max(1, CutsceneVideo.Altura(c1));

            Pv.PilulaTinta(go.transform, "pular", new Vector2(1f, 1f), new Vector2(-24, -24), new Vector2(210, 34), out var dicaPular, 14);
            dicaPular.text = "Segure Esc para pular";
            var grupoDica = dicaPular.transform.parent.gameObject.AddComponent<CanvasGroup>();

            // um VideoPlayer por take: o seguinte prepara enquanto o atual toca (sem tela preta entre os dois)
            var fonte = go.AddComponent<AudioSource>();
            fonte.playOnAwake = false; fonte.spatialBlend = 0f; fonte.ignoreListenerPause = true;
            var players = new VideoPlayer[clipes.Length];
            for (int i = 0; i < clipes.Length; i++)
            {
                var vp = go.AddComponent<VideoPlayer>();
                vp.playOnAwake = false;
                CutsceneVideo.Fonte(vp, clipes[i]);
                vp.renderMode = VideoRenderMode.RenderTexture;
                vp.targetTexture = rt;
                vp.isLooping = false;
                vp.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;   // toca com o tempo do jogo parado
                vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
                vp.EnableAudioTrack(0, true);
                vp.SetTargetAudioSource(0, fonte);
                vp.Prepare();
                players[i] = vp;
            }

            // escurece a tela do jogo antes de o vídeo entrar
            for (float f = 0f; f < 0.4f; f += Time.unscaledDeltaTime) { fundo.color = new Color(0f, 0f, 0f, f / 0.4f); yield return null; }
            fundo.color = Color.black;

            float segurando = 0f, dicaT = 0f;
            bool pulou = false;
            for (int i = 0; i < players.Length && !pulou; i++)
            {
                var vp = players[i];
                float espera = 0f;
                while (!vp.isPrepared && espera < 15f) { espera += Time.unscaledDeltaTime; yield return null; }
                if (!vp.isPrepared) continue;
                bool acabou = false;
                vp.loopPointReached += _ => acabou = true;
                vp.Play();
                float duracao = vp.clip != null ? (float)vp.clip.length : (float)vp.length;
                while (!acabou)
                {
                    float dt = Time.unscaledDeltaTime;
                    if (i == 0) img.color = new Color(1f, 1f, 1f, Mathf.Clamp01((float)vp.time / 0.5f));
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    var pad = UnityEngine.InputSystem.Gamepad.current;
                    bool esc = (kb != null && kb.escapeKey.isPressed) || (pad != null && pad.startButton.isPressed);
                    segurando = esc ? segurando + dt : 0f;
                    dicaT += dt;
                    grupoDica.alpha = esc ? 1f : Mathf.Clamp01(1f - (dicaT - 5f));
                    dicaPular.text = esc ? "Pulando..." : "Segure Esc para pular";
                    if (segurando >= SEGURAR_ESC_PULAR || PularCutscenesTeste) { pulou = true; break; }
                    if (duracao > 0f && vp.time >= duracao - 0.05f && !vp.isPlaying) break;
                    yield return null;
                }
                if (i < players.Length - 1 && !pulou) vp.Stop();
            }

            // fade do vídeo para o preto e do preto para o jogo
            for (float f = 0f; f < 0.5f; f += Time.unscaledDeltaTime)
            {
                img.color = new Color(1f, 1f, 1f, 1f - f / 0.5f);
                grupoDica.alpha = Mathf.Min(grupoDica.alpha, 1f - f / 0.5f);
                fonte.volume = 1f - f / 0.5f;
                yield return null;
            }
            foreach (var vp in players) vp.Stop();
            img.color = new Color(1f, 1f, 1f, 0f);
            AudioListener.pause = false;
            Time.timeScale = escalaAntes > 0f ? escalaAntes : 1f;
            MotorHistoria.EmCena = emCenaAntes;
            tela = telaAntes;
            depois?.Invoke();
            for (float f = 0f; f < 0.5f; f += Time.unscaledDeltaTime) { fundo.color = new Color(0f, 0f, 0f, 1f - f / 0.5f); yield return null; }
            Destroy(go);
            rt.Release();
            Destroy(rt);
        }
    }
}

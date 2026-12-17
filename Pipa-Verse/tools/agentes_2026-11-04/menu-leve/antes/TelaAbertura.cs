using System.Collections;
using System.Reflection;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Abertura do jogo compilado (12/10/2026, pedido do Eduardo): no lugar da logo da Unity, só a logo do Pipa Verse no
    /// fundo preto com uma barra laranja, enquanto o programa abre e chega ao menu inicial (cena "Abertura", a 1ª do
    /// build). É a mesma espera que antes ficava atrás da logo da Unity; o jogo continua começando pelo menu.
    /// Os sistemas da cidade que nascem por [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] só rodam depois da 1ª cena
    /// (e saem se ela não for a ReeloCity), então são chamados de novo assim que a cidade carrega.
    /// No editor nada muda: o Play abre a ReeloCity direto.
    /// </summary>
    public class TelaAbertura : MonoBehaviour
    {
        const string CIDADE = "ReeloCity";
        BarraPv barra;
        RectTransform logo;
        float mostrado;

        void Start()
        {
            var cam = new GameObject("camera_abertura").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;

            var canvas = new GameObject("canvas_abertura", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var esc = canvas.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; esc.referenceResolution = new Vector2(1920, 1080); esc.matchWidthOrHeight = 0.5f;
            var raiz = canvas.transform;
            var bg = UIUtil.Painel(raiz, "preto", Color.black); UIUtil.Esticar(bg);

            var tex = Resources.Load<Texture2D>("TelaInicial/logo");
            if (tex != null)
            {
                var li = UIUtil.Imagem(raiz, "logo", Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)), Color.white);
                li.preserveAspect = true; logo = li.rectTransform;
                UIUtil.Ancorar(logo, new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(840, 560));
            }
            barra = Pv.Barra(raiz, "barra", 640, 22, Pv.Laranja);
            UIUtil.Ancorar((RectTransform)barra.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -290), new Vector2(640, 22));
            barra.transform.Find("trilho").GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);
            barra.Valor = 0f;
            StartCoroutine(Carregar());
        }

        IEnumerator Carregar()
        {
            yield return null;   // um quadro com a logo na tela antes de começar a ler o disco
            SceneManager.sceneLoaded += AoCarregar;
            var op = SceneManager.LoadSceneAsync(CIDADE, LoadSceneMode.Single);
            op.allowSceneActivation = false;
            // a leitura vai de 0 a 0,9; a ativação (montar a cidade) é o último trecho
            while (op.progress < 0.9f || mostrado < 0.88f)
            {
                Andar(op.progress / 0.9f * 0.9f);
                yield return null;
            }
            Andar(1f); barra.Valor = 1f;
            yield return null; yield return null;   // a barra cheia aparece antes da ativação (que trava alguns segundos)
            op.allowSceneActivation = true;
        }

        void Andar(float alvo)
        {
            mostrado = Mathf.MoveTowards(mostrado, Mathf.Max(mostrado, alvo), Time.unscaledDeltaTime * 0.8f);
            barra.Valor = mostrado;
        }

        void Update()
        {
            if (logo == null) return;
            float t = Time.unscaledTime;   // balança de leve, como pipa
            logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.9f) * 1.6f);
            logo.anchoredPosition = new Vector2(0, 70 + Mathf.Sin(t * 1.3f) * 5f);
        }

        /// <summary>Chama de novo os AfterSceneLoad do jogo, agora com a ReeloCity ativa (no mesmo momento em que a Unity chamaria: depois do Awake, antes do Start).</summary>
        static void AoCarregar(Scene cena, LoadSceneMode modo)
        {
            if (cena.name != CIDADE) return;
            // fica inscrito: "Começar de novo" recarrega a cidade e os AfterSceneLoad (moradores, cães, trânsito, multidão…) precisam rodar de novo
            SceneManager.SetActiveScene(cena);
            foreach (var tipo in typeof(TelaAbertura).Assembly.GetTypes())
            {
                if (tipo.Name == "TesteGenies" || tipo.Name == "LodPersonagens") continue;   // não dependem da cena (já rodaram)
                foreach (var m in tipo.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var a = m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
                    if (a == null || a.loadType != RuntimeInitializeLoadType.AfterSceneLoad || m.GetParameters().Length > 0) continue;
                    try { m.Invoke(null, null); }
                    catch (System.Exception e) { Debug.LogException(e); }
                }
            }
        }
    }
}

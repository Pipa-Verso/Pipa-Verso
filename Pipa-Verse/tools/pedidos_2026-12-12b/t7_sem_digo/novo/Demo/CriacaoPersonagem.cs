using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Criação do personagem do jogador: nome e escolha do modelo (rosto,
    /// cabelo, roupa e proporção vêm juntos em cada modelo 3D disponível; a
    /// barbearia e a loja de roupas ajustam depois). O Digo nunca é opção.
    /// Visual Pipaverso (08/10): papel creme, prévia num cartão, botões gordinhos.
    /// </summary>
    public class CriacaoPersonagem : MonoBehaviour
    {
        RectTransform raiz;
        InputField nomeCampo;
        Text modeloTexto, descricao;
        int indice;
        string[] nomesModelos;
        public System.Action<int, string> aoConfirmar;
        public System.Action<int> aoTrocarModelo;
        Camera camPreview;
        RawImage preview;
        RenderTexture rt;
        Transform alvoPreview;

        public bool Aberto => raiz.gameObject.activeSelf;

        /// <summary>05/11/2026 (agente P, sobras ao sair da cidade): a RenderTexture 512x640 da prévia não era solta (ficava viva no menu).</summary>
        void OnDestroy()
        {
            if (camPreview != null) camPreview.targetTexture = null;
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
        }

        public void Configurar(Canvas canvas, string[] nomesModelos, Transform alvoPreview)
        {
            this.nomesModelos = nomesModelos;
            this.alvoPreview = alvoPreview;
            raiz = UIUtil.Painel(canvas.transform, "criacao", Pv.Papel);
            UIUtil.Esticar(raiz);
            raiz.GetComponent<Image>().raycastTarget = true;
            var sobre = Pv.Sobretitulo(raiz, "Reelo City"); sobre.alignment = TextAnchor.MiddleCenter;
            UIUtil.Ancorar(sobre.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -28), new Vector2(600, 18));
            var titulo = Pv.Texto(raiz, "titulo", "Crie seu <color=#ed7e2e>personagem</color>", 36, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(titulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -48), new Vector2(600, 46));
            // 08/12/2026 (pente fino de design): moldura (316) e painel (380) tinham posições ±190 — o par ficava 16 un. à direita do
            // título centrado (margens 292 e 260). Agora -206 / +174: mesmo vão de 32 entre eles e margens iguais (276 e 276)
            var moldura = Pv.CartaoEm(raiz, "moldura", new Vector2(0.5f, 0.5f), new Vector2(-206, -20), new Vector2(316, 391), Pv.Creme, 24f, 6f);

            // pré-visualização 3D
            rt = new RenderTexture(512, 640, 24) { name = "criacao_previa" };   // 05/11 (agente P): nome para o relatório de memória
            var pgo = new GameObject("preview", typeof(RectTransform), typeof(RawImage));
            pgo.transform.SetParent(moldura, false);
            preview = pgo.GetComponent<RawImage>();
            preview.texture = rt;
            preview.raycastTarget = false;
            UIUtil.Ancorar(preview.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 375));
            var cgo = new GameObject("CamPreview");
            cgo.transform.SetParent(transform, false);
            camPreview = cgo.AddComponent<Camera>();
            camPreview.targetTexture = rt;
            camPreview.fieldOfView = 30f;
            camPreview.nearClipPlane = 0.1f;
            camPreview.farClipPlane = 50f;
            camPreview.clearFlags = CameraClearFlags.SolidColor;
            camPreview.backgroundColor = Pv.Creme;
            camPreview.cullingMask = ~0;
            cgo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            camPreview.enabled = false;

            // painel de escolhas
            var painel = Pv.CartaoEm(raiz, "painel", new Vector2(0.5f, 0.5f), new Vector2(174, -20), new Vector2(380, 391), Color.white, 24f, 6f);   // 08/12/2026: 190 → 174 (ver a moldura)
            var ln = Pv.Sobretitulo(painel, "Nome");
            UIUtil.Ancorar(ln.rectTransform, new Vector2(0, 1), new Vector2(22, -18), new Vector2(200, 18));
            var campo = Pv.Arredondado(painel, "campo", Pv.Papel, 12f).rectTransform;
            UIUtil.Ancorar(campo, new Vector2(0, 1), new Vector2(22, -40), new Vector2(336, 40));
            campo.GetComponent<Image>().raycastTarget = true;
            nomeCampo = campo.gameObject.AddComponent<InputField>();
            var ct = Pv.Texto(campo, "t", "", 17, Pv.Tinta);
            UIUtil.Esticar(ct.rectTransform, 12);
            ct.supportRichText = false;
            var ph = Pv.Texto(campo, "ph", "Seu nome em Reelo City", 17, Pv.Rotulo);
            UIUtil.Esticar(ph.rectTransform, 12);
            nomeCampo.textComponent = ct;
            nomeCampo.placeholder = ph;
            nomeCampo.characterLimit = 16;

            var lm = Pv.Sobretitulo(painel, "Visual (rosto, cabelo e roupa)");
            UIUtil.Ancorar(lm.rectTransform, new Vector2(0, 1), new Vector2(22, -100), new Vector2(330, 18));
            var bm = Pv.Botao(painel, "ant", "<", Pv.Papel, () => Trocar(-1), 46, 42, 22);
            UIUtil.Ancorar((RectTransform)bm.transform, new Vector2(0, 1), new Vector2(22, -124), new Vector2(46, 42));
            modeloTexto = Pv.Texto(painel, "modelo", "", 20, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(modeloTexto.rectTransform, new Vector2(0, 1), new Vector2(76, -124), new Vector2(228, 42));
            Pv.Caber(modeloTexto, 12);   // 08/12/2026 (pente fino de design): nome de modelo longo encolhe entre o < e o > em vez de vazar da faixa
            var bp = Pv.Botao(painel, "prox", ">", Pv.Papel, () => Trocar(1), 46, 42, 22);
            UIUtil.Ancorar((RectTransform)bp.transform, new Vector2(0, 1), new Vector2(312, -124), new Vector2(46, 42));
            descricao = Pv.Texto(painel, "desc", "Você chega com uma bag pequena nas costas: é o seu inventário. Roupas e cabelo podem mudar depois nas lojas do bairro.", 13, Pv.Mudo, TextAnchor.UpperLeft);
            descricao.fontStyle = FontStyle.Normal;
            UIUtil.Ancorar(descricao.rectTransform, new Vector2(0, 1), new Vector2(22, -184), new Vector2(336, 80));
            var ok = Pv.Botao(painel, "ok", "Entrar em Reelo City", Pv.Laranja, () =>
            {
                var nome = string.IsNullOrWhiteSpace(nomeCampo.text) ? "Pipeiro" : nomeCampo.text.Trim();
                aoConfirmar?.Invoke(indice, nome);
            }, 336, 54, 22);
            UIUtil.Ancorar((RectTransform)ok.transform, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(336, 54));
            raiz.gameObject.SetActive(false);
        }

        void Trocar(int d)
        {
            indice = (indice + d + nomesModelos.Length) % nomesModelos.Length;
            modeloTexto.text = nomesModelos[indice];
            aoTrocarModelo?.Invoke(indice);
        }

        public void Mostrar(bool v, int indiceInicial = 0)
        {
            raiz.gameObject.SetActive(v);
            camPreview.enabled = v;
            if (v)
            {
                indice = indiceInicial;
                modeloTexto.text = nomesModelos[indice];
                aoTrocarModelo?.Invoke(indice);
            }
        }

        void LateUpdate()
        {
            if (!camPreview.enabled || alvoPreview == null) return;
            // câmera de frente para o personagem, girando devagar
            float a = Time.time * 0.4f;
            var centro = alvoPreview.position + Vector3.up * 0.95f;
            camPreview.transform.position = centro + new Vector3(Mathf.Sin(a) * 3.2f, 0.25f, Mathf.Cos(a) * 3.2f);
            camPreview.transform.LookAt(centro);
        }
    }
}

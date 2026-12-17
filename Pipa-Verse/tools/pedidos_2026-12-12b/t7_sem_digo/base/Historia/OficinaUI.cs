using PipaVerse.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Missão 2.2 "Mede direito" (17/10/2026): telas da construção da pipa na oficina.
    ///  - Prévia: a pipa que o jogador está escolhendo (formato, vareta, cores, rabiola), balançando num palco escondido acima da
    ///    cidade (camada da vitrine, que a câmera do jogo não desenha), à direita da tela.
    ///  - Régua: uma marca corre pela régua e o jogador aperta E (ou clica) para parar na medida; devolve o erro (−1..1).
    /// </summary>
    public class OficinaUI : MonoBehaviour
    {
        static readonly Vector3 Palco = new Vector3(120f, 420f, 0f);
        Camera cam;
        RenderTexture rt;
        Transform girador;
        GameObject atual;
        RectTransform cartaoPrevia, cartaoRegua, cursor, alvo;
        Text tituloPrevia, tituloRegua, dicaRegua;
        float reguaT, velocidade = 1f;
        bool reguaAtiva;
        System.Action<float> aoMedir;
        /// <summary>Teste por gancho: para a régua no próximo quadro com este erro.</summary>
        public float? pararTeste;

        public bool ReguaAtiva => reguaAtiva;
        /// <summary>A imagem da prévia (o editor do símbolo mostra grande).</summary>
        public Texture TexturaPrevia => rt;
        /// <summary>Pipa parada de frente (editor do símbolo); senão ela balança.</summary>
        public bool parado;

        /// <summary>05/11/2026 (agente P, sobras ao sair da cidade): a RenderTexture <c>oficina_previa</c> não era solta.</summary>
        void OnDestroy()
        {
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
        }

        public void Configurar(Canvas canvas)
        {
            // 05/11/2026 (agente T, RAM): sem Create — a prévia (MSAA 8x + profundidade, ~20–30 MB) nasce no 1º desenho da câmera
            // (MostrarPrevia) e é solta em EsconderPrevia; antes ficava alocada a partida inteira.
            rt = new RenderTexture(520, 558, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8, name = "oficina_previa" };
            var cg = new GameObject("OficinaCamera");
            cg.transform.SetParent(transform, false);
            cam = cg.AddComponent<Camera>();
            cam.cullingMask = 1 << Demo.VitrinePrevia.Camada;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Pv.Creme;
            cam.fieldOfView = 26f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f; cam.allowHDR = false;
            cam.targetTexture = rt;
            var d = cam.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = false; d.renderShadows = false; d.antialiasing = AntialiasingMode.None;
            cam.enabled = false;
            var g = new GameObject("OficinaGirador"); g.transform.SetParent(transform, false); g.transform.position = Palco; girador = g.transform;
            Luz(Palco + new Vector3(-1.6f, 1.6f, -2.2f), new Color(1f, 0.95f, 0.88f), 6f);
            Luz(Palco + new Vector3(1.8f, 1.2f, 1.8f), new Color(0.75f, 0.85f, 1f), 4f);
            Luz(Palco + new Vector3(1.6f, -0.5f, -2f), new Color(0.95f, 0.95f, 1f), 2.5f);
            if (Camera.main != null) Camera.main.cullingMask &= ~(1 << Demo.VitrinePrevia.Camada);

            // prévia: cartão à direita
            cartaoPrevia = Pv.CartaoEm(canvas.transform, "oficina_previa", new Vector2(1f, 0.5f), new Vector2(-210, 120), new Vector2(340, 400), null, 22f, 6f);
            tituloPrevia = Pv.Texto(cartaoPrevia, "titulo", "Sua pipa", 22, Pv.Tinta, TextAnchor.MiddleCenter, true);
            // 08/12/2026 (pente fino de design): título no meio da faixa de 58 un. acima da imagem (centro em −29); em −26 o centro
            // ficava em −43, colado na imagem e com 35 un. vazias em cima
            UIUtil.Ancorar(tituloPrevia.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(300, 34));
            var img = new GameObject("imagem", typeof(RectTransform), typeof(RawImage));
            img.transform.SetParent(cartaoPrevia, false);
            img.GetComponent<RawImage>().texture = rt;
            // a imagem ocupa o cartão abaixo da faixa do título (58 un.), presa nas bordas: nunca sobe por cima do título
            var irt = (RectTransform)img.transform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.pivot = new Vector2(0.5f, 0.5f);
            irt.offsetMin = new Vector2(20f, 20f); irt.offsetMax = new Vector2(-20f, -58f);
            cartaoPrevia.gameObject.SetActive(false);

            // régua: cartão no meio, acima do rodapé
            cartaoRegua = Pv.CartaoEm(canvas.transform, "oficina_regua", new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(720, 190), null, 22f, 6f);
            tituloRegua = Pv.Texto(cartaoRegua, "titulo", "", 22, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(tituloRegua.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(680, 36));
            var regua = Pv.Arredondado(cartaoRegua, "regua", new Color(0.93f, 0.82f, 0.58f), 6f).rectTransform;
            UIUtil.Ancorar(regua, new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(620, 46));
            // traços de centímetro e meio centímetro
            for (int k = 0; k <= 60; k++)
            {
                var tr = Pv.Arredondado(regua, "cm" + k, Pv.Tinta, 0f).rectTransform;
                float h = k % 10 == 0 ? 22f : k % 5 == 0 ? 15f : 9f;
                UIUtil.Ancorar(tr, new Vector2(0f, 1f), new Vector2(10f + k * 10f, -h / 2f), new Vector2(2f, h));
            }
            alvo = Pv.Arredondado(regua, "alvo", Pv.Laranja, 3f).rectTransform;
            UIUtil.Ancorar(alvo, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(6, 60));
            cursor = Pv.Arredondado(regua, "lapis", new Color(0.12f, 0.12f, 0.16f), 3f).rectTransform;
            UIUtil.Ancorar(cursor, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(4, 70));
            dicaRegua = Pv.Texto(cartaoRegua, "dica", "Aperte E na marca laranja", 17, Pv.Tinta, TextAnchor.MiddleCenter);
            UIUtil.Ancorar(dicaRegua.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(680, 28));
            cartaoRegua.gameObject.SetActive(false);
        }

        void Luz(Vector3 pos, Color cor, float forca)
        {
            var go = new GameObject("OficinaLuz"); go.transform.SetParent(transform, false); go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 6f; l.intensity = forca; l.color = cor;
            l.cullingMask = 1 << Demo.VitrinePrevia.Camada; l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------ prévia
        /// <summary>Mostra (ou troca) a pipa da prévia. O objeto passa a ser da prévia (é destruído na troca).</summary>
        public void MostrarPrevia(GameObject pipa, string titulo = "Sua pipa", bool comCartao = true)
        {
            if (atual != null) Destroy(atual);
            atual = pipa;
            tituloPrevia.text = titulo;
            if (pipa == null) { EsconderPrevia(); return; }
            foreach (var t in pipa.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Demo.VitrinePrevia.Camada;
            girador.rotation = Quaternion.identity;
            pipa.transform.SetParent(girador, true);
            // enquadra o corpo da pipa (papel e varetas); a rabiola desce para fora do quadro, como pendurada
            var rs = pipa.GetComponentsInChildren<Renderer>();
            bool tem = false; var b = new Bounds();
            foreach (var r in rs)
            {
                if (r.name != "Vela" && r.name != "Varetas") continue;
                if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
            }
            if (tem)
            {
                // o corpo um pouco acima do meio do quadro: embaixo aparece o começo da rabiola
                pipa.transform.position += Palco - b.center - Vector3.up * (b.extents.y * 0.35f);
                float raio = Mathf.Max(b.extents.x, b.extents.y) * 1.6f;
                float dist = raio / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                cam.transform.position = Palco + new Vector3(0f, 0f, dist);   // a frente da pipa (cabresto) é +Z
                cam.transform.LookAt(Palco);
            }
            cam.enabled = true;
            cartaoPrevia.gameObject.SetActive(comCartao);
        }

        public void EsconderPrevia()
        {
            if (atual != null) Destroy(atual);
            atual = null;
            if (cam != null) cam.enabled = false;
            if (cartaoPrevia != null) cartaoPrevia.gameObject.SetActive(false);
            if (rt != null && rt.IsCreated()) rt.Release();   // 05/11/2026 (agente T): a câmera recria no próximo MostrarPrevia
        }

        // ------------------------------------------------------------ régua
        /// <summary>Abre a régua; a marca vai e volta (mais rápida a cada medida) e o E para. Devolve o erro −1..1 (0 = na marca).</summary>
        public void Regua(string titulo, float vel, System.Action<float> ao)
        {
            tituloRegua.text = titulo;
            velocidade = vel; reguaT = Random.value * 2f; aoMedir = ao; reguaAtiva = true;
            cartaoRegua.gameObject.SetActive(true);
        }

        void Update()
        {
            if (atual != null) girador.rotation = parado ? Quaternion.identity : Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 0.8f) * 32f, 0f);
            if (!reguaAtiva) return;
            reguaT += Time.deltaTime * velocidade;
            float x = Mathf.PingPong(reguaT, 2f) - 1f;          // −1..1
            cursor.anchoredPosition = new Vector2(x * 300f, 0f);
            bool apertou = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
                           (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (pararTeste.HasValue) { x = pararTeste.Value; pararTeste = null; apertou = true; cursor.anchoredPosition = new Vector2(x * 300f, 0f); }
            if (!apertou) return;
            reguaAtiva = false;
            var cb = aoMedir; aoMedir = null;
            StartCoroutine(Fechar(cb, x));
        }

        System.Collections.IEnumerator Fechar(System.Action<float> cb, float erro)
        {
            dicaRegua.text = Mathf.Abs(erro) < 0.08f ? "Na marca!" : $"{Mathf.Abs(erro) * 8f:0} mm {(erro < 0 ? "a menos" : "a mais")}";
            yield return new WaitForSeconds(0.9f);
            cartaoRegua.gameObject.SetActive(false);
            dicaRegua.text = "Aperte E na marca laranja";
            cb?.Invoke(erro);
        }

        /// <summary>Fecha tudo (missão reiniciada).</summary>
        public void Cancelar()
        {
            reguaAtiva = false; aoMedir = null;
            if (cartaoRegua != null) cartaoRegua.gameObject.SetActive(false);
            EsconderPrevia();
        }
    }
}

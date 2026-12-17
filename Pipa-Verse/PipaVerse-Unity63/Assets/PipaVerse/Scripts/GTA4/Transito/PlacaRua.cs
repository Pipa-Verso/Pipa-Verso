using UnityEngine;
using UnityEngine.UI;
using PipaVerse.UI;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// TRA-05 / POP-14: o HUD mostra por ~3 s o nome do bairro quando o jogador entra nele (info.zon → rótulo) e o nome da rua ao
    /// trocar de rua (hash do nome no vnod). Cartão no visual Pipaverso (Pv), abaixo do relógio do CicloDiaNoite.
    /// Nomes de rua vêm de Resources/Trafego/nomes_ruas.json (RedeViariaInfo); sem nome, só o bairro aparece.
    /// </summary>
    public class PlacaRua : MonoBehaviour
    {
        public float duracao = 3f;
        Text texto; CanvasGroup grupo; float ate; string zonaAtual, ruaAtual; float proximo;
        Transform jogador;

        void Start()
        {
            var go = new GameObject("PlacaRua", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 11;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
            // 08/12/2026 (pente fino de design): a mesma escala do relógio logo acima e do HUD em 4:3/16:10/ultralarga (com o match fixo
            // em 0,5 a placa saía de outro tamanho e fora da margem direita do relógio e do vento)
            go.AddComponent<EscalaResponsiva>();
            grupo = go.GetComponent<CanvasGroup>(); grupo.alpha = 0f; grupo.blocksRaycasts = false; grupo.interactable = false;
            var cartao = Pv.CartaoEm(go.transform, "placa", new Vector2(1, 1), new Vector2(-16, -108), new Vector2(260, 34), null, 17f, 4f);
            texto = Pv.Texto(cartao, "nome", "", 17, Pv.Tinta, TextAnchor.MiddleCenter, true);
            texto.rectTransform.anchorMin = Vector2.zero; texto.rectTransform.anchorMax = Vector2.one;
            texto.rectTransform.offsetMin = new Vector2(10, 0); texto.rectTransform.offsetMax = new Vector2(-10, 0);
            texto.raycastTarget = false;
            Pv.Caber(texto, 12, 17);   // 08/12/2026 (pente fino de design): nome de rua/bairro longo encolhe dentro da placa em vez de vazar dela
        }

        void Update()
        {
            if (grupo == null) return;
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, Time.time < ate ? 1f : 0f, Time.deltaTime * 3f);
            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;
            if (jogador == null) { var j = Jogador.Atual; if (j != null) jogador = j.transform; else return; }
            var p = jogador.position;
            var z = ZonasCidade.Em(p);
            if (z != null && z.nome != zonaAtual)
            {
                bool primeira = zonaAtual == null; zonaAtual = z.nome;
                if (!primeira) Mostrar(z.nome);
            }
            var rede = RedeViariaInfo.Instancia;
            if (rede != null && rede.Pronto)
            {
                var i = rede.MaisPerto(p, 8f);
                if (i != null && !string.IsNullOrEmpty(i.rua) && i.rua != ruaAtual) { ruaAtual = i.rua; Mostrar(i.rua); }
            }
        }

        void Mostrar(string s) { texto.text = s; ate = Time.time + duracao; }
    }
}

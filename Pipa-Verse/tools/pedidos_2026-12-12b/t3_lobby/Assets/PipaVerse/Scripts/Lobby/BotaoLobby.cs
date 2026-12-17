using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipaVerse.Lobby
{
    /// <summary>
    /// 12/12/2026 (T3, lobby online V4): resposta dos botões do lobby, como o guia: ponteiro em cima = sobe 3 px e brilho +14% em
    /// 160 ms; pressionado = 97%; foco (teclado/controle) = anel ciano de 4 px; "Reduzir movimento" ligado = só o brilho (sem subir
    /// nem encolher). O clique toca o som dos botões no volume das Configurações do lobby.
    /// </summary>
    public class BotaoLobby : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler, IPointerClickHandler, ISubmitHandler
    {
        /// <summary>O que sobe/encolhe e brilha (os desenhos do botão; o alvo do clique fica parado).</summary>
        public RectTransform conteudo;
        /// <summary>Anel de foco (ciano 4 px), escondido fora do foco por teclado/controle.</summary>
        public GameObject foco;

        bool emCima, apertado, focado, focoPorPonteiro;
        float t;   // 0..1 do hover
        Vector2 posBase; bool temBase;
        readonly List<Graphic> graficos = new List<Graphic>();
        readonly List<Color> cores = new List<Color>();

        void Awake()
        {
            if (conteudo != null) { posBase = conteudo.anchoredPosition; temBase = true; }
            if (foco != null) foco.SetActive(false);
        }

        /// <summary>Releia as cores (depois de o dono trocar a cor de algum desenho, ex.: cartão selecionado).</summary>
        public void Recolher()
        {
            graficos.Clear(); cores.Clear();
            if (conteudo == null) return;
            conteudo.GetComponentsInChildren(true, graficos);
            foreach (var g in graficos) cores.Add(g.color);
        }

        void OnEnable() { emCima = apertado = false; }
        void OnDisable() { if (t > 0f) { t = 0f; Aplicar(); } apertado = false; if (conteudo != null) conteudo.localScale = Vector3.one; }

        public void OnPointerEnter(PointerEventData e) { emCima = true; }
        public void OnPointerExit(PointerEventData e) { emCima = false; apertado = false; }
        public void OnPointerDown(PointerEventData e) { apertado = true; focoPorPonteiro = true; }
        public void OnPointerUp(PointerEventData e) { apertado = false; }
        public void OnSelect(BaseEventData e) { focado = true; if (!(e is PointerEventData)) focoPorPonteiro = e.currentInputModule != null && UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed; }
        public void OnDeselect(BaseEventData e) { focado = false; focoPorPonteiro = false; }
        public void OnPointerClick(PointerEventData e) => EstiloLobby.Clique();
        public void OnSubmit(BaseEventData e) => EstiloLobby.Clique();

        void Update()
        {
            var sel = GetComponent<Selectable>();
            bool ativo = sel == null || sel.IsInteractable();
            float alvo = emCima && ativo ? 1f : 0f;
            float antes = t;
            t = Mathf.MoveTowards(t, alvo, Time.unscaledDeltaTime / 0.16f);
            if (foco != null)
            {
                bool mostrar = focado && !focoPorPonteiro && ativo;
                if (foco.activeSelf != mostrar) foco.SetActive(mostrar);
            }
            if (antes == 0f && t > 0f) Recolher();   // as cores de agora (o dono pode ter trocado desde a última vez)
            if (antes != t || apertado || (conteudo != null && conteudo.localScale.x != 1f)) Aplicar();
        }

        void Aplicar()
        {
            if (conteudo == null) return;
            if (!temBase) { posBase = conteudo.anchoredPosition; temBase = true; }
            bool quieto = EstiloLobby.ReduzirMovimento;
            float e = Mathf.SmoothStep(0f, 1f, t);
            conteudo.anchoredPosition = posBase + (quieto ? Vector2.zero : new Vector2(0f, 3f * e));
            float s = apertado && !quieto ? 0.97f : 1f;
            conteudo.localScale = new Vector3(s, s, 1f);
            float k = 1f + 0.14f * e;
            for (int i = 0; i < graficos.Count && i < cores.Count; i++)
            {
                var g = graficos[i]; if (g == null) continue;
                var c = cores[i];
                g.color = new Color(c.r * k, c.g * k, c.b * k, c.a);
            }
        }
    }
}

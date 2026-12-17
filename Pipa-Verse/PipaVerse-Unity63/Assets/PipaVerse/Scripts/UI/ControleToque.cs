using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PipaVerse.UI
{
    // Cada superfície só admite o ponteiro que nasceu nela. Zero e IDs negativos são válidos.
    public sealed class ControleToque : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler, ICancelHandler, ICanvasRaycastFilter
    {
        internal Entrada entrada;
        internal string comando;
        internal RectTransform visual;
        internal bool horizontal;
        internal string contexto;
        internal Rect reservaMapa;
        internal RectTransform[] paineis;
        public bool IsRaycastLocationValid(Vector2 ponto, Camera camera)
        {
            if (comando != "olhar") return true;
            if (reservaMapa.Contains(ponto)) return false;
            if (paineis != null)
                foreach (var painel in paineis)
                    if (painel.gameObject.activeInHierarchy &&
                        RectTransformUtility.RectangleContainsScreenPoint(painel, ponto, camera)) return false;
            return true;
        }
        string contextoInicial;
        int? dono;
        Vector2 ultimo, inicio;
        bool arrastou;
        RectTransform Alvo => (RectTransform)transform;
        bool Confirmar => comando != "pular" && comando != "puxar" && comando != "soltar" &&
            comando != "stick" && comando != "olhar" && comando != "trecho";

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e)
        {
            if (dono.HasValue || !isActiveAndEnabled || e.button != PointerEventData.InputButton.Left) return;
            dono = e.pointerId;
            inicio = ultimo = e.position;
            contextoInicial = contexto;
            arrastou = false;
            if (comando == "stick") { Mover(e); return; }
            if (comando == "olhar") return;
            if (visual != null) visual.localScale = Vector3.one * .95f;
            if (Confirmar) return;
            entrada.toqueSegurando.Add(comando);
            if (comando == "pular") entrada.toquePressionado.Add(comando);
        }

        public static Vector2 Eixo(Vector2 v, bool horizontal)
        {
            if (horizontal) v.y = 0;
            return v.normalized * Mathf.InverseLerp(.15f, 1f, v.magnitude);
        }

        void Mover(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Alvo, e.position, e.pressEventCamera, out var ponto)) return;
            float curso = Alvo.rect.width * .285f;
            if (curso <= 0) return;
            entrada.toqueStick = Eixo((ponto - Alvo.rect.center) / curso, horizontal);
            visual.anchoredPosition = entrada.toqueStick * curso;
        }

        public void OnDrag(PointerEventData e)
        {
            if (dono != e.pointerId) return;
            if (comando == "stick") Mover(e);
            else if (comando == "olhar")
            {
                Vector2 delta = (e.position - ultimo) * (720f / Mathf.Max(1, Screen.height));
                entrada.toqueOlhar += new Vector2(delta.x, -delta.y);
                ultimo = e.position;
            }
            else if (Confirmar && (inicio - e.position).magnitude > .035f * Screen.height) arrastou = true;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (dono != e.pointerId) return;
            bool cancelado = e is UnityEngine.InputSystem.UI.ExtendedPointerEventData ext &&
                ext.control?.parent is UnityEngine.InputSystem.Controls.TouchControl toque &&
                toque.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled;
            if (Confirmar && !cancelado && !arrastou && (inicio - e.position).magnitude <= .035f * Screen.height && contextoInicial == contexto &&
                RectTransformUtility.RectangleContainsScreenPoint(Alvo, e.position, e.pressEventCamera))
            {
                entrada.toquePressionado.Add(comando);
                if (comando == "interagir" || comando == "pegar") entrada.alvoToque = contexto;
            }
            Cancelar();
        }

        public void Cancelar()
        {
            if (!dono.HasValue) return;
            dono = null;
            if (visual != null) visual.localScale = Vector3.one;
            if (comando == "stick")
            {
                entrada.toqueStick = Vector2.zero;
                if (visual != null) visual.anchoredPosition = Vector2.zero;
            }
            entrada.toqueSegurando.Remove(comando);
        }

        public void OnCancel(BaseEventData e)
        {
            if (!dono.HasValue) return;
            entrada.toquePressionado.Remove(comando);
            if (comando == "olhar") entrada.toqueOlhar = Vector2.zero;
            Cancelar();
        }
        void OnDisable() => Cancelar();
    }
}

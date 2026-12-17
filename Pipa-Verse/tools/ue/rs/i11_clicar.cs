// item 11 (29/10): clica (como o mouse/toque) num botão pelo nome (@ARG@), procurando também nos inativos
using UnityEngine; using UnityEngine.EventSystems;
public static class Script { public static string Run() {
  foreach (var b in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Button>())
  {
    if (b.name != "@ARG@" || !b.gameObject.scene.IsValid()) continue;
    if (!b.gameObject.activeInHierarchy) return "@ARG@ inativo";
    var ev = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
    ExecuteEvents.Execute(b.gameObject, ev, ExecuteEvents.pointerDownHandler);
    ExecuteEvents.Execute(b.gameObject, ev, ExecuteEvents.pointerUpHandler);
    ExecuteEvents.Execute(b.gameObject, ev, ExecuteEvents.pointerClickHandler);
    return "clicou @ARG@";
  }
  return "sem @ARG@";
} }

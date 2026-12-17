// item 11 (29/10): clica (como o mouse/toque) num botão pelo nome (modo_1), procurando também nos inativos
using UnityEngine; using UnityEngine.EventSystems;
public static class Script { public static string Run() {
  foreach (var b in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Button>())
  {
    if (b.name != "modo_1" || !b.gameObject.scene.IsValid()) continue;
    if (!b.gameObject.activeInHierarchy) return "modo_1 inativo";
    var ev = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
    ExecuteEvents.Execute(b.gameObject, ev, ExecuteEvents.pointerDownHandler);
    ExecuteEvents.Execute(b.gameObject, ev, ExecuteEvents.pointerUpHandler);
    ExecuteEvents.Execute(b.gameObject, ev, ExecuteEvents.pointerClickHandler);
    return "clicou modo_1";
  }
  return "sem modo_1";
} }

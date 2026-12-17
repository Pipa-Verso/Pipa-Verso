// item 11 (29/10): toca no botão Menu do toque (pointerDown/Up, como o dedo)
using UnityEngine; using UnityEngine.EventSystems;
public static class Script { public static string Run() {
  foreach (var b in Resources.FindObjectsOfTypeAll<PipaVerse.UI.BotaoToque>()) if (b.nome == "menu" && b.gameObject.scene.IsValid())
  { var ev = new PointerEventData(EventSystem.current); b.OnPointerDown(ev); b.OnPointerUp(ev); return "tocou menu"; }
  return "sem botao menu";
} }

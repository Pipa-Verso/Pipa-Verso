// agente V (05/11/2026): clica (evento de clique da UI) no botão "Menu inicial" da pausa
using UnityEngine; using UnityEngine.EventSystems;
public static class Script { public static string Run() {
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); if (m == null) return "sem menu";
  foreach (var b in m.GetComponentsInChildren<UnityEngine.UI.Button>(false))
    if (b.name == "menu_inicial") { ExecuteEvents.Execute(b.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler); return "clicou; timeScale=" + Time.timeScale; }
  return "botão menu_inicial não está visível";
} }

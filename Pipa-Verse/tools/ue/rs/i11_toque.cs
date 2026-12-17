// item 11 (29/10): mostra os controles de toque (como no celular) e devolve onde está o botão Menu
using UnityEngine;
public static class Script { public static string Run() {
  var h = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (h == null) return "sem hud";
  h.MostrarToque();
  foreach (var b in Resources.FindObjectsOfTypeAll<PipaVerse.UI.BotaoToque>()) if (b.nome == "menu" && b.gameObject.scene.IsValid())
  { var r = (RectTransform)b.transform; var c = new Vector3[4]; r.GetWorldCorners(c); return $"menu ativo={b.gameObject.activeInHierarchy} tela=({c[0].x:0},{c[0].y:0})-({c[2].x:0},{c[2].y:0}) de {Screen.width}x{Screen.height}"; }
  return "sem botao menu";
} }

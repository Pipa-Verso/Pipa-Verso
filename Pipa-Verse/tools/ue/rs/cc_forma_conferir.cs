// 31/10/2026 (FormaCorpoOssos só grava quando o osso mudou): em Play, confere que todo osso das juntas está na posição da forma
// do corpo (menino/menina) depois do quadro. Mostra quantos avatares, ossos e a maior diferença em mm.
using UnityEngine; using System.Reflection; using System.Collections.Generic;
public static class Script { public static string Run() {
  var bf = BindingFlags.NonPublic | BindingFlags.Instance; var t = typeof(PipaVerse.AvatarProprio.FormaCorpoOssos);
  int av = 0, os = 0, fora = 0; float max = 0f;
  foreach (var f in Object.FindObjectsByType<PipaVerse.AvatarProprio.FormaCorpoOssos>(FindObjectsSortMode.None)) {
    if (!f.isActiveAndEnabled) continue; av++;
    var ossos = (List<Transform>)t.GetField("ossos", bf).GetValue(f); var pos = (List<Vector3>)t.GetField("posicoes", bf).GetValue(f);
    for (int i = 0; i < ossos.Count; i++) { if (!ossos[i]) continue; os++; float d = (ossos[i].localPosition - pos[i]).magnitude; if (d > max) max = d; if (d > 0.001f) fora++; } }
  return $"avatares com forma {av}, ossos {os}, fora da forma (>1 mm) {fora}, maior diferença {max * 1000:F2} mm";
} }

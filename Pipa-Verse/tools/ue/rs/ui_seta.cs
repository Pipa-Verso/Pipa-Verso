using UnityEngine; using UnityEngine.UI; using System.Linq;
public static class Script { public static string Run() {
  var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); var w = hud.canvas.transform.Find("wind"); if (!w) return "sem wind";
  var s = w.Find("seta"); var img = s ? s.Find("img") : null; var g = img ? img.GetComponent<Graphic>() : null;
  var cr = img ? img.GetComponent<CanvasRenderer>() : null;
  var r = img ? ((RectTransform)img).rect : default;
  return $"seta ativo={s?.gameObject.activeInHierarchy} ang={s?.localEulerAngles} escala={s?.lossyScale} rect={r} cor={g?.color} cull={cr?.cull} vert? mat={g?.materialForRendering?.name} filhos wind={string.Join(",", w.Cast<Transform>().Select(t => t.name))}";
} }

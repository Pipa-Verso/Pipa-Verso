// O12L (15/11): no Play — canvases ligados (para achar a tela de menu que cobre as fotos).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  return string.Join("\n", Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.enabled).Select(c => $"{c.name} ordem {c.sortingOrder} modo {c.renderMode} cena {c.gameObject.scene.name} filhos ligados: {string.Join(",", c.transform.Cast<Transform>().Where(t => t.gameObject.activeSelf).Select(t => t.name).Take(8))}")) + "\nJogo.ativo? " + (PipaVerse.Jogador.Atual != null) + " timeScale " + Time.timeScale; } }

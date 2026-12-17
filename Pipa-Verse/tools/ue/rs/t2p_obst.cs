// 18/11/2026 (T2): os fios/postes do ObstaculosPipa perto do jogador batem com a cidade de hoje? Para cada trecho a até R m,
// procura na cena um renderizador cujo volume encoste no meio do trecho (fio de verdade) — "fantasma" = trecho sem nada lá.
using UnityEngine; using System.Reflection; using System.Linq; using System.Collections.Generic;
public static class Script { const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
 public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
  var t = typeof(PipaVerse.ObstaculosPipa); t.GetMethod("Ler", F).Invoke(null, null);
  var arr = (System.Array)t.GetField("trechos", F).GetValue(null); var tt = arr.GetType().GetElementType();
  var fa = tt.GetField("a"); var fb = tt.GetField("b"); var fp = tt.GetField("poste");
  var P = jog.Posicao; float R = 40f; int n = 0, ok = 0, fant = 0, postes = 0; var ex = new List<string>();
  var rends = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && (r.bounds.center - P).sqrMagnitude < 90f * 90f).Select(r => r.bounds).ToList();
  foreach (var o in arr) { var a = (Vector3)fa.GetValue(o); var b = (Vector3)fb.GetValue(o); var m = (a + b) * 0.5f; var m2 = m; m2.y = P.y;
    if ((m2 - P).magnitude > R) continue; n++; if ((bool)fp.GetValue(o)) postes++;
    bool achou = false; foreach (var bo in rends) { var bb = bo; bb.Expand(0.3f); if (bb.Contains(m)) { achou = true; break; } }
    if (achou) ok++; else { fant++; if (ex.Count < 8) ex.Add($"{(((bool)fp.GetValue(o)) ? "poste" : "fio")} {a:F1}->{b:F1}"); } }
  return $"jogador {P:F1}: {n} trechos a {R} m ({postes} postes); com objeto na cena {ok}, SEM nada (fantasma) {fant}. Ex.: {string.Join(" | ", ex)}"; } }

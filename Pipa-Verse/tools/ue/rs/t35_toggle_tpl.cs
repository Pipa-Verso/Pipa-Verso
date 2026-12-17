// t35: SÓ EM PLAY (não salva nada): liga/desliga a laje restaurada para mostrar o ANTES (como estava desde 21/10) e o DEPOIS
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; bool on = "@ARG@" == "on";
  var s = ""; foreach (var n in new[]{"Laje_Principal_Base","Laje_Caixa_e_Floreiras"}) { var t = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(x => x.name == n && x.parent && x.parent.name == "Bairro_LajeNova" && x.gameObject.scene.IsValid());
    if (t) { t.gameObject.SetActive(on); s += $"{n}={on} b{t.GetComponent<Renderer>().bounds.min:F1}..{t.GetComponent<Renderer>().bounds.max:F1}; "; } else s += "sem " + n + "; "; }
  return s; } }

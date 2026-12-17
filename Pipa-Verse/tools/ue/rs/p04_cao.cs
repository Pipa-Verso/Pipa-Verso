using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; foreach (var n in new[] { "Cao_Praca_chihuahua_1", "Cao_Praca_cur_3", "Cao_Praca_germanshepherd_2" }) {
    var go = GameObject.Find(n); if (go == null) { s += n + " não achado; "; continue; }
    var a = go.GetComponentInChildren<Animator>(true); var st = a.GetCurrentAnimatorStateInfo(0);
    var cdd = go.GetComponent<PipaVerse.CaoDoDono>();
    s += $"{n}: anim on={a.enabled} ctrl={(a.runtimeAnimatorController != null ? a.runtimeAnimatorController.name : "null")} speed={a.speed:0.00} t={st.normalizedTime:0.00} cull={a.cullingMode} hasBound={a.hasBoundPlayables} cdd.enabled={(cdd != null && cdd.enabled)} avatar={(a.avatar != null ? a.avatar.name : "null")}; ";
  } return s; } }

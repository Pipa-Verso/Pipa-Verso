// 07/12/2026 (sessão 0f182f76): por que a trava do CORRER não prende — "gravar": 2 s, a cada quadro, do NPC mais perto correndo:
// clipe, vBaseQ, correndoQ, suspenso, trava[E/D] (PesNoChaoNpc privados) e altura/posição dos pés. "ler": linhas por quadro.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string K = "npcs_correr_0712";
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l.Take(60)); }
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.Animator && x.Animator.isHuman && x.Animator.avatar && (x.ClipeReal ?? "").StartsWith("correr") && (x.transform.position - jog).magnitude < 120f).OrderBy(x => (x.transform.position - jog).sqrMagnitude).FirstOrDefault();
    if (!p) return "ninguém correndo a ≤120 m";
    var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); if (!pes) return p.name + " sem PesNoChaoNpc";
    var T = pes.GetType(); var fTrava = T.GetField("trava", BF); var fV = T.GetField("vBaseQ", BF); var fC = T.GetField("correndoQ", BF); var fS = T.GetField("suspenso", BF); var fD = T.GetField("pesoDeitado", BF);
    var an = p.Animator; var e = an.GetBoneTransform(HumanBodyBones.LeftFoot); var d = an.GetBoneTransform(HumanBodyBones.RightFoot);
    var tE = an.GetBoneTransform(HumanBodyBones.LeftToes); var tD = an.GetBoneTransform(HumanBodyBones.RightToes);
    var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log);
    float t0 = Time.time; Vector3 pe0 = e.position, pd0 = d.position;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => {
      float t = Time.time - t0; if (t > 2f || p == null) { Application.onBeforeRender -= cb; return; }
      var tr = (bool[])fTrava.GetValue(pes);
      log.Add($"t={t:F2} {p.ClipeReal} v={(float)fV.GetValue(pes):F2} corr={fC.GetValue(pes)} susp={fS.GetValue(pes)} trava E={tr[0]} D={tr[1]} | pé E y={e.position.y:F3} dxz={Vector2.Distance(new Vector2(e.position.x, e.position.z), new Vector2(pe0.x, pe0.z)) * 100:F1} ponta y={(tE ? tE.position.y : 0):F3} | pé D y={d.position.y:F3} dxz={Vector2.Distance(new Vector2(d.position.x, d.position.z), new Vector2(pd0.x, pd0.z)) * 100:F1} ponta y={(tD ? tD.position.y : 0):F3}");
      pe0 = e.position; pd0 = d.position;
    };
    Application.onBeforeRender += cb;
    return "gravando " + p.name;
  }
}

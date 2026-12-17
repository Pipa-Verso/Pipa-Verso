using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { const string K = "tmp_qa";
  public static string Run() { string arg = "@ARG@";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l); }
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && x.ClipeReal == "andar_natural" && x.GetComponent<PipaVerse.Personagem>() != null && (x.transform.position - jog).magnitude < 60f).OrderBy(x => (x.transform.position - jog).sqrMagnitude).FirstOrDefault();
    if (p == null) return "ninguém andando";
    var log = new List<string> { p.name }; System.AppDomain.CurrentDomain.SetData(K, log); var an = p.Animator; var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
    var ra = p.transform.position; var ta = new Vector3[2]; for (int k = 0; k < 2; k++) ta[k] = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position; float t0 = Time.time; int ult = -1; var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var tp = pes.GetType(); var fPl = tp.GetField("empPlant", BF); var fPa = tp.GetField("empPasso", BF); var fAt = tp.GetField("empAtivo", BF); var fLi = tp.GetField("empLift", BF); int desc0 = PipaVerse.Avatares.PesNoChaoNpc.DescidasFinais;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 6f || !p) { Application.onBeforeRender -= cb; return; } if (Time.frameCount == ult || Time.deltaTime <= 0) return; ult = Time.frameCount; float dt = Time.deltaTime;
      var r = p.transform.position; var dr = r - ra; dr.y = 0; ra = r; var pl = (bool[])fPl.GetValue(pes); var pa = (bool[])fPa.GetValue(pes); var li = (float[])fLi.GetValue(pes); int dd0 = PipaVerse.Avatares.PesNoChaoNpc.DescidasFinais - desc0; desc0 += dd0; string s = $"t={Time.time - t0:F2} v={dr.magnitude / dt:F2} {p.ClipeReal} emp={((bool)fAt.GetValue(pes) ? 1 : 0)} desc+{dd0}";
      for (int k = 0; k < 2; k++) { var to = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position; var d = to - ta[k]; d.y = 0; ta[k] = to; float so = pes.SolaAcimaDoChao(k);
        s += $" | {(k == 0 ? "E" : "D")} sola={so * 1000:F0} ponta={d.magnitude / dt:F2}m/s trava={((k == 0 ? pes.TravadoE : pes.TravadoD) ? 1 : 0)} pl={(pl[k] ? 1 : 0)} pa={(pa[k] ? 1 : 0)} lift={li[k] * 1000:F0}"; }
      log.Add(s); };
    Application.onBeforeRender += cb; return "gravando " + p.name; } }

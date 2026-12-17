// t16 (12/11/2026): NPCs em pé em cima de banco/mesa/lixeira — diagnóstico em Play (só lê)
using UnityEngine; using System.Reflection; using System.Linq; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { if (o == null) return null; var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); t = t.BaseType; } return null; }
  static string Nome(Transform t) { var s = t.name; for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool Movel(string n) { n = n.ToLowerInvariant(); return n.Contains("banco") || n.Contains("mesa") || n.Contains("lixeir") || n.Contains("bench") || n.Contains("cadeira"); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var sb = new StringBuilder(); int tot = 0, ruim = 0, sent = 0;
    foreach (var ag in Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None)) {
      tot++;
      var pos = ag.transform.position;
      var av = ag.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var an = av != null ? av.AnimatorVisivel : null;
      var p = ag.GetComponent<PipaVerse.Personagem>(); var pes = ag.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
      var oc = ag.GetComponent<PipaVerse.GTA4.OcupanteCenario>();
      string info = $"{ag.name} pos=({pos.x:F1};{pos.y:F2};{pos.z:F1}) atv={G(ag,"atv")} fase={G(ag,"fase")} oc={(oc!=null? G(oc,"estado")+"/"+(oc!=null?G(oc,"tipo")!=null?G(G(oc,"tipo"),"nome"):"":"")+"/sentou="+G(oc,"sentou"):"-")} anim={p?.Animacao} aj={(pes!=null?pes.Ajuste:0):F2} susp={(pes!=null&&pes.suspenso)}";
      if (ag.Sentado || (oc != null && G(oc,"sentou") is bool b && b)) sent++;
      if (an == null || !an.isHuman || !an.gameObject.activeInHierarchy) continue;
      bool flag = false; float minDy = 9f; var d = new StringBuilder();
      foreach (var bb in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }) {
        var t = an.GetBoneTransform(bb); if (t == null) continue;
        float dy = t.position.y - pos.y;
        string hn = "-"; float hy = float.NaN;
        if (Physics.Raycast(t.position + Vector3.up * 1.2f, Vector3.down, out var h, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { hn = Nome(h.collider.transform); hy = h.point.y - pos.y; }
        if (Movel(hn) && hy > 0.2f) flag = true; minDy = Mathf.Min(minDy, dy);
        d.Append($" {bb}:dy={dy:F2} chao={hy:F2}@{hn}");
      }
      if (minDy > 0.25f && !(ag.Sentado)) flag = true;
      var q = an.GetBoneTransform(HumanBodyBones.Hips); d.Append($" quadril={(q!=null? q.position.y-pos.y:0):F2}");
      if (flag || ag.Sentado || (oc != null && G(oc,"sentou") is bool b2 && b2)) {
        var fw = ag.transform.forward; d.Append($" fw=({fw.x:F2};{fw.z:F2})");
        var agn = ag.GetComponent("AndarGenies") as Behaviour; var cam = Camera.main;
        var res = p != null ? typeof(PipaVerse.Personagem).GetMethod("Resolver", F)?.Invoke(p, new object[] { "sentado" }) : null;
        d.Append($" ANDARG={(agn!=null?agn.enabled+"/est="+G(agn,"estadoAtual")+"/peso="+G(agn,"peso")+"/anim="+(G(agn,"anim")!=null)+"/sentClip="+G(agn,"durSentado"):"null")} resolveSentado={res} dcam={(cam?Vector3.Distance(cam.transform.position,pos):-1):F0} animEn={an.enabled} cull={an.cullingMode} vis={an.GetComponentInChildren<SkinnedMeshRenderer>()?.isVisible}");
        foreach (var ob in new[] { HumanBodyBones.Hips, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftLowerLeg }) { var tb = an.GetBoneTransform(ob); if (tb != null) { var lp = ag.transform.InverseTransformPoint(tb.position); d.Append($" L{ob}=({lp.x:F2};{lp.y:F2};{lp.z:F2})"); } }
        if (oc != null) { var pt = G(oc,"ponto"); d.Append($" alvo={G(oc,"alvo")} yawAlvo={G(oc,"yawAlvo")} assentoPt={(pt!=null?G(pt,"assento"):null)} ptPos={(pt!=null?((Component)pt).transform.position:Vector3.zero)}");
          var lg = pt != null ? G(pt,"lugar") as PipaVerse.LugaresCidade.Lugar : null; if (lg != null) d.Append($" lugar.pos={lg.pos} olhar={lg.olhar} chegada={lg.chegada} nome={lg.nome}"); }
        foreach (var c in Physics.OverlapSphere(pos + Vector3.up * 0.4f, 1.2f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (Movel(c.name) || Movel(c.transform.parent ? c.transform.parent.name : "")) d.Append($" MOVEL {c.name} b={c.bounds.center}/{c.bounds.size} rotY={c.transform.eulerAngles.y:F0} fwd={c.transform.forward}");
      }
      if (flag) { ruim++; sb.AppendLine("RUIM " + info + d); }
      else if (ag.Sentado) sb.AppendLine("SENT " + info + d);
    }
    // NavMesh em cima do assento dos bancos?
    int nb = 0, navEmCima = 0; var sbB = new StringBuilder();
    var L = PipaVerse.LugaresCidade.Instancia;
    if (L != null) foreach (var l in L.lugares) { if (l.tipo != PipaVerse.LugaresCidade.Tipo.Banco) continue; nb++;
      if (UnityEngine.AI.NavMesh.SamplePosition(l.pos + Vector3.up * 0.05f, out var nh, 0.2f, UnityEngine.AI.NavMesh.AllAreas) && Mathf.Abs(nh.position.y - l.pos.y) < 0.12f) { navEmCima++; if (navEmCima <= 12) sbB.AppendLine($"  navmesh no assento: {l.nome} ({l.pos.x:F1};{l.pos.y:F2};{l.pos.z:F1}) assento={l.pos.y - l.chegada.y:F2}"); } }
    var cfg = UnityEngine.AI.NavMesh.GetSettingsByID(0);
    var r = $"climb={cfg.agentClimb} raio={cfg.agentRadius} lugaresBanco={nb} navmeshNoAssento={navEmCima}\n" + sbB + $"npcs={tot} sentados={sent} emCimaDeMovel={ruim}\n" + sb;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t16_npc_banco/diag_" + System.DateTime.Now.ToString("HHmmss") + ".txt", r);
    return r.Length > 3000 ? r.Substring(0, 3000) : r;
  }
}

using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { const string K = "tmp_gui"; const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static string Fo(object p, Transform o, string campo, int i) { var T = p.GetType(); float sola = (float)T.GetField(campo, BF).GetValue(p); float f = (float)T.GetMethod("Folga", BF).Invoke(p, new object[] { o, sola, i }); return f == float.MaxValue ? "?" : (f * 1000).ToString("F0") + "mm"; }
  public static string Run() {
    string arg = "gravar";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l.Take(60)); }
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var ps = Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && (x.transform.position - jog).magnitude < 40f).ToList();
    var T = typeof(PipaVerse.Avatares.PesNoChaoNpc); var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log);
    var ant = new Dictionary<PipaVerse.Avatares.PesNoChaoNpc, Vector3[]>(); var raizA = new Dictionary<PipaVerse.Avatares.PesNoChaoNpc, Vector3>(); float t0 = Time.time;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 20f) { Application.onBeforeRender -= cb; return; } try {
      foreach (var p in ps) { var pp = p.GetComponentInParent<PipaVerse.Personagem>(); var an = pp ? pp.Animator : null; if (!an || !an.avatar || !an.isHuman) continue;
        var pe = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot).position, an.GetBoneTransform(HumanBodyBones.RightFoot).position };
        bool ativo = (bool)T.GetField("empAtivo", BF).GetValue(p); var plant = (bool[])T.GetField("empPlant", BF).GetValue(p); var passo = (bool[])T.GetField("empPasso", BF).GetValue(p); var xz = (Vector3[])T.GetField("empXZ", BF).GetValue(p);
        float v = (float)T.GetField("vBaseQ", BF).GetValue(p); int qa = (int)T.GetField("quadroTravaA", BF).GetValue(p);
        if (ant.TryGetValue(p, out var a)) for (int k = 0; k < 2; k++) { float mv = new Vector2(pe[k].x - a[k].x, pe[k].z - a[k].z).magnitude;
          if (mv > 0.012f && raizA.ContainsKey(p) && (p.transform.position - raizA[p]).magnitude < 0.02f) log.Add($"{(p.transform.position - raizA[p]).magnitude*100:F1}raiz {p.name.Substring(10)} {(k == 0 ? "E" : "D")} {mv * 100:F1}cm ativo={ativo} plant={plant[k]} passo={passo[k]} v={v:F2} quadroRegra={Time.frameCount - qa} folgaPe={Fo(p, an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot), "solaPe", k)} folgaPonta={Fo(p, an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes), "solaDedo", 2 + k)} dy={(pe[k].y - Mathf.Min(pe[0].y, pe[1].y)) * 100:F1}cm H={((float[])T.GetField("empH", BF).GetValue(p))[k] * 100:F1}cm t={((float[])T.GetField("empT", BF).GetValue(p))[k]:F2} dur={((float[])T.GetField("empDur", BF).GetValue(p))[k]:F2} lift={((float[])T.GetField("empLift", BF).GetValue(p))[k] * 100:F1}cm longeDoPreso={new Vector2(pe[k].x - xz[k].x, pe[k].z - xz[k].z).magnitude * 100:F1}cm"); }
        ant[p] = pe; raizA[p] = p.transform.position; } } catch (System.Exception e) { if (log.Count < 3) log.Add("ERRO " + e.GetType().Name + " " + e.Message + " " + (e.InnerException?.Message ?? "")); } };
    Application.onBeforeRender += cb; return "gravando " + ps.Count;
  } }

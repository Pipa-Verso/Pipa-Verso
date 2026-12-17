// 08/12/2026: só leitura. Distância arrastada (pé com sola ≤ 15 mm andando no XZ, ponta e tornozelo juntos) por estado do PesNoChaoNpc, crianças da pipa. 4 s.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { const string K = "tmp_dist";
  public static string Run() {
    string arg = "ler";
    if (arg == "ler") { var f = System.AppDomain.CurrentDomain.GetData(K) as System.Func<string>; return f == null ? "nada" : f(); }
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Avatares.PesNoChaoNpc);
    var fTrava = T.GetField("travaA", BF); var fSolta = T.GetField("soltaAT", BF); var fAlt = T.GetField("soltaAlt", BF); var fV = T.GetField("vBaseQ", BF); var fEmp = T.GetField("empAtivo", BF); var fPlant = T.GetField("empPlant", BF); var fPasso = T.GetField("empPasso", BF); var fCorr = T.GetField("correndoQ", BF); var fTrans = T.GetField("travaTransicao", BF); var fFolga = T.GetField("folgaPeMalha", BF); var fAj = T.GetField("ajuste", BF); var fSusp = T.GetField("suspenso", BF);
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var lista = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_") && p.Animator != null && p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() != null).OrderBy(p => (p.transform.position - jog).sqrMagnitude).Take(10).ToList();
    var dist = new Dictionary<string, float>(); var antT = new Dictionary<string, Vector3>(); var antA = new Dictionary<string, Vector3>(); int quadros = 0;
    System.AppDomain.CurrentDomain.SetData(K, (System.Func<string>)(() => "quadros " + quadros + " | cm arrastados por estado:\n" + string.Join("\n", dist.OrderByDescending(x => x.Value).Take(14).Select(x => "  " + (x.Value * 100f).ToString("F0") + " cm  " + x.Key))));
    float fim = Time.time + 4f; int ultQ = -1;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time > fim) { Application.onBeforeRender -= cb; return; } if (Time.frameCount == ultQ) return; ultQ = Time.frameCount; quadros++;
      foreach (var p in lista) { if (p == null) continue; var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var cl = p.ClipeReal ?? "";
        for (int k = 0; k < 2; k++) { string key = p.name + k; var to = p.Animator.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position; var tz = p.Animator.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
          float s = pes.SolaAcimaDoChao(k); bool apoio = s != float.MaxValue && s <= 0.015f;
          if (apoio && antT.TryGetValue(key, out var a) && antA.TryGetValue(key, out var b)) { var d1 = to - a; d1.y = 0; var d2 = tz - b; d2.y = 0; float m = Mathf.Min(d1.magnitude, d2.magnitude);
            if (m > 0.003f) {
              bool trava = ((bool[])fTrava.GetValue(pes))[k]; float solta = ((float[])fSolta.GetValue(pes))[k], alt = ((float[])fAlt.GetValue(pes))[k]; float v = (float)fV.GetValue(pes);
              bool emp = (bool)fEmp.GetValue(pes), plant = ((bool[])fPlant.GetValue(pes))[k], passo = ((bool[])fPasso.GetValue(pes))[k], corr = (bool)fCorr.GetValue(pes), trans = (bool)fTrans.GetValue(pes), susp = (bool)fSusp.GetValue(pes);
              float sobra = ((float[])fFolga.GetValue(pes))[k] + (float)fAj.GetValue(pes);
              string clc = cl.StartsWith("andar") ? "andar" : cl.StartsWith("correr") ? "correr" : cl;
              string est = clc + " | " + (emp ? "passo lento: " + (passo ? "em passo" : plant ? "plantado" : "solto") : "trava: " + (trava ? "travado" : solta > 0 ? (alt > 0 ? "volta em passo" : "volta rente") : "solto")) + (trans ? " +transição" : "") + (corr ? " +correndoQ" : "") + (susp ? " +suspenso" : "") + (v < 0.15f ? " | v<0,15" : v < 0.3f ? " | v 0,15–0,3" : " | v>0,3") + (sobra > 0.010f ? " | folga interna >10mm" : "");
              dist[est] = (dist.TryGetValue(est, out var c) ? c : 0f) + m; } }
          antT[key] = to; antA[key] = tz; } } };
    Application.onBeforeRender += cb; return "gravando " + lista.Count;
  } }

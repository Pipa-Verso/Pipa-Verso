// 08/12/2026 (sessão 0f182f76): só leitura. Por que o pé apoiado das crianças andando escorrega: motivo de cada soltura da trava
// (reflexão nos campos do PesNoChaoNpc) e o que o pé faz nos quadros seguintes. 3 s, as 8 crianças mais perto que estiverem andando.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { const string K = "tmp_diag";
  public static string Run() {
    string arg = "ler";
    if (arg == "ler") { var f = System.AppDomain.CurrentDomain.GetData(K) as System.Func<string>; return f == null ? "nada" : f(); }
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Avatares.PesNoChaoNpc);
    var fTrava = T.GetField("travaA", BF); var fV = T.GetField("vBaseQ", BF); var fAD = T.GetField("travaAD", BF); var fSolta = T.GetField("soltaAT", BF); var fAlt = T.GetField("soltaAlt", BF);
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var lista = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_") && p.Animator != null && p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() != null)
      .OrderBy(p => (p.transform.position - jog).sqrMagnitude).Take(8).ToList();
    var rel = new Dictionary<string, int>(); var ex = new List<string>(); var travAnt = new Dictionary<string, bool>(); var adAnt = new Dictionary<string, float>(); int quadros = 0;
    System.AppDomain.CurrentDomain.SetData(K, (System.Func<string>)(() => "quadros " + quadros + " | SOLTURAS da trava (correção no quadro anterior; sola no quadro da soltura; passo de volta):\n" + string.Join("\n", rel.OrderByDescending(x => x.Value).Select(x => "  " + x.Value + "x " + x.Key)) + "\nexemplos:\n" + string.Join("\n", ex.Take(15))));
    float fim = Time.time + 3f; int ultQ = -1;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time > fim) { Application.onBeforeRender -= cb; return; } if (Time.frameCount == ultQ) return; ultQ = Time.frameCount; quadros++;
      foreach (var p in lista) { if (p == null) continue; var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var cl = p.ClipeReal ?? "";
        if (!cl.StartsWith("andar")) continue;
        for (int k = 0; k < 2; k++) { string key = p.name + k; float s = pes.SolaAcimaDoChao(k);
          bool tr = ((bool[])fTrava.GetValue(pes))[k]; float adm = ((Vector3[])fAD.GetValue(pes))[k].magnitude; float v = (float)fV.GetValue(pes);
          if (travAnt.TryGetValue(key, out var tA) && tA && !tr) {
            float alt = ((float[])fAlt.GetValue(pes))[k], sAT = ((float[])fSolta.GetValue(pes))[k];
            string motivo = (adAnt[key] > 0.095f ? "correção >= 9,5 cm (limite 10)" : "correção < 9,5 cm") + (s == float.MaxValue ? " | sola ?" : s > 0.015f ? " | sola > 15 mm" : " | sola <= 15 mm") + (v < 0.15f ? " | v < 0,15" : "") + (sAT > 0f ? (alt > 0f ? " | volta em passo" : " | volta rente") : " | sem volta");
            rel[motivo] = rel.TryGetValue(motivo, out var c2) ? c2 + 1 : 1;
            if (ex.Count < 30) ex.Add("  " + p.name + (k == 0 ? " E" : " D") + " correção " + (adAnt[key] * 100f).ToString("F1") + " cm, sola " + (s * 1000f).ToString("F0") + " mm, v " + v.ToString("F2") + ", volta " + (adm * 100f).ToString("F1") + " cm alt " + (alt * 100f).ToString("F1") + " cm em " + sAT.ToString("F2") + " s, dt " + (Time.deltaTime * 1000f).ToString("F0") + " ms"); }
          travAnt[key] = tr; adAnt[key] = adm; } } };
    Application.onBeforeRender += cb; return "gravando " + lista.Count;
  } }

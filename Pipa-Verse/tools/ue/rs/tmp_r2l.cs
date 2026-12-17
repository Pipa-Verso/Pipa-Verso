using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { const string K = "tmp_run2"; const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    string arg = "ler";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l.Take(90)); }
    var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log); float t0 = Time.time; int ultQ = -1; string alvo = null;
    var antC = new Vector3[2]; var antM = new Vector3[2]; bool tem = false; Vector3 antR = Vector3.zero;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 25f || log.Count > 88) { Application.onBeforeRender -= cb; return; }
      if (Time.frameCount == ultQ || Time.deltaTime <= 0f) return; ultQ = Time.frameCount;
      try {
      var jog = PipaVerse.Jogador.Atual.transform.position;
      foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
        if (!p.name.StartsWith("Empinador_") || (alvo != null && p.name != alvo)) continue;
        if (alvo == null && (!(p.ClipeReal ?? "").StartsWith("correr") || (p.transform.position - jog).magnitude > 150f)) continue;
        var an = p.Animator; if (!an || !an.avatar || !an.isHuman) continue;
        var pes = p.GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>() ?? p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); if (!pes) continue;
        alvo = p.name; var T = pes.GetType(); var tr = (bool[])T.GetField("trava", BF).GetValue(pes); var ap = (Vector3[])T.GetField("cAplic", BF).GetValue(pes); var st = (float[])T.GetField("cSoltaT", BF).GetValue(pes);
        var m = new[] { an.GetBoneTransform(HumanBodyBones.LeftToes).position, an.GetBoneTransform(HumanBodyBones.RightToes).position };
        var c = new[] { m[0] - ap[0], m[1] - ap[1] }; var r = p.transform.position; float dt = Time.deltaTime;
        if (tem) { var fw = p.transform.forward; fw.y = 0; fw.Normalize(); string s = $"{(p.ClipeReal ?? "-")} vRaiz={(r - antR).magnitude / dt:F1} dt={dt * 1000:F0}";
          for (int k = 0; k < 2; k++) { float sola = pes.SolaAcimaDoChao(k); var dc = c[k] - antC[k]; dc.y = 0; var dm = m[k] - antM[k]; dm.y = 0;
            s += $" | {(k == 0 ? "E" : "D")} solaTrava={pes.DbgFo[k] * 1000:F0} corre={(pes.DbgCorre ? 1 : 0)} sola={sola * 1000:F0} trava={(tr[k] ? 1 : 0)} soltando={st[k] * 1000:F0}ms correção={new Vector2(ap[k].x, ap[k].z).magnitude * 100:F1} péClipe={dc.magnitude * 100:F1}cm({Vector3.Dot(dc, fw) / dt:F1}m/s) péTela={dm.magnitude * 100:F1}"; }
          log.Add(s); }
        antC = c; antM = m; antR = r; tem = true; break; }
      } catch (System.Exception e) { if (log.Count < 2) log.Add("ERRO " + e.Message); } };
    Application.onBeforeRender += cb; return "gravando";
  } }

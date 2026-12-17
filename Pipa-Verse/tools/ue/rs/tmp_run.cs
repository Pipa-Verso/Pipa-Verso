using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { const string K = "tmp_run"; const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    string arg = "@ARG@";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l.Take(70)); }
    var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log); float t0 = Time.time;
    var ant = new Dictionary<PipaVerse.Personagem, Vector3[]>(); int ultQ = -1; string alvo = null;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 25f || log.Count > 68) { Application.onBeforeRender -= cb; return; }
      if (Time.frameCount == ultQ || Time.deltaTime <= 0f) return; ultQ = Time.frameCount; try {
      foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
        if (!p.name.StartsWith("Empinador_") || !(p.ClipeReal ?? "").StartsWith("correr") || (alvo != null && p.name != alvo)) continue; if ((p.transform.position - PipaVerse.Jogador.Atual.transform.position).magnitude > 150f) continue; alvo = p.name; var an = p.Animator; if (!an || !an.avatar || !an.isHuman) continue;
        var pes = p.GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>(); if (!pes) pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); if (!pes) continue;
        var T = pes.GetType(); var tr = (bool[])T.GetField("trava", BF).GetValue(pes); float v = (float)T.GetField("vBaseQ", BF).GetValue(pes);
        var f = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot).position, an.GetBoneTransform(HumanBodyBones.RightFoot).position };
        if (ant.TryGetValue(p, out var a)) for (int k = 0; k < 2; k++) { float mv = new Vector2(f[k].x - a[k].x, f[k].z - a[k].z).magnitude; float s = pes.SolaAcimaDoChao(k);
          if (s < 0.02f) log.Add($"{p.name.Substring(10)} {(k == 0 ? "E" : "D")} sola={s * 1000:F0}mm move={mv * 100:F1}cm trava={tr[k]} v={v:F1} ritmo={p.Animator.speed:F2} fator={p.fatorCorrer:F2} nat={p.VelocidadeNatural("correr"):F2} dt={Time.deltaTime * 1000:F0}ms"); }
        ant[p] = f; break; }
      } catch (System.Exception e) { if (log.Count < 2) log.Add("ERRO " + e.Message); } };
    Application.onBeforeRender += cb; return "gravando";
  } }

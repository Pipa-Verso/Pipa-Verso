// 07/12/2026 (sessão 0f182f76): por que o pé da criança PARADA escorrega — "gravar": 2,5 s das crianças paradas a ≤40 m (até 3), a cada quadro:
// travaA E/D, passo de volta, pose de empinar (ativa, peso das pernas), clipe, vBaseQ e o pé (XZ desde o quadro anterior, altura). "ler".
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string K = "npcs_parado_0712";
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "ler";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l.Where(x => x.Contains("MOVEU") || x.StartsWith("==")).Take(70)); }
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && x.Animator && x.Animator.avatar && (x.transform.position - jog).magnitude < 40f).OrderBy(x => (x.transform.position - jog).sqrMagnitude).Take(6).ToList();
    var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log);
    var dados = ps.Select(p => {
      var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var emp = p.GetComponent<PipaVerse.EmpinarComoJogador>();
      return (p, pes, emp, e: p.Animator.GetBoneTransform(HumanBodyBones.LeftFoot), d: p.Animator.GetBoneTransform(HumanBodyBones.RightFoot), ant: new Vector3[2], tem: new bool[1], raiz0: new Vector3[1]);
    }).ToList();
    foreach (var x in dados) log.Add($"== {x.p.name}: PesNoChaoNpc={(x.pes != null)} Empinar={(x.emp != null)}");
    float t0 = Time.time;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => {
      float t = Time.time - t0; if (t > 2.5f) { Application.onBeforeRender -= cb; return; }
      foreach (var x in dados) {
        if (x.p == null || x.pes == null) continue;
        var T = x.pes.GetType(); var ta = (bool[])T.GetField("travaA", BF).GetValue(x.pes); float v = (float)T.GetField("vBaseQ", BF).GetValue(x.pes);
        bool susp = (bool)T.GetField("suspenso", BF).GetValue(x.pes);
        string pose = x.emp == null ? "-" : $"pose={x.emp.PoseAtiva} pernas={x.emp.PosePesoPernas:F2}";
        var pe = new[] { x.e.position, x.d.position };
        if (x.tem[0]) {
          for (int k = 0; k < 2; k++) {
            var dxz = new Vector2(pe[k].x - x.ant[k].x, pe[k].z - x.ant[k].z).magnitude; float raizMov = new Vector2(x.p.transform.position.x - x.raiz0[0].x, x.p.transform.position.z - x.raiz0[0].z).magnitude;
            if (dxz > 0.01f && pe[k].y < Mathf.Min(pe[0].y, pe[1].y) + 0.02f && raizMov < 0.005f)
              log.Add($"t={t:F2} {x.p.name} pé {(k == 0 ? "E" : "D")} MOVEU {dxz * 100:F1} cm no quadro (y {pe[k].y:F3}) | trava E={ta[0]} D={ta[1]} passo={x.pes.PassoDeVolta} {pose} clipe={x.p.ClipeReal} v={v:F2} susp={susp}");
          }
        }
        x.ant[0] = pe[0]; x.ant[1] = pe[1]; x.tem[0] = true; x.raiz0[0] = x.p.transform.position;
      }
    };
    Application.onBeforeRender += cb;
    return "gravando " + string.Join(", ", ps.Select(p => p.name));
  }
}

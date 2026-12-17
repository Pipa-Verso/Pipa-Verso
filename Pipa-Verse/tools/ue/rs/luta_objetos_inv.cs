// [09/10/2026] Só leitura (Play): quem segura objeto (Telefonando, Bebendo, Varredor, props na mão, gestos) e estado da briga.
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script {
  public static string Run() {
    if (!UnityEditor.EditorApplication.isPlaying) return "fora do Play";
    var sb = new System.Text.StringBuilder();
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
      var comps = m.GetComponents<MonoBehaviour>().Where(c => c != null).Select(c => c.GetType().Name).ToArray();
      string[] interesse = { "Telefonando", "Bebendo", "Varredor", "VarredorPraca", "RevideNpc", "ReacaoNpc" };
      var tem = comps.Where(n => interesse.Contains(n)).ToList();
      var props = string.Join(",", m.props.Where(p => p != null).Select(p => p.prop + (p.naMao ? "(mao)" : "") + (p.pivot != null && p.pivot.gameObject.activeInHierarchy ? "+vis" : "")));
      var g = m.GetComponent<PipaVerse.GestosNpc>();
      var rv = m.GetComponent<PipaVerse.RevideNpc>(); var re = m.GetComponent<PipaVerse.ReacaoNpc>();
      string fonte = "";
      var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
      if (av != null && av.Raiz != null) { var pc = av.Raiz.GetComponent<PipaVerse.PoseCalculadaGenies>();
        if (pc != null) { var f = typeof(PipaVerse.PoseCalculadaGenies).GetField("jogador", BindingFlags.NonPublic|BindingFlags.Instance).GetValue(pc); fonte = f != null ? f.GetType().Name : "null"; } }
      if (tem.Count == 0 && props == "" && (g == null || g.Atual == PipaVerse.GestosNpc.Gesto.Nenhum)) continue;
      sb.AppendLine($"{m.name} [{string.Join(",", tem)}] props={props} gesto={(g != null ? g.Atual.ToString() : "-")} revide={(rv != null && rv.Ativo ? rv.Estado.ToString() : "-")} reacao={(re != null && re.Ativo ? re.Clipe : "-")} fontePose={fonte} parado={m.Parado}");
    }
    return sb.ToString();
  }
}

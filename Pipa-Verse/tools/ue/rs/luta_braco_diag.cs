// [09/10/2026] Só leitura: NPCs em briga/reação ou com objeto: componentes ligados que mexem no braço e fonte da pose.
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script {
  public static string Run() {
    if (!UnityEditor.EditorApplication.isPlaying) return "fora do Play";
    var sb = new System.Text.StringBuilder(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
      var rv = m.GetComponent<PipaVerse.RevideNpc>(); var re = m.GetComponent<PipaVerse.ReacaoNpc>(); var ob = m.GetComponent<PipaVerse.ObjetosNaBriga>();
      float dist = j != null ? Vector3.Distance(j.transform.position, m.transform.position) : -1;
      if (rv == null && re == null && ob == null && dist > 6) continue;
      var lig = m.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null && c.enabled && c.isActiveAndEnabled).Select(c => c.GetType().Name).Distinct();
      string fonte = "-", pAtiva = "";
      var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
      if (av != null && av.Raiz != null) { var pc = av.Raiz.GetComponent<PipaVerse.PoseCalculadaGenies>();
        if (pc != null) { var f = typeof(PipaVerse.PoseCalculadaGenies).GetField("jogador", BindingFlags.NonPublic|BindingFlags.Instance).GetValue(pc) as PipaVerse.IFontePose; fonte = f != null ? f.GetType().Name : "null"; if (f != null) pAtiva = $"ativa={f.PoseAtiva} clipe={f.PoseClipe} peso={f.PosePeso:0.00} q={f.PoseQuadro:0}"; pAtiva += $" pcEnabled={pc.enabled}"; } }
      sb.AppendLine($"{m.name} d={dist:0.0} revide={(rv!=null&&rv.Ativo?rv.Estado.ToString():"-")} reacao={(re!=null&&re.Ativo?re.Clipe:"-")} cel={(ob!=null?ob.TemCelular.ToString():"-")} fonte={fonte} {pAtiva}");
      sb.AppendLine("   ligados: " + string.Join(",", lig));
    }
    return sb.ToString();
  }
}

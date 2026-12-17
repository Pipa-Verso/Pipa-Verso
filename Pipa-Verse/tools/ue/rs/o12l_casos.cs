// O12L (16/11): no Play — penetração (ComputePenetration) dos achados da varredura contra a caixa do prédio.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new StringBuilder();
  void Caso(string predio, System.Func<Collider, bool> qual) {
    var lg = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).FirstOrDefault(l => l.name == predio); if (lg == null) { sb.Append(predio + " não carregado\n"); return; }
    var bc = lg.GetComponent<BoxCollider>(); sb.Append($"{predio} caixa {bc.bounds.min:F2}..{bc.bounds.max:F2}\n");
    foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(qual)) {
      bool p = Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, bc, bc.transform.position, bc.transform.rotation, out var d, out var dist);
      if (c.bounds.Intersects(bc.bounds)) sb.Append($"  {c.name} pai {c.transform.parent?.name} avô {c.transform.parent?.parent?.name} {c.bounds.center:F2} penetra={p} {dist:F2} m\n"); } }
  Caso("LP_Predio_Q25_101", c => c.name.StartsWith("CnqerP89") || c.GetComponentInParent<PipaVerse.Motorista>() != null || (c.transform.parent && c.transform.parent.name == "Modelo"));
  Caso("LP_sanzio_-_predio", c => c.name.StartsWith("Morador"));
  Caso("LP_Predio_Q20_113", c => c.name.StartsWith("Cao_"));
  return sb.ToString(); } }

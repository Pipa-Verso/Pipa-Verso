using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() { var sb = new StringBuilder(); var t = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Praca/CasaNova_Praca_0533_Praca_Casa1_c4");
    sb.AppendLine($"pos={t.position} rot={t.eulerAngles} fwd={t.forward} right={t.right}");
    var lod = t.GetComponent<LODGroup>(); foreach (var r in lod.GetLODs()[0].renderers) { var b = r.bounds; sb.AppendLine($"R {r.name} x={b.min.x:F2}..{b.max.x:F2} z={b.min.z:F2}..{b.max.z:F2} y={b.min.y:F2}..{b.max.y:F2}"); }
    foreach (var c in t.GetComponentsInChildren<Collider>()) { var b = c.bounds; sb.AppendLine($"C {c.name} x={b.min.x:F2}..{b.max.x:F2} z={b.min.z:F2}..{b.max.z:F2} y={b.min.y:F2}..{b.max.y:F2}"); }
    // pegada no chão: raios a 0.5m de altura horizontais? usa raio de cima em grade dentro da caixa, altura do 1o hit
    return sb.ToString(); } }

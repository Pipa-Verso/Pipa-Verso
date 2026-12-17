// 17/10/2026 (lojas_rodas): só lê — tudo perto da frente da Reelo Skate da Laje Nova e instâncias de AberturasInstanciadas nas frentes
using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var c = new Vector3(-73.5f, 2f, 268.5f);
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
    { var p = t.position; if (Mathf.Abs(p.x - c.x) < 5f && Mathf.Abs(p.z - c.z) < 3f && !t.IsChildOf(GameObject.Find("Lojas_Rodas").transform)) sb.AppendLine($"{t.name} [{t.parent?.name}] {p} comps={string.Join(",", t.GetComponents<Component>().Select(x => x.GetType().Name))}"); }
  foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
    var b = ab.Dados.bytes; int p = 0;
    for (int q = 0; q < ab.Pecas.Length && p < b.Length; q++) { int n = System.BitConverter.ToInt32(b, p); p += 4;
      for (int i = 0; i < n; i++) { var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64;
        foreach (Transform pf in GameObject.Find("Lojas_Rodas").transform) { if (!pf.name.StartsWith("PF_loja")) continue; var l = pf.InverseTransformPoint(pos);
          if (Mathf.Abs(l.x) < 5.5f && l.z > -4.5f && l.z < 4f && l.y > -2f && l.y < 7f) sb.AppendLine($"  instância {ab.name} peça {q} '{ab.Pecas[q].Perto?.name}' em {pf.name} local {l}"); } } } }
  return sb.ToString();
} }

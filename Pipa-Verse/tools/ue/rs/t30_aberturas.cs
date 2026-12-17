using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
// 29/10 T30: SÓ LEITURA — janelas/portas desenhadas por AberturasInstanciadas (.bytes): cada uma tem parede (colisor) a <= 0,6 m? Senão = flutuando.
public static class Script {
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new StringBuilder(); var res = new StringBuilder();
    foreach (var ai in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!ai.Dados) continue; var b = ai.Dados.bytes; int p = 0; int tot = 0, fl = 0;
      for (int q = 0; q < ai.Pecas.Length && p < b.Length; q++) { int n = System.BitConverter.ToInt32(b, p); p += 4;
        var mb = ai.Pecas[q].Perto ? ai.Pecas[q].Perto.bounds : new Bounds(Vector3.zero, Vector3.one);
        for (int i = 0; i < n; i++) { var m = new Matrix4x4(); for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(b, p); p += 4; }
          tot++; var c = m.MultiplyPoint3x4(mb.center); var e = m.lossyScale; float r = Mathf.Max(0.6f, 0.5f * Mathf.Min(Mathf.Abs(e.x * mb.size.x), Mathf.Abs(e.z * mb.size.z)) + 0.4f);
          var cols = Physics.OverlapSphere(c, r, MASK, QueryTriggerInteraction.Ignore);
          if (cols.Length == 0) { fl++; sb.AppendLine($"FLUTUA\t{ai.name}\tpeca{q}={(ai.Pecas[q].Perto ? ai.Pecas[q].Perto.name : "?")}\ti{i}\t({c.x:F2};{c.y:F2};{c.z:F2})"); }
        } }
      res.Append($"{ai.name}: {tot} aberturas, {fl} sem parede; ");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/aberturas_flutuando.txt", res + "\n" + sb);
    return res.ToString();
  }
}

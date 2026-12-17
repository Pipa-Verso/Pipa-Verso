// T04 v4: SÓ LEITURA — peças da AberturasInstanciadas (janelas/portas/vasos por instância) perto do canto NO do telhado da G107 e
// qualquer peça que entre nas caixas de colisor das peças do T04
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new System.Text.StringBuilder(); var caixa = new Bounds(new Vector3(11f, 9.6f, 39f), new Vector3(6f, 2.6f, 5f));
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04"); var cols = raiz.GetComponentsInChildren<BoxCollider>().Select(b => (b.name, b.bounds)).ToList();
    foreach (var a in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
      var bytes = a.Dados.bytes; int p = 0; sb.AppendLine($"{a.name}: dados={AssetDatabase.GetAssetPath(a.Dados)} pecas={a.Pecas.Length} bytes={bytes.Length}");
      for (int q = 0; q < a.Pecas.Length && p < bytes.Length; q++) { int n = System.BitConverter.ToInt32(bytes, p); p += 4; var pc = a.Pecas[q]; var b = pc.Perto ? pc.Perto.bounds : new Bounds(Vector3.zero, Vector3.one);
        for (int i = 0; i < n; i++) { int ini = p; var m = new Matrix4x4(); for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(bytes, p); p += 4; }
          var wb = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero); foreach (var cx in new[] { -1, 1 }) foreach (var cy in new[] { -1, 1 }) foreach (var cz in new[] { -1, 1 }) wb.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(cx, cy, cz))));
          var hit = cols.Where(c => c.bounds.Intersects(wb)).Select(c => c.name).ToList();
          if (wb.Intersects(caixa) || hit.Count > 0) sb.AppendLine($"  peça {q} ({(pc.Perto ? pc.Perto.name : "-")}) inst {i} byte {ini}: pos={((Vector3)m.GetColumn(3)):F3} limites={wb.min:F2}..{wb.max:F2} esc={m.lossyScale:F2} encosta em: {string.Join(",", hit)}"); } }
    }
    return sb.ToString(); } }

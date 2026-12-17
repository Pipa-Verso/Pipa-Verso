// T04 v4: SÓ LEITURA — instâncias da FlorestaReelo (árvores/folhagens desenhadas por instância) que entram na casa G107 ou nas peças do T04
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new System.Text.StringBuilder(); Physics.SyncTransforms();
    var alvo = new List<Bounds> { new Bounds(new Vector3(12f, 6.2f, 34f), new Vector3(6.4f, 6.6f, 14.6f)) };
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04"); foreach (var bc in raiz.GetComponentsInChildren<BoxCollider>()) alvo.Add(bc.bounds);
    foreach (var f in Object.FindObjectsByType<PipaVerse.FlorestaReelo>(FindObjectsSortMode.None)) {
      sb.AppendLine($"FlorestaReelo em {P(f.transform)} matrizes={(f.Matrizes ? AssetDatabase.GetAssetPath(f.Matrizes) : "-")} modelos={f.Modelos.Length}");
      var bytes = f.Matrizes.bytes; int p = 0; int tot = 0;
      for (int q = 0; q < f.Modelos.Length; q++) { int n = System.BitConverter.ToInt32(bytes, p); p += 4; var mo = f.Modelos[q]; var b = mo.Perto ? mo.Perto.bounds : new Bounds(Vector3.zero, Vector3.one * 8);
        for (int i = 0; i < n; i++) { var m = new Matrix4x4(); for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(bytes, p); p += 4; } tot++;
          var wb = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero); foreach (var cx in new[] { -1, 1 }) foreach (var cy in new[] { -1, 1 }) foreach (var cz in new[] { -1, 1 }) wb.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(cx, cy, cz))));
          foreach (var a in alvo) if (a.Intersects(wb)) { sb.AppendLine($"  modelo {q} ({(mo.Perto ? mo.Perto.name : "-")}, soPerto={mo.SoPerto}, semColisor={mo.SemColisor}) inst {i}: pos={((Vector3)m.GetColumn(3)):F2} limites={wb.min:F2}..{wb.max:F2} encosta em {a.min:F1}..{a.max:F1}"); break; } } }
      sb.AppendLine($"  total instâncias {tot}, bytes lidos {p}/{bytes.Length}");
    }
    return sb.ToString(); } }

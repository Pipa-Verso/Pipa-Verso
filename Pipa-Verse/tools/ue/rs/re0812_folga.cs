// [09/12/2026] folga vertical de cada fio (sem 3 m de cada ponta): menor distância até a superfície debaixo dele (telhado, chão, rua).
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var gf = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Fiacao").transform; var lista = new List<(float d, string s)>();
    foreach (Transform f in gf) {
      var v = f.GetComponent<MeshFilter>().sharedMesh.vertices; int n = v.Length / 6; float best = 99; string onde = "";
      for (int k = 3; k < n - 3; k++) {
        var p = f.TransformPoint((v[k * 6] + v[k * 6 + 3]) * 0.5f);
        var h = Physics.RaycastAll(p, Vector3.down, 40f).Where(x => !x.collider.name.StartsWith("RE0812") && !x.collider.isTrigger).OrderBy(x => x.distance).FirstOrDefault();
        if (h.collider != null && h.distance < best) { best = h.distance; onde = $"{h.collider.name} em ({p.x:0.0};{p.z:0.0})"; }
      }
      lista.Add((best, $"{f.name}: {best:0.00} m sobre {onde}"));
    }
    var sb = new StringBuilder("menores folgas verticais:");
    foreach (var x in lista.OrderBy(x => x.d).Take(12)) sb.Append("\n " + x.s);
    sb.Append($"\nfios com folga < 1,2 m: {lista.Count(x => x.d < 1.2f)}; < 4,5 m: {lista.Count(x => x.d < 4.5f)}");
    return sb.ToString();
  }
}

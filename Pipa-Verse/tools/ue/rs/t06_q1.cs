using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = $"play={EditorApplication.isPlaying} ";
  foreach (var a in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    s += $"\n[{a.name} pai={(a.transform.parent?a.transform.parent.name:"-")} dados={(a.Dados?a.Dados.name+" "+a.Dados.bytes.Length:"null")}]";
    var b = a.Dados.bytes; int p=0;
    for (int q=0;q<a.Pecas.Length;q++){ var pc=a.Pecas[q]; int n=System.BitConverter.ToInt32(b,p); p+=4+n*64;
      s += $"\n {q}: n={n} perto={(pc.Perto?pc.Perto.name+" sub"+pc.Perto.subMeshCount+" b"+pc.Perto.bounds.size.ToString("F2"):"-")} mats={string.Join(",",pc.Materiais.Select(m=>m?m.name+"("+m.shader.name+")":"-"))}"; }
  }
  return s; } }

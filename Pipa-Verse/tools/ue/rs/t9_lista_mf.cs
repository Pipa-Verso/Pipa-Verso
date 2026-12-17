// T9: só lê — objetos com submalha Meio_fio* (cidade toda): caminho, malha, asset, data de criação/modificação, quantos usam a mesma malha
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.IO;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var sb = new StringBuilder();
    var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(f => f.sharedMesh && f.GetComponent<MeshRenderer>() && f.GetComponent<MeshRenderer>().sharedMaterials.Any(m => m && m.name.StartsWith("Meio_fio"))).ToList();
    foreach (var g in mfs.GroupBy(f => f.sharedMesh)) {
      var path = AssetDatabase.GetAssetPath(g.Key); string datas = "";
      if (!string.IsNullOrEmpty(path) && File.Exists(Path.GetFullPath(path))) { var fi = new FileInfo(Path.GetFullPath(path)); datas = $"criado {fi.CreationTime:dd/MM HH:mm} mod {fi.LastWriteTime:dd/MM HH:mm} {fi.Length/1024} KB"; }
      sb.AppendLine($"{g.Key.name} v{g.Key.vertexCount} idx={g.Key.indexFormat} readable={g.Key.isReadable} usos={g.Count()} [{path}] {datas} :: {string.Join(" ; ", g.Take(3).Select(f => P(f.transform)))}");
    }
    return sb.ToString();
  }
}

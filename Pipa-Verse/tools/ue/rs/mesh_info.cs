using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("ReeloCityBairros").transform; var s = "";
  foreach (var n in new[]{"Bairro_Centro/Calcada_quadra","Bairro_Arena/Rua_asfalto","Bairro_Praca","Bairro_Parque","Bairro_LajeNova","Bairro_Vila"}) {
    var t = raiz.Find(n); if (!t) { s += n + " não achado\n"; continue; }
    var mrs = t.GetComponentsInChildren<MeshRenderer>(true); var mfs = t.GetComponentsInChildren<MeshFilter>(true);
    int estat = mrs.Count(r => r.isPartOfStaticBatch); long tris = mfs.Where(f => f.sharedMesh).Sum(f => (long)f.sharedMesh.triangles.Length / 3);
    var f0 = mfs.FirstOrDefault(f => f.sharedMesh);
    s += $"{n}: renderers {mrs.Length} staticBatch {estat} tris {tris} ex: {f0?.name} mesh={f0?.sharedMesh?.name} readable={f0?.sharedMesh?.isReadable} cols={t.GetComponentsInChildren<Collider>(true).Length} lossy={t.lossyScale}\n";
  }
  var vila = raiz.Find("Bairro_Vila"); s += "Vila filhos: " + string.Join(",", vila.Cast<Transform>().Take(20).Select(c => c.name)) + "\n";
  return s;
} }

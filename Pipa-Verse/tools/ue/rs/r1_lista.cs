// R1: SÓ LEITURA — objetos com malha na caixa da Laje Nova cujo nome lembra rua/calçada/recorte (filhos diretos de MalhaViaria e Bairro_LajeNova)
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros").transform;
  foreach (var nome in new[] { "MalhaViaria", "Bairro_LajeNova" }) { var p = raiz.Find(nome);
    foreach (Transform t in p) { var r = t.GetComponent<Renderer>(); if (!r) continue; var b = r.bounds;
      if (b.max.x < -215 || b.min.x > 190 || b.max.z < 185 || b.min.z > 560) continue;
      var mf = t.GetComponent<MeshFilter>(); sb.Append($"{nome}/{t.name}\t{t.gameObject.activeSelf}\t{(mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : 0)}\t{b.min.x:F1},{b.min.y:F1},{b.min.z:F1}\t{b.max.x:F1},{b.max.y:F1},{b.max.z:F1}\t{string.Join("|", r.sharedMaterials.Select(m => m ? m.name : "null"))}\n"); } }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/saida/lista_mv_ln.tsv", sb.ToString()); return "ok";
} }

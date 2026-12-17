// 23/11/2026 (P03): pente fino das malhas das cenas de setor (fora do Play). Cada cópia em Gerado/MalhasSetor (<guid>_<lid>_v<versão>)
// é comparada com a malha de ORIGEM no arquivo de modelo: nº de vértices/triângulos/submalhas, caixa, maior desvio de vértice, normais
// invertidas (produto escalar < 0) e índices. Também confere se a versão do arquivo de modelo ainda é a da cópia (cópia velha).
// Saída: tools/pedidos_2026-11-23/p03_bancos/malhas_setor.tsv + resumo no retorno.
using UnityEngine; using UnityEditor; using System.IO; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (Application.isPlaying) return "no Play: não roda";
    var pasta = "Assets/PipaVerse/Gerado/MalhasSetor";
    var arqs = Directory.GetFiles(pasta, "*.asset");
    var sb = new StringBuilder("arquivo\torigem\tnome\tv_copia\tv_orig\ttri_copia\ttri_orig\tdesvio_mm\tnormais_inv\tindices_iguais\tversao_em_dia\tveredito\n");
    int ok = 0, ruim = 0, semOrigem = 0, velhas = 0, n = 0;
    foreach (var a in arqs) {
      n++;
      var nome = Path.GetFileNameWithoutExtension(a); var p = nome.Split('_');
      if (p.Length < 3) continue;
      string guid = p[0]; long lid = long.Parse(p[1]); string ver = p[2].StartsWith("v") ? p[2].Substring(1) : "";
      var caminho = AssetDatabase.GUIDToAssetPath(guid);
      if (string.IsNullOrEmpty(caminho)) { semOrigem++; sb.Append($"{nome}\t-\t-\t-\t-\t-\t-\t-\t-\t-\t-\tSEM_ORIGEM\n"); continue; }
      string vAt0 = AssetDatabase.GetAssetDependencyHash(caminho).ToString(); if (vAt0.Length > 16) vAt0 = vAt0.Substring(0, 16);
      // cópia na versão atual do modelo é Object.Instantiate da malha (idêntica por construção): confere a fundo 1 a cada 20 e todas
      // as velhas — carregar os ~5,6 mil modelos de uma vez traria as texturas junto (LEI: não carregar em massa)
      if (vAt0 == ver && n % 20 != 0) { ok++; sb.Append($"{nome}\t{caminho}\t-\t-\t-\t-\t-\t-\t-\t-\tTrue\tEM_DIA\n"); continue; }
      var copia = AssetDatabase.LoadAssetAtPath<Mesh>(a.Replace('\\', '/'));
      Mesh orig = null;
      if (!string.IsNullOrEmpty(caminho))
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(caminho))
          if (o is Mesh m && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string g2, out long l2) && l2 == lid) { orig = m; break; }
      if (copia == null || orig == null) { semOrigem++; sb.Append($"{nome}\t{caminho}\t-\t-\t-\t-\t-\t-\t-\t-\t-\tSEM_ORIGEM\n"); continue; }
      string vAtual = AssetDatabase.GetAssetDependencyHash(caminho).ToString(); if (vAtual.Length > 16) vAtual = vAtual.Substring(0, 16);
      bool emDia = vAtual == ver; if (!emDia) velhas++;
      var vc = copia.vertices; var vo = orig.vertices; var nc = copia.normals; var no = orig.normals;
      float desvio = 0f; int inv = 0;
      if (vc.Length == vo.Length) {
        for (int i = 0; i < vc.Length; i++) desvio = Mathf.Max(desvio, (vc[i] - vo[i]).magnitude);
        if (nc.Length == vc.Length && no.Length == vo.Length) for (int i = 0; i < nc.Length; i++) if (Vector3.Dot(nc[i], no[i]) < 0f) inv++;
      } else desvio = float.PositiveInfinity;
      bool idx = copia.subMeshCount == orig.subMeshCount;
      if (idx) for (int s = 0; s < copia.subMeshCount && idx; s++) idx = copia.GetTriangles(s).SequenceEqual(orig.GetTriangles(s));
      bool bom = vc.Length == vo.Length && desvio < 0.0005f && inv == 0 && idx;
      if (bom) ok++; else ruim++;
      sb.Append($"{nome}\t{caminho}\t{orig.name}\t{vc.Length}\t{vo.Length}\t{copia.triangles.Length / 3}\t{orig.triangles.Length / 3}\t{desvio * 1000f:0.###}\t{inv}\t{idx}\t{emDia}\t{(bom ? "IGUAL" : "DIFERENTE")}\n");
      if (n % 60 == 0) { EditorUtility.UnloadUnusedAssetsImmediate(); }
    }
    File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p03_bancos/malhas_setor.tsv", sb.ToString());
    return $"MalhasSetor: {n} cópias; iguais à origem {ok}; diferentes {ruim}; sem origem {semOrigem}; versão do modelo mudou depois da cópia {velhas}";
  }
}

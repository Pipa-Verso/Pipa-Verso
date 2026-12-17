// [19/10/2026] Eduardo: "esqueceu de remover as janelas dos edifícios que foram substituídos". As janelas/portas/vasos dos
// Predio_Q* não são objetos: são matrizes no TextAsset Dados do AberturasInstanciadas (desenho por instância). Tira as
// matrizes cuja posição cai dentro da caixa de um dos 95 lotes trocados (tools/predios_centro/lotes_trocados.txt, +0,7 m em
// x/z, −0,5..+1,5 m em y). Cópia do .bytes em Backups antes. Não mexe na cena (só no arquivo de dados).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var I = System.Globalization.CultureInfo.InvariantCulture;
    var lotes = System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/predios_centro/lotes_trocados.txt").Where(l => l.Contains("|")).Select(l => { var a = l.Split('|'); var b = new Bounds(); b.SetMinMax(new Vector3(float.Parse(a[1], I) - 0.7f, float.Parse(a[2], I) - 0.5f, float.Parse(a[3], I) - 0.7f), new Vector3(float.Parse(a[4], I) + 0.7f, float.Parse(a[5], I) + 1.5f, float.Parse(a[6], I) + 0.7f)); return b; }).ToList();
    var log = new System.Text.StringBuilder();
    foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!ab.Dados) continue;
      var caminho = AssetDatabase.GetAssetPath(ab.Dados); var b = ab.Dados.bytes; int p = 0;
      var saida = new List<byte>(); int tot = 0, tirados = 0;
      for (int q = 0; q < ab.Pecas.Length && p < b.Length; q++) {
        int n = System.BitConverter.ToInt32(b, p); p += 4;
        var ficam = new List<byte[]>();
        for (int i = 0; i < n; i++) {
          var bloco = new byte[64]; System.Array.Copy(b, p, bloco, 0, 64); p += 64; tot++;
          var pos = new Vector3(System.BitConverter.ToSingle(bloco, 3 * 4), System.BitConverter.ToSingle(bloco, 7 * 4), System.BitConverter.ToSingle(bloco, 11 * 4));
          if (lotes.Any(l => l.Contains(pos))) { tirados++; continue; }
          ficam.Add(bloco);
        }
        saida.AddRange(System.BitConverter.GetBytes(ficam.Count)); foreach (var f in ficam) saida.AddRange(f);
      }
      if (p < b.Length) { var resto = new byte[b.Length - p]; System.Array.Copy(b, p, resto, 0, resto.Length); saida.AddRange(resto); }
      var cheio = System.IO.Path.GetFullPath(caminho);
      var bk = "D:/Pipa Verse/Pipa-Verse/Backups/" + System.IO.Path.GetFileName(caminho) + ".antes_predios_1910";
      if (!System.IO.File.Exists(bk)) System.IO.File.Copy(cheio, bk);
      if (tirados > 0) { System.IO.File.WriteAllBytes(cheio, saida.ToArray()); AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceUpdate); ab.Carregar(); }
      log.Append($"{ab.name} ({caminho}): {tirados} de {tot} peças tiradas; ");
    }
    return log.Length > 0 ? log.ToString() : "nenhum AberturasInstanciadas na cena";
  }
}

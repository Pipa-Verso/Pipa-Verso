// T6 pedido 12/12b (pipas novas): roda FORA do Play, com a trava. Os 45 arquivos (Lote2/*P40_*) e o catalogo.json já copiados pelo bash.
// 1) Refresh; 2) o TextureImporter de cada PNG nova recebe os MESMOS ajustes de uma PNG do lote 2 já no jogo (máx. 2048, compressão,
// mipmaps, sem streaming, nPOT); 3) reimporta os .gltf; 4) confere: prefab carrega de Resources, textura certa no material,
// formato comprimido, lado ≤ 2048, escala do nó, e o catálogo com 296 pipas. Não grava cena.
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Text;
public static class Script {
  const string PASTA = "Assets/PipaVerse/Resources/PipasModelos/Lote2/";
  const string REF = PASTA + "Pipa Charuto Pop Art Vermelha e Ciano-28.png";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    AssetDatabase.Refresh();
    var refImp = (TextureImporter)AssetImporter.GetAtPath(REF);
    if (refImp == null) return "ERRO: sem a PNG de referência";
    var st = new TextureImporterSettings(); refImp.ReadTextureSettings(st);
    var pngs = Directory.GetFiles(PASTA, "*-P40_*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToArray();
    var sb = new StringBuilder($"{pngs.Length} png\n");
    foreach (var p in pngs) {
      var ti = (TextureImporter)AssetImporter.GetAtPath(p);
      ti.SetTextureSettings(st);
      ti.maxTextureSize = refImp.maxTextureSize; ti.textureCompression = refImp.textureCompression; ti.compressionQuality = refImp.compressionQuality;
      ti.crunchedCompression = refImp.crunchedCompression; ti.streamingMipmaps = refImp.streamingMipmaps; ti.isReadable = refImp.isReadable;
      foreach (var plat in new[] { "Standalone", "Android", "WebGL", "iOS" }) {
        var ps = refImp.GetPlatformTextureSettings(plat); ps.name = plat; ti.SetPlatformTextureSettings(ps);
      }
      ti.SaveAndReimport();
    }
    foreach (var g in Directory.GetFiles(PASTA, "*-P40_*.gltf")) AssetDatabase.ImportAsset(g.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
    int ok = 0;
    foreach (var p in pngs) {
      string nome = Path.GetFileNameWithoutExtension(p);
      var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
      var pf = Resources.Load<GameObject>("PipasModelos/Lote2/" + nome);
      var r = pf != null ? pf.GetComponentInChildren<Renderer>(true) : null;
      var mt = r != null ? r.sharedMaterial.mainTexture : null;
      var ti = (TextureImporter)AssetImporter.GetAtPath(p);
      bool certo = pf != null && r != null && mt == tex && tex != null && tex.width <= 2048 && tex.height <= 2048 && ti.textureCompression != TextureImporterCompression.Uncompressed
                   && !ti.streamingMipmaps && ti.mipmapEnabled && r.transform != pf.transform && pf.transform.localScale == Vector3.one;
      if (certo) ok++;
      sb.Append($"{(certo ? "OK " : "FALHA ")}{nome} | prefab={(pf != null)} tex={(tex != null ? tex.width + "x" + tex.height + " " + tex.format : "null")} mat.tex={(mt != null ? mt.name : "null")} " +
                $"raiz={(pf != null ? pf.transform.localScale.ToString("F4") : "-")} vela({(r != null ? r.name : "-")}) escala={(r != null ? r.transform.localScale.ToString("F4") : "-")} filho={(r != null && r.transform != pf.transform)} max={ti.maxTextureSize} compr={ti.textureCompression} stream={ti.streamingMipmaps}\n");
    }
    var cat = Resources.Load<TextAsset>("PipasModelos/catalogo");
    int n = cat != null ? Newtonsoft.Json.Linq.JObject.Parse(cat.text)["pipas"].Count() : -1;
    return $"T6 aplicado: {ok}/{pngs.Length} ok | catalogo.json = {n} pipas\n" + sb;
  }
}

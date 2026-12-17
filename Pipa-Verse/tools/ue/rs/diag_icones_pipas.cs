using UnityEngine; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Text;
// 19/10/2026: diagnóstico dos ícones da Reelo Pipas (cartões vazios): abre a loja, espera os ícones e mede cada RenderTexture
// (pixels com alfa, cor média) e o que a vitrine monta (renderers, camada, LODGroup). Estado só em memória.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_detalhe_lojas/";
    var rel = new StringBuilder();
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
      if (inv.Aberto) inv.Fechar();
      inv.modoCena = false; inv.Abrir("pipas"); yield return Esperar(5f);
      var vit = (PipaVerse.Demo.VitrinePrevia)G(inv, "vitrine");
      var icones = (IDictionary)G(vit, "icones");
      var itens = (IList)M(inv, "Itens");
      rel.AppendLine($"itens {itens.Count}, ícones no cache {icones.Count}, gerando {G(vit, "gerando")}");
      int k = 0;
      foreach (var o in itens) {
        var it = (PipaVerse.Demo.Catalogo.Item)o; if (k++ > 12) break;
        string info = "sem ícone";
        if (icones.Contains(it.id)) {
          var rt = (RenderTexture)icones[it.id];
          var prev = RenderTexture.active; RenderTexture.active = rt;
          var tx = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); tx.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tx.Apply();
          RenderTexture.active = prev;
          int vis = 0; Color soma = Color.clear;
          foreach (var p in tx.GetPixels()) if (p.a > 0.05f) { vis++; soma += p; }
          info = $"pixels visíveis {vis}/{rt.width * rt.height}, cor média {(vis > 0 ? soma / vis : Color.clear)}";
          if (k <= 3) System.IO.File.WriteAllBytes(D + $"diag_icone_{k}.png", tx.EncodeToPNG());
          Object.Destroy(tx);
        }
        // o que a vitrine monta para este item
        var g = (GameObject)M(vit, "Criar", it);
        string mont = "Criar = null";
        if (g != null) {
          var rs = g.GetComponentsInChildren<Renderer>(true); var lod = g.GetComponentInChildren<LODGroup>(true);
          var mats = new HashSet<string>(); foreach (var r in rs) foreach (var m in r.sharedMaterials) if (m) mats.Add(m.shader.name + (m.HasProperty("_Surface") ? " surf" + m.GetFloat("_Surface") : ""));
          mont = $"{rs.Length} renderers, camada {g.layer}, LOD {(lod ? lod.lodCount.ToString() : "-")}, shaders [{string.Join("; ", mats)}]";
          Object.Destroy(g);
        }
        rel.AppendLine($"{it.nome} ({it.tipo}/{it.oferta}): {info} | {mont}");
      }
      inv.Fechar();
      System.IO.File.WriteAllText(D + "diag_icones.txt", rel.ToString());
    }
    jogo.StartCoroutine(Rot()); return "diag iniciado";
  }
}

// 31/10/2026 — conferência SEM Play das abas Masculino/Feminino (ordem do Eduardo) na Reelo Wear (loja) e no guarda-roupa
// (criação de personagem): monta as mesmas listas que o jogo monta (mesmos filtros: Publico.NaAba, noCatalogo, precoLoja,
// tipos bone/bag/roupa/peca, categorias da CriacaoGenies lidas por reflexão) e conta peças por aba e por categoria; acusa peça
// faltando (manifesto x catálogo), repetida, sem aba, em categoria sem botão, e arquivos que não existem. NÃO carrega peça,
// material nem textura (só o índice do catálogo e os arquivos/dependências pelo AssetDatabase) — LEI de 28/10.
// Saída também em tools/roupas/unity/conferencia_abas.txt.
using UnityEngine; using UnityEditor; using System; using System.IO; using System.Linq; using System.Text; using System.Reflection; using System.Collections.Generic;
using Newtonsoft.Json.Linq; using PipaVerse.AvatarProprio; using PipaVerse.Demo;
public static class Script {
  const string T = "D:/Pipa Verse/Pipa-Verse/";
  const string Proj = T + "PipaVerse-Unity63/";
  const string Raiz = "Assets/PipaVerse/AvatarProprio/ReeloWear";
  static readonly string[] Mapas = { "AlbedoTransparency", "Normal", "MetallicSmoothness" };

  public static string Run() {
    var sb = new StringBuilder($"Conferência das abas Masculino/Feminino — {DateTime.Now:dd/MM/yyyy HH:mm}\n");
    var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
    int problemas = 0;
    void Erro(string s) { problemas++; sb.Append("  ERRO " + s + "\n"); }

    // ---------------------------------------------------------------- índice: repetidas e arquivos
    var repetidas = cat.entradas.Where(e => e != null).GroupBy(e => e.id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
    foreach (var r in repetidas) Erro("entrada repetida no catálogo: " + r);
    foreach (var e in cat.entradas)
      if (e != null && e.tipo != TipoPeca.Base && !File.Exists(Proj + "Assets/PipaVerse/Resources/" + e.caminho + ".asset")) Erro("arquivo da peça não existe: " + e.caminho);

    // ---------------------------------------------------------------- manifestos (peças novas)
    var meninos = JArray.Parse(File.ReadAllText(T + "tools/roupas/unity/pecas.json"));
    var meninas = JArray.Parse(File.ReadAllText(T + "tools/roupas/unity/pecas_meninas.json"));
    int novasOk = 0, novasTotal = 0;
    foreach (var (lista, pub, ext) in new[] { (meninos, PublicoPeca.Masculino, ".png"), (meninas, PublicoPeca.Feminino, ".jpg") })
      foreach (JObject p in lista) {
        novasTotal++;
        string o = (string)p["objeto"], id = "ReeloWear/" + o; var e = cat.Entrada(id);
        if (e == null) { Erro("peça nova fora do catálogo: " + id); continue; }
        int antes = problemas;
        if (e.publico != pub) Erro($"{id}: público {e.publico} (esperado {pub})");
        bool guarda = (bool)p["guarda"]; int preco = (int)p["preco"];
        if (e.noCatalogo != guarda) Erro($"{id}: guarda-roupa {e.noCatalogo} (manifesto {guarda})");
        int precoEsp = pub == PublicoPeca.Feminino && guarda ? 0 : preco;
        if (e.precoLoja != precoEsp) Erro($"{id}: preço {e.precoLoja} (manifesto {precoEsp})");
        if (e.categoria != (string)p["categoria"]) Erro($"{id}: categoria {e.categoria} (manifesto {p["categoria"]})");
        // arquivos: peça, malhas F/M, material e 3 texturas por objeto, ícone (dependências, sem carregar)
        var arq = "Assets/PipaVerse/Resources/" + e.caminho + ".asset";
        var deps = new HashSet<string>(AssetDatabase.GetDependencies(arq, true));
        var objetos = p["objetos"] != null ? p["objetos"].Select(x => (string)x).ToList() : new List<string> { o };
        foreach (var ob in objetos) {
          foreach (var s in new[] { "F", "M" }) { var mp = Raiz + "/Malhas/" + ob + "_" + s + ".asset"; if (!deps.Contains(mp) || !File.Exists(Proj + mp)) Erro($"{id}: malha {ob}_{s}"); }
          var mat = Raiz + "/Materiais/" + ob + ".mat"; if (!deps.Contains(mat) || !File.Exists(Proj + mat)) Erro($"{id}: material {ob}");
          foreach (var m in Mapas) { var tx = Raiz + "/Texturas/" + ob + "_" + m + ".png"; if (!deps.Contains(tx) || !File.Exists(Proj + tx) || !File.Exists(Proj + tx + ".meta")) Erro($"{id}: textura {ob}_{m}"); }
        }
        var ic = Raiz + "/Icones/" + o + ext; if (!deps.Contains(ic) || !File.Exists(Proj + ic)) Erro($"{id}: ícone");
        if (problemas == antes) novasOk++;
      }
    sb.Insert(0, ""); sb.Append($"peças novas no catálogo e com todos os arquivos: {novasOk}/{novasTotal} (meninos {meninos.Count}, meninas {meninas.Count})\n");

    // ---------------------------------------------------------------- GUARDA-ROUPA (CriacaoGenies: Lista(Roupa, categoria) com noCatalogo)
    var ordem = (string[])typeof(CriacaoGenies).GetField("OrdemCategorias", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    var roupasGuarda = cat.entradas.Where(e => e != null && e.tipo == TipoPeca.Roupa && e.noCatalogo).ToList();
    foreach (var e in roupasGuarda) if (Array.IndexOf(ordem, e.categoria) < 0) Erro($"guarda-roupa: categoria sem botão ({e.categoria}): {e.id}");
    sb.Append($"\nGUARDA-ROUPA (criação de personagem) — {roupasGuarda.Count} roupas no catálogo; categorias: {string.Join(", ", ordem)}\n");
    foreach (var masc in new[] { true, false }) {
      var na = roupasGuarda.Where(e => Publico.NaAba(e.publico, masc)).ToList();
      sb.Append($"  aba {(masc ? "Masculino" : "Feminino")}: {na.Count} peças (exclusivas {na.Count(e => e.publico != PublicoPeca.Unissex)}, unissex {na.Count(e => e.publico == PublicoPeca.Unissex)})\n    ");
      sb.Append(string.Join(" · ", ordem.Select(c => (c, n: na.Count(e => e.categoria == c))).Where(x => x.n > 0).Select(x => $"{x.c} {x.n}")) + "\n");
      if (na.GroupBy(e => e.id).Any(g => g.Count() > 1)) Erro("guarda-roupa: peça repetida na aba");
    }
    var semAbaG = roupasGuarda.Where(e => !Publico.NaAba(e.publico, true) && !Publico.NaAba(e.publico, false)).ToList();
    foreach (var e in semAbaG) Erro("guarda-roupa: peça em nenhuma aba: " + e.id);
    var novasGuarda = roupasGuarda.Where(e => e.id.StartsWith("ReeloWear/")).ToList();
    sb.Append($"  coleções novas no guarda-roupa: {novasGuarda.Count} (meninos {novasGuarda.Count(e => e.publico == PublicoPeca.Masculino)}, meninas {novasGuarda.Count(e => e.publico == PublicoPeca.Feminino)})\n");

    // ---------------------------------------------------------------- LOJA (Reelo Wear: Inventario.Itens com modoLoja "roupas")
    var itensLoja = new List<(string id, string nome, string tipo, string cat, PublicoPeca pub)>();
    foreach (var it in Catalogo.Itens)
      if (it.tipo == "bone" || it.tipo == "bag") itensLoja.Add((it.id, it.nome, it.tipo, it.tipo == "bone" ? "Boné antigo" : "Bag", it.publico));
    // roupas antigas (RoupasGenies): os ids da cena aberta (Jogo.roupasGenies), com a MESMA regra do jogo (EstadoDemo.PublicoRoupaLoja)
    var regra = typeof(Catalogo).GetMethod("PublicoRoupaLoja", BindingFlags.NonPublic | BindingFlags.Static);
    var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (jogo != null && regra != null) {
      foreach (var d in jogo.roupasGenies)
        if (d != null) itensLoja.Add((d.id, d.nome, "roupa", "Antiga " + d.parte, (PublicoPeca)regra.Invoke(null, new object[] { d.id, d.parte })));
    } else Erro("loja: sem o Jogo na cena aberta ou sem a regra PublicoRoupaLoja (roupas antigas não contadas)");
    foreach (var e in cat.entradas) if (e != null && e.precoLoja > 0) itensLoja.Add((e.id, e.nome, "peca", e.categoria, e.publico));
    foreach (var g in itensLoja.GroupBy(x => x.id).Where(g => g.Count() > 1)) Erro("loja: item repetido " + g.Key);
    sb.Append($"\nLOJA (Reelo Wear) — {itensLoja.Count} itens ({itensLoja.Count(x => x.tipo == "peca")} peças novas, {itensLoja.Count(x => x.tipo == "roupa")} roupas antigas, {itensLoja.Count(x => x.tipo == "bone")} bonés antigos, {itensLoja.Count(x => x.tipo == "bag")} bags)\n");
    foreach (var masc in new[] { true, false }) {
      var na = itensLoja.Where(x => Publico.NaAba(x.pub, masc)).ToList();
      sb.Append($"  aba {(masc ? "Masculino" : "Feminino")}: {na.Count} itens (exclusivos {na.Count(x => x.pub != PublicoPeca.Unissex)}, unissex {na.Count(x => x.pub == PublicoPeca.Unissex)})\n    ");
      sb.Append(string.Join(" · ", na.GroupBy(x => x.cat).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}")) + "\n");
    }
    foreach (var x in itensLoja.Where(x => !Publico.NaAba(x.pub, true) && !Publico.NaAba(x.pub, false))) Erro("loja: item em nenhuma aba: " + x.id);
    // peças novas à venda que faltam na loja
    foreach (var (lista, pub) in new[] { (meninos, PublicoPeca.Masculino), (meninas, PublicoPeca.Feminino) })
      foreach (JObject p in lista) {
        bool venda = pub == PublicoPeca.Masculino ? (int)p["preco"] > 0 : !(bool)p["guarda"];
        if (venda && !itensLoja.Any(x => x.id == "ReeloWear/" + (string)p["objeto"])) Erro("loja: falta " + p["objeto"]);
      }

    sb.Append($"\nPROBLEMAS: {problemas}\n");
    File.WriteAllText(T + "tools/roupas/unity/conferencia_abas.txt", sb.ToString());
    return sb.ToString();
  }
}

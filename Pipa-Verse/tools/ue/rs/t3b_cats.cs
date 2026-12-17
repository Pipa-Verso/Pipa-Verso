// T3 (13/12): categoria/preço das peças de uma ficha (ARG = ids separados por vírgula) e quantas grátis existem na mesma categoria.
using System.Linq; public static class Script { public static string Run() {
  var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia; var s = new System.Text.StringBuilder();
  foreach (var id in "@ARG@".Split(',')) { var e = cat.Entrada(id); if (e == null) { s.Append(id).Append("=fora; "); continue; }
    var g = cat.entradas.Where(x => x != null && x.categoria == e.categoria && x.precoLoja <= 0).ToList();
    s.Append($"{id}: cat={e.categoria} preco={e.precoLoja} pub={e.publico} noCat={e.noCatalogo} | gratis={g.Count} noCat={g.Count(x => x.noCatalogo)} ex={string.Join("/", g.Take(3).Select(x => x.id + (x.noCatalogo ? "" : "*")))}; "); }
  return s.ToString(); } }

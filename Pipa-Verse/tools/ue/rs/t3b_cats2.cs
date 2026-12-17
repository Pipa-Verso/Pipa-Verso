// T3 (13/12): por categoria do catálogo: total, grátis no guarda-roupa (noCatalogo, preço 0) e pagas.
using System.Linq; public static class Script { public static string Run() {
  var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
  return string.Join("; ", cat.entradas.Where(x => x != null).GroupBy(x => x.categoria).Select(g => $"{g.Key}:{g.Count()} gr={g.Count(x => x.noCatalogo && x.precoLoja <= 0)} pg={g.Count(x => x.precoLoja > 0)}")); } }

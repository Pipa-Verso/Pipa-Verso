// 16/10/2026: diagnóstico dos traços (controles deslizantes da criação): quantos ajustes de osso cada traço tem e de quanto.
using System.Linq; using UnityEngine;
public static class Script { public static string Run() {
  var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
  if (cat == null) return "sem catálogo";
  var sb = new System.Text.StringBuilder($"atributos={cat.atributos.Count} corpos={cat.corpos.Count} | ");
  foreach (var a in cat.atributos) {
    float mp = a.mais.Count > 0 ? a.mais.Max(x => x.posicao.magnitude) : 0, ms = a.mais.Count > 0 ? a.mais.Max(x => (x.escala).magnitude) : 0;
    sb.Append($"{a.id}: -{a.menos.Count}/+{a.mais.Count} pos{mp:F3} esc{ms:F3} [{string.Join(",", a.mais.Take(3).Select(x => x.osso))}]; ");
  }
  return sb.ToString(); } }

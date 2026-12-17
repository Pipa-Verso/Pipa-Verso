// 29/10 corpos menino/menina: confere se dá para tirar a pose de ligação de TODAS as juntas a partir das bindposes do corpo base
// (junta = osso Bind filho × inverso do local do Bind) e se a cadeia bate (posição local do filho no espaço do pai de ligação).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    var cat = CatalogoAvatar.Instancia;
    var esq = cat.esqueleto;
    var tr = esq.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.name, t => t);
    var W = new Dictionary<string, Matrix4x4>();
    foreach (var id in new[] { MontadorAvatar.IdBaseFeminina, MontadorAvatar.IdMasculino }) {
      var p = cat.Peca(id);
      foreach (var lista in new[] { p.partes, p.partesMasculino })
        foreach (var pa in lista) { var bp = pa.malha.bindposes; for (int i = 0; i < pa.ossos.Length; i++) { var w = bp[i].inverse; if (W.TryGetValue(pa.ossos[i], out var w0)) { float d = (w0.GetColumn(3) - w.GetColumn(3)).magnitude; if (d > 1e-4f) sb.Append($"bind diferente {pa.ossos[i]} {id} {d*1000:F2}mm\n"); } else W[pa.ossos[i]] = w; } }
    }
    sb.Append($"ossos com bindpose: {W.Count}; transforms no esqueleto: {tr.Count}\n");
    // juntas a partir do filho Bind
    var J = new Dictionary<string, Matrix4x4>(W);
    foreach (var kv in W) { var t = tr.ContainsKey(kv.Key) ? tr[kv.Key] : null; if (t == null || t.parent == null) continue;
      var L = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale); var wp = kv.Value * L.inverse;
      if (J.TryGetValue(t.parent.name, out var ja)) { if (!W.ContainsKey(t.parent.name)) { float d = (ja.GetColumn(3) - wp.GetColumn(3)).magnitude; if (d > 1e-4f) sb.Append($"junta {t.parent.name}: dois Bind discordam {d*1000:F2}mm\n"); } }
      else J[t.parent.name] = wp; }
    // cadeia: filho previsto pelo pai
    int ok = 0, ruim = 0; float pior = 0; string qual = "";
    foreach (var t in tr.Values) { if (t.parent == null || !J.ContainsKey(t.name) || !J.ContainsKey(t.parent.name)) continue;
      var prev = J[t.parent.name].MultiplyPoint3x4(t.localPosition); float d = (prev - (Vector3)J[t.name].GetColumn(3)).magnitude;
      if (d < 0.5e-3f) ok++; else { ruim++; if (d > pior) { pior = d; qual = t.name; } } }
    sb.Append($"cadeia: {ok} batem, {ruim} não (pior {pior*1000:F2} mm em {qual})\n");
    var sem = tr.Keys.Where(n => !J.ContainsKey(n)).ToList(); sb.Append($"sem pose de ligação ({sem.Count}): {string.Join(",", sem)}\n");
    foreach (var n in new[] { "LeftArmTwist1Bind", "LeftHandBind", "LeftFootBind", "LeftArm", "LeftHand", "Hips", "Head" }) if (J.ContainsKey(n)) sb.Append($"{n} {(Vector3)J[n].GetColumn(3):F3}\n");
    return sb.ToString();
  }
}

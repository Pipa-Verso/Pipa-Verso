// 23/11/2026 (P09): pontos dos GATOS e das GALINHAS (Resources/Animais/gatos_pontos.json e galinhas_pontos.json, de 08/10, ANTES da troca das
// casas da Vila pela O12I) conferidos contra a cena de hoje. FORA DO PLAY, cena ReeloCity aberta (editor). @ARG@ =
//   "medir"  SÓ LÊ. Para cada ponto: as superfícies embaixo (raio de y+30 a y−30), a mais perto da altura do ponto, a folga
//            ponto − superfície, teto logo acima (dentro de casa?), e se o ponto está DENTRO de um colisor. Grava medidas/pontos_bichos.txt.
//   "gerar"  escreve medidas/gatos_pontos_novo.json e galinhas_pontos_novo.json (mesmo formato): cada ponto vai para a superfície
//            ANDÁVEL e ABERTA (sem teto a menos de 1,6 m, normal ≤ 30°, fora de colisor) mais perto da altura antiga no mesmo x,z; se
//            não houver a ±0,6 m (laje sumiu/mudou), procura num anel de até 3 m a superfície aberta mais perto da altura antiga.
//            NÃO grava no Assets; a troca do Resources é feita na vez do P09 (com a trava), copiando estes dois arquivos.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/medidas/";
  static readonly int MASC = PipaVerse.Tri.MascaraCenario & ~(1 << 13);
  static System.Globalization.CultureInfo CI = System.Globalization.CultureInfo.InvariantCulture;

  public class Ponto { public string cor, bairro; public float x, y, z; }
  public class Gatos { public Ponto[] gatos; }
  public class Terreiro { public string bairro; public float x, y, z; public int galinhas; }
  public class Galinhas { public Terreiro[] terreiros; }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var gt = Newtonsoft.Json.JsonConvert.DeserializeObject<Gatos>(Resources.Load<TextAsset>("Animais/gatos_pontos").text);
    var gl = Newtonsoft.Json.JsonConvert.DeserializeObject<Galinhas>(Resources.Load<TextAsset>("Animais/galinhas_pontos").text);
    var sb = new StringBuilder(); System.IO.Directory.CreateDirectory(pasta);
    sb.AppendLine("P09 pontos de gatos/galinhas (08/10) × cena de hoje. folga = ponto − superfície mais perto da altura (m); 'aberta' = sem teto a 1,6 m");
    sb.AppendLine("bicho bairro | x y z | superfície mais perto: folga, colisor, aberta | dentro de colisor | -> novo y (dy)");
    int ruins = 0; bool gerar = ARG == "gerar";
    foreach (var p in gt.gatos) { var (ln, ny, ruim) = Um("gato " + p.cor, p.bairro, new Vector3(p.x, p.y, p.z)); sb.AppendLine(ln); if (ruim) ruins++; if (gerar && !float.IsNaN(ny.y)) { p.x = ny.x; p.y = ny.y; p.z = ny.z; } }
    foreach (var t in gl.terreiros) { var (ln, ny, ruim) = Um("galinhas x" + t.galinhas, t.bairro, new Vector3(t.x, t.y, t.z)); sb.AppendLine(ln); if (ruim) ruins++; if (gerar && !float.IsNaN(ny.y)) { t.x = ny.x; t.y = ny.y; t.z = ny.z; } }
    sb.AppendLine($"pontos fora (|folga| > 2 cm, sem superfície, dentro de colisor ou com teto): {ruins} de {gt.gatos.Length + gl.terreiros.Length}");
    System.IO.File.WriteAllText(pasta + "pontos_bichos.txt", sb.ToString());
    if (gerar) {
      System.IO.File.WriteAllText(pasta + "gatos_pontos_novo.json", Newtonsoft.Json.JsonConvert.SerializeObject(gt));
      System.IO.File.WriteAllText(pasta + "galinhas_pontos_novo.json", Newtonsoft.Json.JsonConvert.SerializeObject(gl, Newtonsoft.Json.Formatting.Indented));
    }
    return sb.ToString();
  }

  static bool Aberta(RaycastHit h) =>
      Vector3.Angle(h.normal, Vector3.up) <= 30f &&
      !Physics.Raycast(h.point + Vector3.up * 0.05f, Vector3.up, 1.6f, MASC, QueryTriggerInteraction.Ignore) &&
      !Physics.CheckSphere(h.point + Vector3.up * 0.25f, 0.12f, MASC, QueryTriggerInteraction.Ignore);

  static List<RaycastHit> Sup(Vector3 xz, float y0) =>
      Physics.RaycastAll(new Vector3(xz.x, y0 + 30f, xz.z), Vector3.down, 60f, MASC, QueryTriggerInteraction.Ignore).Where(h => h.normal.y > 0.5f).ToList();

  static (string, Vector3, bool) Um(string quem, string bairro, Vector3 p) {
    var hs = Sup(p, p.y);
    bool dentro = Physics.CheckSphere(p + Vector3.up * 0.25f, 0.12f, MASC, QueryTriggerInteraction.Ignore);
    string sup = "SEM SUPERFÍCIE"; bool ruim = true;
    if (hs.Count > 0) {
      var h = hs.OrderBy(x => Mathf.Abs(x.point.y - p.y)).First(); float f = p.y - h.point.y; bool ab = Aberta(h);
      sup = $"{f:F3}, {h.collider.name}, {(ab ? "aberta" : "COM TETO/OBSTRUÍDA")}"; ruim = Mathf.Abs(f) > 0.02f || !ab || dentro;
    }
    // novo ponto: aberta e mais perto da altura antiga, no mesmo x,z; senão anel de até 3 m
    Vector3 novo = new Vector3(float.NaN, float.NaN, float.NaN);
    var cand = hs.Where(Aberta).OrderBy(x => Mathf.Abs(x.point.y - p.y)).ToList();
    if (cand.Count > 0 && Mathf.Abs(cand[0].point.y - p.y) <= 0.6f) novo = cand[0].point;
    else {
      float melhor = float.MaxValue;
      for (float r = 0.5f; r <= 3.01f; r += 0.5f)
        for (int k = 0; k < 16; k++) {
          var q = p + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * r;
          foreach (var h in Sup(q, p.y).Where(Aberta)) { float c = Mathf.Abs(h.point.y - p.y) + r * 0.1f; if (c < melhor) { melhor = c; novo = h.point; } }
        }
    }
    string dn = float.IsNaN(novo.y) ? "-> SEM LUGAR ABERTO a 3 m" : $"-> {novo.x:F2} {novo.y:F3} {novo.z:F2} (dy {novo.y - p.y:+0.000;-0.000}, dxz {new Vector2(novo.x - p.x, novo.z - p.z).magnitude:F2})";
    return ($"{quem} {bairro} | {p.x:F2} {p.y:F3} {p.z:F2} | {sup} | {(dentro ? "DENTRO" : "fora")} | {dn}", novo, ruim);
  }
}

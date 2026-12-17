// Pedido 11/12 item 7: placas de trânsito em cima do asfalto. ARG = ANALISAR | APLICAR
// Para cada placa do Resources/GTA4/placas_transito.json: mede o chão (raycast na malha de colisão = malha visual) no pé do poste,
// num anel de 0,55 m em volta e nas duas pontas da chapa (orientada pelo yaw). Placa "na rua" = qualquer desses pontos cai em asfalto.
// Corrigir = procurar o ponto de calçada mais perto (passo 0,25 m, até 15 m) com o poste a ≥ meia chapa + 0,15 m da guia,
// chapa inteira sobre calçada, nada atravessando (OverlapCapsule/Box contra prédios, muros, postes) e a guia a ≤ 1,6 m (junto da guia).
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string ARQ = "Assets/PipaVerse/Resources/GTA4/placas_transito.json";
  public class PlacaJ { public string codigo, modelo; public float[] pos; public float yaw; }
  public class ArquivoJ { public List<PlacaJ> placas; }
  static int Mask => PipaVerse.Tri.MascaraCenario;
  // 0 nada, 1 rua, 2 calçada, 3 canteiro, 4 outro chão, 5 obstáculo (prédio etc.)
  public static int Chao(Vector3 p, out float y) {
    y = 0; var hs = Physics.RaycastAll(new Vector3(p.x, 120f, p.z), Vector3.down, 240f, Mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    var l = hs.Where(h => h.collider.attachedRigidbody == null).ToList();
    for (int i = 0; i < l.Count; i++) { int t = Tipo(l[i]); if (t == 5 && l.Skip(i + 1).Any(o => o.point.y < l[i].point.y - 2.9f)) continue; y = l[i].point.y; return t; }
    return 0; }
  static Dictionary<Mesh, int[]> cacheSub = new Dictionary<Mesh, int[]>();
  public static int Tipo(RaycastHit h) {
    string n = h.collider.name; string mat = null;
    var mc = h.collider as MeshCollider; var r = h.collider.GetComponent<Renderer>();
    if (r == null) { var lod0 = h.collider.transform.Find(h.collider.name + "_LOD0"); if (lod0 != null) r = lod0.GetComponent<Renderer>(); }
    if (mc != null && mc.sharedMesh != null && r != null && h.triangleIndex >= 0) {
      var m = mc.sharedMesh; var mf = r.GetComponent<MeshFilter>();
      if (!cacheSub.TryGetValue(m, out var ini)) { ini = new int[m.subMeshCount]; for (int i = 0; i < m.subMeshCount; i++) ini[i] = (int)m.GetSubMesh(i).indexStart / 3; cacheSub[m] = ini; }
      if (mf != null && mf.sharedMesh == m || r.sharedMaterials.Length == m.subMeshCount) {
        int s = 0; for (int i = 0; i < ini.Length; i++) if (h.triangleIndex >= ini[i]) s = i;
        if (s < r.sharedMaterials.Length && r.sharedMaterials[s] != null) mat = r.sharedMaterials[s].name; } }
    string k = (mat ?? n).ToLowerInvariant(), nn = n.ToLowerInvariant();
    if (k.Contains("asfalto") || k.Contains("faixa")) return 1;
    if (k.Contains("grama_canteiro")) return 3;
    if (k.Contains("calcada") || k.Contains("meio_fio") || k.Contains("passeio") || nn.Contains("calcada") || nn == "guia") return 2;
    if (mat == null && (nn.StartsWith("asfalto"))) return 1;
    if (nn.Contains("canteiro") || nn.Contains("ilhas")) return 3;
    if (h.normal.y < 0.85f) return 5;
    if (nn.Contains("chao") || nn.Contains("lote") || nn.Contains("quadra") || nn.Contains("praca") || nn.Contains("preench") || nn.Contains("grama") || nn.Contains("terreno") || nn.Contains("patamar") || nn.Contains("morro")) return 4;
    return 5; }
  static bool EhChao(Collider c) { var r = c.GetComponent<Renderer>(); string n = c.name.ToLowerInvariant();
    return n.Contains("asfalto") || n.Contains("calcada") || n.Contains("canteiro") || n.Contains("ilhas") || n.Contains("chao") || n.Contains("lote") || n.Contains("quadra") || n.Contains("preench") || n.Contains("grama") || n == "guia" || n.Contains("rua") || n.Contains("lod") || n.Contains("patamar") || n.Contains("morro") || n.Contains("praca_piso"); }
  // avalia: 0 ok; 1 ponto na rua; 2 obstáculo/fora de chão; 3 longe da guia
  static int Avaliar(Vector3 p, float yaw, float meia, out string motivo) {
    motivo = ""; int t = Chao(p, out float y0);
    if (t == 1) { motivo = "pé no asfalto"; return 1; }
    if (t == 0 || t == 5) { motivo = "pé fora do chão (" + t + ")"; return 2; }
    var dx = Quaternion.Euler(0, yaw, 0) * Vector3.right;
    float folga = meia + 0.15f;
    for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; var q = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.35f; if (Chao(q, out _) == 1) { motivo = "asfalto a <0,35 m"; return 1; } }
    foreach (float s in new[] { -1f, -0.5f, 0.5f, 1f }) { var q = p + dx * (s * folga); int tq = Chao(q, out float yq); if (tq == 1) { motivo = "chapa sobre o asfalto"; return 1; } if (tq == 5 || tq == 0 || Mathf.Abs(yq - y0) > 0.6f) { motivo = "chapa bate em algo"; return 2; } }
    var b = new Vector3(p.x, y0, p.z);
    var cs = Physics.OverlapCapsule(b + Vector3.up * 0.25f, b + Vector3.up * 2.2f, 0.07f, Mask, QueryTriggerInteraction.Ignore).Where(c => !EhChao(c) && c.attachedRigidbody == null).ToArray();
    if (cs.Length > 0) { motivo = "poste encosta em " + cs[0].name; return 2; }
    var bx = Physics.OverlapBox(b + Vector3.up * 2.4f, new Vector3(meia, 0.35f, 0.06f), Quaternion.Euler(0, yaw, 0), Mask, QueryTriggerInteraction.Ignore).Where(c => !EhChao(c) && c.attachedRigidbody == null).ToArray();
    if (bx.Length > 0) { motivo = "chapa encosta em " + bx[0].name; return 2; }
    if (t == 2) { bool perto = false; for (int i = 0; i < 16 && !perto; i++) { float a = i * Mathf.PI / 8f; var q = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.6f; if (Chao(q, out _) == 1) perto = true; } if (!perto) { motivo = "longe da guia"; return 3; } }
    return 0; }
  public static string Run() {
    Physics.SyncTransforms(); bool aplicar = "@ARG@" == "APLICAR";
    var arq = Newtonsoft.Json.JsonConvert.DeserializeObject<ArquivoJ>(System.IO.File.ReadAllText(ARQ));
    var meias = new Dictionary<string, float>();
    int naRua = 0, outros = 0, movidas = 0, semLugar = 0, ok = 0; var sb = new StringBuilder(); var falhas = new StringBuilder();
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var postas = new List<Vector3>();
    foreach (var p in arq.placas) {
      if (!meias.TryGetValue(p.modelo, out float meia)) { meia = p.modelo.Contains("A-") ? 0.45f : p.modelo.EndsWith("R-1") ? 0.31f : p.modelo.EndsWith("R-2") ? 0.36f : 0.40f; meias[p.modelo] = meia; }
      var pos = new Vector3(p.pos[0], 0, p.pos[1]);
      int r = Avaliar(pos, p.yaw, meia, out string mot);
      if (r == 1) naRua++; else if (r != 0) outros++; else ok++;
      if (r != 0) sb.Append($"{r}:{p.codigo}@({p.pos[0]:F1},{p.pos[1]:F1}) {mot}; ");
      if (r != 0 && aplicar) {
        Vector3 melhor = Vector3.zero; float md = 1e9f;
        for (float rr = 0.25f; rr <= 15f && md > 1e8f; rr += 0.25f) {
          int n = Mathf.Max(8, Mathf.CeilToInt(2 * Mathf.PI * rr / 0.25f));
          for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n; var q = pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rr;
            if (postas.Any(o => (o - q).sqrMagnitude < 1f)) continue;
            if (Chao(q, out _) != 2) continue;
            if (Avaliar(q, p.yaw, meia, out _) == 0) { if (rr < md) { md = rr; melhor = q; } } }
        }
        if (md < 1e8f) { p.pos = new[] { (float)System.Math.Round(melhor.x, 2), (float)System.Math.Round(melhor.z, 2) }; movidas++; postas.Add(melhor); }
        else { semLugar++; falhas.Append($"{p.codigo}@({p.pos[0]:F1},{p.pos[1]:F1}) {mot}; "); }
      } else postas.Add(pos);
    }
    string res = $"total={arq.placas.Count} ok={ok} naRua={naRua} outrosProblemas={outros}";
    if (aplicar) {
      int naRua2 = 0, prob2 = 0; foreach (var p in arq.placas) { int r = Avaliar(new Vector3(p.pos[0], 0, p.pos[1]), p.yaw, meias[p.modelo], out _); if (r == 1) naRua2++; else if (r != 0) prob2++; }
      var lin = arq.placas.Select(p => "{\n\"codigo\": \"" + p.codigo + "\",\n\"modelo\": \"" + p.modelo + "\",\n\"pos\": [\n" + p.pos[0].ToString("0.##", ci) + ",\n" + p.pos[1].ToString("0.##", ci) + "\n],\n\"yaw\": " + p.yaw.ToString("0.0", ci) + "\n}");
      System.IO.File.WriteAllText(ARQ, "{\n\"placas\": [\n" + string.Join(",\n", lin) + "\n]\n}");
      UnityEditor.AssetDatabase.ImportAsset(ARQ);
      res += $" | movidas={movidas} semLugar={semLugar} | DEPOIS naRua={naRua2} outrosProblemas={prob2} | sem lugar: {falhas}";
    }
    return res + " || NA RUA: " + sb.ToString(); } }

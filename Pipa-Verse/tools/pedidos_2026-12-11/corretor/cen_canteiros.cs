// Pedido 11/12 item 11 (parte 2): árvores SÓ nos canteiros centrais das avenidas. ARG = ANALISAR | APLICAR
// Amostra o canteiro central (Canteiros_centrais, grama) a cada 1 m; ponto vale se o anel de 1,3 m é todo canteiro (tronco longe da guia),
// se o canteiro continua 7 m para os dois lados no eixo (longe das pontas/faixas de pedestre) e se não há poste/placa/semáforo a 2 m.
// Escolhe pontos a cada >= 14 m e clona Arvore_canteiro_0 (o modelo já aprovado nos canteiros) com giro e escala variando pela posição.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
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

  public static string Run() {
    Physics.SyncTransforms(); bool aplicar = "@ARG@" == "APLICAR";
    var cant = GameObject.Find("ReeloCityBairros/MalhaViaria/Canteiros_centrais"); var raiz = GameObject.Find("ReeloCityBairros/Arvores_canteiros"); var modelo = GameObject.Find("ReeloCityBairros/Arvores_canteiros/Arvore_canteiro_0");
    if (cant == null || raiz == null || modelo == null) return "faltou objeto";
    var b = cant.GetComponent<Renderer>().bounds; var cands = new List<Vector3>();
    var existentes = raiz.GetComponentsInChildren<Renderer>().Select(r => r.bounds.center).ToList();
    // placas (plano) para não plantar em cima
    var placas = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("Assets/PipaVerse/Resources/GTA4/placas_transito.json"))["placas"].Select(p => new Vector3((float)p["pos"][0], 0, (float)p["pos"][1])).ToList();
    for (float x = b.min.x; x <= b.max.x; x += 1f) for (float z = b.min.z; z <= b.max.z; z += 1f) {
      var p = new Vector3(x, 0, z); if (Chao(p, out float y) != 3) continue;
      bool ok = true; for (int i = 0; i < 16 && ok; i++) { float a = i * Mathf.PI / 8f; if (Chao(p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.3f, out float yq) != 3 || Mathf.Abs(yq - y) > 0.3f) ok = false; }
      if (!ok) continue;
      bool eixo = false; for (int i = 0; i < 16 && !eixo; i++) { float a = i * Mathf.PI / 16f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 7f; if (Chao(p + d, out _) == 3 && Chao(p - d, out _) == 3 && Chao(p + d * 0.5f, out _) == 3 && Chao(p - d * 0.5f, out _) == 3) eixo = true; }
      if (!eixo) continue;
      var bp = new Vector3(x, y, z);
      if (Physics.OverlapCapsule(bp + Vector3.up * 0.3f, bp + Vector3.up * 4f, 2f, Mask, QueryTriggerInteraction.Ignore).Any(c => !EhChao(c))) continue;
      if (placas.Any(q => (new Vector2(q.x - x, q.z - z)).sqrMagnitude < 9f)) continue;
      cands.Add(bp); }
    // escolha gulosa espaçada (>= 14 m entre si e das já existentes)
    var esc = new List<Vector3>();
    foreach (var c in cands.OrderBy(c => c.x * 0.001f + c.z)) { if (esc.Any(e => (e - c).sqrMagnitude < 324f)) continue; if (existentes.Any(e => (new Vector2(e.x - c.x, e.z - c.z)).sqrMagnitude < 324f)) continue; esc.Add(c); }
    string res = $"candidatos={cands.Count} escolhidos={esc.Count} existentes={existentes.Count} ex: " + string.Join(" ", esc.Take(30).Select(e => $"({e.x:F0},{e.z:F0})"));
    if (aplicar) {
      int n = raiz.transform.childCount; var mt = modelo.transform; float baseY = modelo.GetComponent<Renderer>().bounds.min.y; float dy = mt.position.y - baseY;
      // pé do modelo: base da malha no chão do canteiro onde ele está
      Chao(new Vector3(mt.position.x, 0, mt.position.z), out float y0m); float pe = mt.position.y - y0m;
      int k = 0; foreach (var e in esc) {
        var g = Object.Instantiate(modelo, raiz.transform); g.name = "Arvore_canteiro_" + (n + k++);
        float h = Mathf.Abs(Mathf.Sin(e.x * 12.9898f + e.z * 78.233f) * 43758.5453f) % 1f;
        g.transform.rotation = Quaternion.Euler(0, h * 360f, 0) * Quaternion.Inverse(Quaternion.Euler(0, mt.eulerAngles.y, 0)) * mt.rotation;
        g.transform.localScale = mt.localScale * (0.9f + 0.2f * h);
        g.transform.position = new Vector3(e.x, e.y + pe, e.z);
        g.isStatic = modelo.isStatic; }
      UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
      res = "PLANTADAS " + k + " | " + res; }
    return res; } }

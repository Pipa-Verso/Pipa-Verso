// O12L (15/11): só lê. "Construção na rua": grade de 1 m sobre todo o asfalto da cidade (colisores Asfalto*, menos Asfalto_base);
// em cada ponto, raio de cima para baixo (RaycastAll): se o chão de cima é asfalto e há um colisor de construção apoiado nele
// (base a < 1,2 m do asfalto, topo > 0,5 m acima) -> ponto de construção na rua. Agrupa pela raiz da construção.
// Saída: tools/agentes_2026-11-12/o12l/rua_varrer.txt (+ rua_pontos.json com os pontos por raiz).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class Script {
  static readonly string[] FORA = { "poste", "arvore", "árvore", "palmeira", "semaforo", "semáforo", "placa", "lixeira", "banco", "hidrante", "orelhao", "orelhão",
    "carro", "trafego", "tráfego", "veiculo", "veículo", "onibus", "ônibus", "moto", "bike", "bmx", "npc", "morador", "jogador", "pipa", "fio", "ramal", "cabo", "cone",
    "lombada", "faixa", "sinal", "bueiro", "boca", "calcada", "calçada", "meio_fio", "meiofio", "guia", "canteiro", "ilha", "chao", "chão", "asfalto", "terreno", "grama",
    "agua", "água", "lago", "mar", "praia", "areia", "arbusto", "planta", "flor", "vaso", "luminaria", "luminária", "lampada", "poste", "tampa", "grelha", "rampa_acess" };
  static bool Fora(Collider c) {
    if (c.isTrigger) return true;
    if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) return true;
    if (c.name.StartsWith("LP_") || c.GetComponentInParent<LODGroup>(true) is LODGroup lg0 && lg0.name.StartsWith("LP_")) return false;   // prédio low poly: nunca fora (o nome pode ter "mar", "praia"...)
    for (var x = c.transform; x != null; x = x.parent) if (x.name == "MalhaViaria") return true;   // peça da própria rua
    var n = (c.name + "/" + (c.transform.parent ? c.transform.parent.name : "")).ToLowerInvariant();
    foreach (var f in FORA) if (n.Contains(f)) return true; return false; }
  static bool Asfalto(Collider c) { var n = c.name; return n.StartsWith("Asfalto") && !n.StartsWith("Asfalto_base"); }
  static Transform Raiz(Transform t) {
    var lg = t.GetComponentInParent<LODGroup>(true); if (lg != null && lg.name.StartsWith("LP_")) return lg.transform;
    for (var x = t; x != null; x = x.parent) if (x.name.StartsWith("CasaNova_") || x.name.StartsWith("Predio_") || x.name.StartsWith("Casa_") || x.name.StartsWith("Torre_") || x.name.StartsWith("Terraco_") || x.name.StartsWith("PF_") || x.name.StartsWith("Loja")) return x;
    // senão: o filho direto de Bairro_* / ReeloCityBairros
    var y = t; while (y.parent != null && !(y.parent.name.StartsWith("Bairro_") || y.parent.name == "ReeloCityBairros" || y.parent.parent == null)) y = y.parent; return y; }
  static string Cam(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var asf = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => Asfalto(c) && c.gameObject.activeInHierarchy && c.enabled).ToList();
    var b = asf[0].bounds; foreach (var c in asf) b.Encapsulate(c.bounds);
    var porRaiz = new Dictionary<Transform, List<Vector3>>(); var cols = new Dictionary<Transform, HashSet<string>>();
    int pts = 0, naRua = 0; var buf = new RaycastHit[64];
    for (float x = Mathf.Floor(b.min.x); x <= b.max.x; x += 1f)
      for (float z = Mathf.Floor(b.min.z); z <= b.max.z; z += 1f) {
        int n = Physics.RaycastNonAlloc(new Vector3(x + 0.5f, b.max.y + 80f, z + 0.5f), Vector3.down, buf, b.size.y + 200f, ~0, QueryTriggerInteraction.Ignore);
        if (n == 0) continue;
        // asfalto: o hit de asfalto mais alto
        float ay = float.NegativeInfinity; for (int i = 0; i < n; i++) if (Asfalto(buf[i].collider) && buf[i].point.y > ay) ay = buf[i].point.y;
        if (float.IsNegativeInfinity(ay)) continue;
        // chão acima do asfalto (calçada/piso de outro nível) a < 1,5 m? então não é rua de verdade aqui
        // chão por cima do asfalto (calçada, quarteirão, lote, piso de outro nível: laje fina e larga, a 3–60 cm) = não é rua aqui
        bool coberto = false; for (int i = 0; i < n; i++) { var c = buf[i].collider; if (Asfalto(c)) continue; var cb0 = c.bounds; float dy = buf[i].point.y - ay;
          var nm = c.name.ToLowerInvariant();
          if ((dy > 0.03f && dy < 0.6f && cb0.size.y < 1.0f && cb0.size.x > 4f && cb0.size.z > 4f) || ((nm.Contains("calcada") || nm.Contains("calçada")) && dy > 0.03f && dy < 1.5f)) { coberto = true; break; } }
        if (coberto) continue;
        pts++;
        for (int i = 0; i < n; i++) {
          var c = buf[i].collider; if (Asfalto(c) || Fora(c)) continue;
          var cb = c.bounds; if (cb.min.y > ay + 1.2f || cb.max.y < ay + 0.5f) continue;   // apoiado na rua
          var r = Raiz(c.transform); if (!porRaiz.TryGetValue(r, out var l)) { l = new List<Vector3>(); porRaiz[r] = l; cols[r] = new HashSet<string>(); }
          l.Add(new Vector3(x + 0.5f, ay, z + 0.5f)); if (cols[r].Count < 4) cols[r].Add(c.name); naRua++; break;
        }
      }
    var sb = new StringBuilder($"pontos de asfalto {pts}; pontos com construção em cima {naRua}; construções {porRaiz.Count}\n");
    var js = new StringBuilder("[");
    int k = 0;
    foreach (var kv in porRaiz.OrderByDescending(q => q.Value.Count)) {
      var mn = kv.Value.Aggregate(Vector3.Min); var mx = kv.Value.Aggregate(Vector3.Max);
      sb.Append($"{kv.Value.Count,5} m²  {Cam(kv.Key)}  área {mn.x:F0},{mn.z:F0}..{mx.x:F0},{mx.z:F0}  colisores {string.Join(",", cols[kv.Key])}\n");
      js.Append((k++ > 0 ? ",\n" : "") + $"{{\"raiz\":\"{Cam(kv.Key).Replace("\"", "")}\",\"n\":{kv.Value.Count},\"pts\":[{string.Join(",", kv.Value.Select(p => $"[{p.x.ToString(CultureInfo.InvariantCulture)},{p.z.ToString(CultureInfo.InvariantCulture)}]"))}]}}");
    }
    js.Append("]");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/rua_varrer.txt", sb.ToString());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/rua_pontos.json", js.ToString());
    return sb.ToString().Length > 6000 ? sb.ToString().Substring(0, 6000) : sb.ToString();
  }
}

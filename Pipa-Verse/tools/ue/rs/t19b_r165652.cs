// T19 (21/10/2026, 2ª tentativa) — loja de pipas: PEGADA de verdade.
// Avatar do jogador (ficha do save, MontadorAvatar) na pose aprovada de cada item (PoseCalculadaGenies, igual ao jogo).
//  geo      : despeja a geometria das mãos (referencial do avatar) para entender a pegada
//  resolver : (1) pipa/armação: coloca o objeto com a BORDA da pipa / a VARETA da armação passando entre o polegar e os dedos de
//             cada mão (por quadro); (2) dedos de cada mão: abre o que atravessa e fecha junta por junta (MCP, PIP, DIP) até
//             encostar na malha do objeto (≤ 1,2 mm, 0 arestas atravessando), dentro dos limites da mão; grava em novo/
//  medir    : mede os 60 quadros de todos os casos (com novo/ se existir e ainda não instalado)
//  fotos    : capturas na própria Reelo Pipas (Interiores/Interior_pipas/cena), câmera do jogo + closes
// MODO DE EDIÇÃO, tudo temporário (HideAndDontSave), a cena não é gravada.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection; using PipaVerse; using PipaVerse.Demo;
using Newtonsoft.Json.Linq;
public static class Script {
  class Fonte : IFontePose { public string clipe; public float q; public Vector3 O; public Quaternion R = Quaternion.identity;
    public bool PoseAtiva => true; public string PoseClipe => clipe; public float PosePeso => 1f; public float PoseQuadro => q; public Vector3 PoseOrigem => O; public Quaternion PoseRot => R;
    public string PoseClipe2 => null; public float PoseMistura => 0f; public bool PoseZerarLateral => false; public bool PoseTransicao => false; public Quaternion PoseGiro => Quaternion.identity;
    public float PoseQuadro2 => 0f; public Vector3 PoseOrigem2 => Vector3.zero; public Quaternion PoseRot2 => Quaternion.identity; public float PoseEscala => 1f; }
  [System.Serializable] class Dados { public int quadros; public float escala; public float[] q; }
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T19_inventario_pipa/";
  const string RES = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/";
  const int CAM = 13;
  static Vector3 O = new Vector3(0f, 520f, 0f);
  static Quaternion R = Quaternion.Euler(0f, 180f, 0f);
  static readonly List<GameObject> temp = new List<GameObject>();
  static void Temp(GameObject g, int camada = CAM) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) { t.gameObject.hideFlags = HideFlags.HideAndDontSave; t.gameObject.layer = camada; } temp.Add(g); }
  static GameObject avatar; static Animator an; static PoseCalculadaGenies pose; static Fonte fonte; static MethodInfo lateUpd;
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static string modo;

  // ---------------------------------------------------------------- casos
  static Catalogo.Item Item(string tipo, string eqTipo, int nivel, Color cor, string id = null, string oferta = "comprar") =>
    new Catalogo.Item { id = id ?? $"of_{eqTipo}_{nivel}", oferta = oferta, tipo = tipo, eqTipo = eqTipo, nivel = nivel, cor = cor, nome = eqTipo + " " + nivel };
  static readonly Color COR_ARM = new Color(0.78f, 0.62f, 0.42f);
  // pegada: carretel | rabiola | pipa | armacao (o clipe do corpo é pose_segurar_<carretel|rabiola|pipa>)
  static string Pegada(Catalogo.Item it) => it.tipo == "rabiola" ? "rabiola" : it.tipo == "linha" ? "carretel" : it.tipo == "componente" && it.eqTipo == "armacao" ? "armacao" : "pipa";
  static string ClipeCorpo(string peg) => peg == "armacao" ? "pose_segurar_carretel" : "pose_segurar_" + peg;   // armação: a pose aprovada que fecha as mãos numa barra (o eixo do carretel)
  static string ArqPose(string peg) => "pose_segurar_" + peg;
  static string ArqLugar(string peg) => peg == "pipa" ? "pipa_na_mao" : peg == "armacao" ? "armacao_na_mao" : "segurar_" + peg + "_na_mao";

  // ---------------------------------------------------------------- Run
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: só fora do Play";
    modo = "resolver:pipa:0";
    log.Clear();
    lateUpd = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
    var camGo = new GameObject("t19_cam_tmp"); camGo.hideFlags = HideFlags.HideAndDontSave; var cam = camGo.AddComponent<Camera>();
    cam.cullingMask = 1 << CAM; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0.918f, 0.694f); cam.nearClipPlane = 0.02f; cam.farClipPlane = 80f;
    try {
      System.IO.Directory.CreateDirectory(DIR + "novo"); System.IO.Directory.CreateDirectory(DIR + "fotos2");
      var save = System.IO.File.ReadAllText(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData) + "Low/Pipa Verse/Pipa Verse/save/jogador.json");
      var def = (string)JObject.Parse(save)["avatarGenies"];
      if (modo.StartsWith("fotos")) {
        // na própria loja: o ponto "cena" da Reelo Pipas, virado como no jogo
        var ponto = GameObject.Find("Interiores")?.transform.Find("Interior_pipas/cena");
        if (ponto != null) { var f = ponto.forward; f.y = 0f; O = ponto.position; R = Quaternion.LookRotation(f.normalized, Vector3.up); log.AppendLine($"loja: cena em {O} frente {f.normalized}"); }
        else log.AppendLine("AVISO: Interiores/Interior_pipas/cena não achado; fotos no fundo liso");
      }
      avatar = PipaVerse.AvatarProprio.MontadorAvatar.Montar(def, "t19_avatar", new List<string>(), false); Temp(avatar);
      an = avatar.GetComponentInChildren<Animator>(true);
      avatar.transform.SetPositionAndRotation(O, R);
      pose = avatar.AddComponent<PoseCalculadaGenies>(); fonte = new Fonte { O = O, R = R }; pose.Configurar(fonte, avatar.transform);
      if (modo == "geo") Geo();
      else if (modo.StartsWith("resolver")) Resolver();
      else if (modo == "medir") MedirTudo();
      else if (modo.StartsWith("fotos")) Fotos(cam);
    } catch (System.Exception ex) { log.Append("ERRO " + ex); }
    finally { foreach (var g in temp) if (g) Object.DestroyImmediate(g); temp.Clear(); Object.DestroyImmediate(camGo); }
    System.IO.File.WriteAllText(DIR + "saida_" + modo.Replace(":", "_") + ".txt", log.ToString());
    return log.ToString();
  }

  // ---------------------------------------------------------------- pose (corpo do clipe aprovado + dedos do novo/, se houver)
  static readonly Dictionary<string, JObject> jsons = new Dictionary<string, JObject>();
  static JObject Json(string caminho) {
    if (jsons.TryGetValue(caminho, out var j)) return j;
    j = System.IO.File.Exists(caminho) ? JObject.Parse(System.IO.File.ReadAllText(caminho).TrimStart('\uFEFF')) : null; jsons[caminho] = j; return j;
  }
  static bool Instalado(string peg) => System.IO.File.Exists(RES + ArqPose(peg) + ".json") && Json(RES + ArqPose(peg) + ".json")?["t19"] != null;
  static bool UsarNovo(string peg) => !Instalado(peg) && System.IO.File.Exists(DIR + "novo/" + ArqPose(peg) + ".json");
  static Quaternion Rot(JObject j, int f, int i) { var r = (JArray)j["rot"]; int n = ((JArray)j["ossos"]).Count; int k = 4 * (f * n + i); return new Quaternion((float)r[k], (float)r[k + 1], (float)r[k + 2], (float)r[k + 3]); }

  static void Posar(string peg, int q) {
    string clipe = Instalado(peg) ? ArqPose(peg) : ClipeCorpo(peg);
    fonte.clipe = clipe; fonte.q = q; fonte.O = O; fonte.R = R; avatar.transform.SetPositionAndRotation(O, R); lateUpd.Invoke(pose, null);
    if (!UsarNovo(peg)) return;
    // dedos do novo/: novo = R·Dn·(R·Dv)⁻¹·atual  (mesmo repouso do osso)
    var jv = Json(RES + ClipeCorpo(peg) + ".json"); var jn = Json(DIR + "novo/" + ArqPose(peg) + ".json");
    var ossos = ((JArray)jn["ossos"]).Select(x => (string)x).ToList();
    // rotações de mundo absolutas (como o PoseCalculadaGenies): guarda todas antes, aplica de pai para filho
    var alvo = new List<(Transform t, Quaternion r)>();
    for (int i = 0; i < ossos.Count; i++) {
      if (!ossos[i].Contains("Hand") || ossos[i].EndsWith("Hand")) continue;
      var t = Osso(ossos[i]); if (t == null) continue;
      var dv = Rot(jv, q, i); var dn = Rot(jn, q, i);
      alvo.Add((t, R * dn * Quaternion.Inverse(R * dv) * t.rotation));
    }
    foreach (var (t, r) in alvo) t.rotation = r;
  }
  static readonly Dictionary<string, Transform> ossosCache = new Dictionary<string, Transform>();
  static Transform Osso(string n) {
    if (ossosCache.TryGetValue(n, out var t) && t) return t;
    t = avatar.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n); ossosCache[n] = t; return t;
  }

  // ---------------------------------------------------------------- objeto (o mesmo que o jogo monta)
  static Dados Lugar(string peg, bool orig = false) {
    string n = ArqLugar(peg);
    string c = !orig && !Instalado(peg) && System.IO.File.Exists(DIR + "novo/" + n + ".json") ? DIR + "novo/" + n + ".json" : RES + n + ".json";
    if (peg == "armacao" && !System.IO.File.Exists(c)) c = RES + "pipa_na_mao.json";
    return System.IO.File.Exists(c) ? JsonUtility.FromJson<Dados>(System.IO.File.ReadAllText(c).TrimStart('\uFEFF')) : null;
  }
  static GameObject Montar(Catalogo.Item it) {
    string peg = Pegada(it);
    if (peg == "carretel" || peg == "rabiola") {
      var p = Resources.Load<GameObject>("Lojas/segurar_" + peg + "_na_mao");
      var g = new GameObject("segurar_" + peg); Object.Instantiate(p, g.transform, false);
      Jogo.ItemNaMao(g, peg, it/*@LINHA@*/);
      g.transform.localScale = Vector3.one * Lugar(peg).escala; Temp(g);
      return g;
    }
    var cor = it.cor; bool daSkin = it.tipo == "pipa" || it.tipo == "skin";
    var k = Pipa.ConstruirMalha(cor, baixo: daSkin ? it.CorBaixo : cor, material: daSkin ? it.material : MaterialPipa.Papel, vitrine: true);
    if (peg == "armacao") VitrinePrevia.SoArmacao(k, it);
    Temp(k);
    return k;
  }
  static void Colocar(GameObject obj, string peg, int q, bool orig = false) {
    var d = Lugar(peg, orig); var qs = d.q; int a = q % d.quadros;
    System.Func<int, Vector3> V = k => new Vector3(qs[9 * a + k], qs[9 * a + k + 1], qs[9 * a + k + 2]);
    obj.transform.SetPositionAndRotation(O + R * V(0), Quaternion.LookRotation(R * V(6), R * V(3)));
    obj.transform.localScale = Vector3.one * (peg == "pipa" || peg == "armacao" ? 0.6f : d.escala);
  }

  // ---------------------------------------------------------------- malha das mãos (vértice → osso dominante, posição local nele)
  class VM { public Transform osso; public Vector3 local; public int lado; public int dedo; public int seg; }   // dedo: -1 palma, 0..4 polegar..mínimo; seg 0..2
  static readonly string[] DEDOS = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
  static List<VM> vm = new List<VM>(); static List<(int, int)> arestas = new List<(int, int)>();
  static List<Vector3> corpoV = new List<Vector3>(); static List<(int, int)> corpoA = new List<(int, int)>();
  static void LerMaos() {
    vm.Clear(); arestas.Clear(); corpoV.Clear(); corpoA.Clear();
    foreach (var smr in avatar.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || smr.sharedMesh == null) continue;
      var bw = smr.sharedMesh.boneWeights; if (bw == null || bw.Length == 0) continue;
      var bake = new Mesh(); smr.BakeMesh(bake, true); var vs = bake.vertices; var tr = bake.triangles; var M = smr.transform.localToWorldMatrix;
      var idx = new int[vs.Length]; var idc = new int[vs.Length];
      for (int i = 0; i < vs.Length; i++) {
        idx[i] = -1; idc[i] = -1;
        var b = smr.bones[bw[i].boneIndex0]; string n = b ? b.name : ""; var w = M.MultiplyPoint3x4(vs[i]);
        int lado = n.StartsWith("LeftHand") ? 0 : n.StartsWith("RightHand") ? 1 : -1;
        if (lado < 0) { idc[i] = corpoV.Count; corpoV.Add(w); continue; }
        string resto = n.Substring(lado == 0 ? 8 : 9); int dedo = -1, seg = 0;
        for (int d = 0; d < 5; d++) if (resto.StartsWith(DEDOS[d])) { dedo = d; int.TryParse(resto.Substring(DEDOS[d].Length, 1), out seg); seg = Mathf.Clamp(seg - 1, 0, 2); }
        idx[i] = vm.Count; vm.Add(new VM { osso = b, local = b.InverseTransformPoint(w), lado = lado, dedo = dedo, seg = seg });
      }
      for (int t = 0; t < tr.Length; t += 3) for (int e = 0; e < 3; e++) { int i0 = tr[t + e], i1 = tr[t + (e + 1) % 3];
        if (idx[i0] >= 0 && idx[i1] >= 0) arestas.Add((idx[i0], idx[i1]));
        else if (idc[i0] >= 0 && idc[i1] >= 0) corpoA.Add((idc[i0], idc[i1])); }
      Object.DestroyImmediate(bake);
    }
  }
  static Vector3 P(int i) => vm[i].osso.TransformPoint(vm[i].local);

  // ---------------------------------------------------------------- objeto: triângulos numa grade de 1 cm
  const float CEL = 0.01f;
  static List<Vector3> T = new List<Vector3>(); static Dictionary<Vector3Int, List<int>> grade = new Dictionary<Vector3Int, List<int>>();
  static Vector3Int Cel(Vector3 p) => new Vector3Int(Mathf.FloorToInt(p.x / CEL), Mathf.FloorToInt(p.y / CEL), Mathf.FloorToInt(p.z / CEL));
  static void Grade(GameObject obj, Bounds perto) {
    T.Clear(); grade.Clear();
    foreach (var r in obj.GetComponentsInChildren<Renderer>()) {
      if (!r.enabled) continue;
      var lod = r.transform.parent; if (lod != null && lod.name.StartsWith("LOD") && lod.name != "LOD0") continue;
      Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh; if (m == null || !m.isReadable) continue;
      var vs = m.vertices; var tr = m.triangles; var M = r.transform.localToWorldMatrix;
      for (int i = 0; i + 2 < tr.Length; i += 3) {
        var a = M.MultiplyPoint3x4(vs[tr[i]]); var b = M.MultiplyPoint3x4(vs[tr[i + 1]]); var c = M.MultiplyPoint3x4(vs[tr[i + 2]]);
        var tb = new Bounds(a, Vector3.zero); tb.Encapsulate(b); tb.Encapsulate(c); if (!tb.Intersects(perto)) continue;
        int t = T.Count; T.Add(a); T.Add(b); T.Add(c);
        var c0 = Cel(tb.min); var c1 = Cel(tb.max);
        for (int x = c0.x; x <= c1.x; x++) for (int y = c0.y; y <= c1.y; y++) for (int z = c0.z; z <= c1.z; z++) { var k = new Vector3Int(x, y, z); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(t); }
      }
    }
  }
  static float Dist(Vector3 v, float max = 0.02f) {
    float dmin = max * max; var c = Cel(v); int r = Mathf.CeilToInt(max / CEL);
    for (int x = -r; x <= r; x++) for (int y = -r; y <= r; y++) for (int z = -r; z <= r; z++)
      if (grade.TryGetValue(new Vector3Int(c.x + x, c.y + y, c.z + z), out var l)) foreach (var t in l) { float d = (Perto(v, T[t], T[t + 1], T[t + 2]) - v).sqrMagnitude; if (d < dmin) dmin = d; }
    return Mathf.Sqrt(dmin);
  }
  static Vector3? PertoObj(Vector3 v, float max) {
    float dmin = max * max; Vector3? m = null; var c = Cel(v); int r = Mathf.CeilToInt(max / CEL);
    for (int x = -r; x <= r; x++) for (int y = -r; y <= r; y++) for (int z = -r; z <= r; z++)
      if (grade.TryGetValue(new Vector3Int(c.x + x, c.y + y, c.z + z), out var l)) foreach (var t in l) { var p = Perto(v, T[t], T[t + 1], T[t + 2]); float d = (p - v).sqrMagnitude; if (d < dmin) { dmin = d; m = p; } }
    return m;
  }
  static readonly HashSet<int> vistos = new HashSet<int>();
  static bool CortaObj(Vector3 p, Vector3 q) {
    var c0 = Cel(Vector3.Min(p, q)); var c1 = Cel(Vector3.Max(p, q)); vistos.Clear();
    for (int x = c0.x; x <= c1.x; x++) for (int y = c0.y; y <= c1.y; y++) for (int z = c0.z; z <= c1.z; z++)
      if (grade.TryGetValue(new Vector3Int(x, y, z), out var l)) foreach (var t in l) if (vistos.Add(t) && Corta(p, q, T[t], T[t + 1], T[t + 2])) return true;
    return false;
  }
  static Vector3 Perto(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
    Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
    Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
    float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
    Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
    float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
    float va = d3 * d6 - d5 * d4; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
    float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
  }
  static bool Corta(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c) {
    var n = Vector3.Cross(b - a, c - a); float dp = Vector3.Dot(p - a, n), dq = Vector3.Dot(q - a, n);
    if (dp * dq >= 0f) return false;
    var x = p + (q - p) * (dp / (dp - dq));
    return Vector3.Dot(Vector3.Cross(b - a, x - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, x - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, x - c), n) >= 0;
  }
  static Bounds BoundsMaos() { var b = new Bounds(P(0), Vector3.zero); for (int i = 1; i < vm.Count; i++) b.Encapsulate(P(i)); foreach (var v in corpoV) b.Encapsulate(v); b.Expand(0.08f); return b; }

  // ---------------------------------------------------------------- medida por mão / dedo
  // filtro(i) escolhe os vértices; uma aresta conta se os dois vértices passam no filtro
  static (float d, int cruz) MedirSel(System.Func<int, bool> sel) {
    float dmin = 1f; int cruz = 0; var pos = new Dictionary<int, Vector3>();
    for (int i = 0; i < vm.Count; i++) if (sel(i)) { var p = P(i); pos[i] = p; float d = Dist(p, 0.02f); if (d < dmin) dmin = d; }
    foreach (var (a, b) in arestas) if (pos.TryGetValue(a, out var pa) && pos.TryGetValue(b, out var pb) && CortaObj(pa, pb)) cruz++;
    return (dmin, cruz);
  }
  static string Mm(float d) => d >= 0.0199f ? ">20" : (d * 1000f).ToString("F1");
  static Bounds objB;
  static (string txt, int cruz, float dE, float dD, int cruzCorpo, int dedosEmContato) Medir(GameObject obj) {
    LerMaos(); Grade(obj, BoundsMaos());
    objB = new Bounds(); bool tem = false; for (int t = 0; t < T.Count; t++) { if (!tem) { objB = new Bounds(T[t], Vector3.zero); tem = true; } else objB.Encapsulate(T[t]); }
    objB.Expand(0.04f);
    // por vértice e por aresta, uma vez só
    var dv = new float[vm.Count]; var pv = new Vector3[vm.Count];
    for (int i = 0; i < vm.Count; i++) { pv[i] = P(i); dv[i] = objB.Contains(pv[i]) ? Dist(pv[i], 0.02f) : 1f; }
    float[,] dmin = new float[2, 6]; int[,] cz = new int[2, 6];
    for (int l = 0; l < 2; l++) for (int f = 0; f < 6; f++) dmin[l, f] = 1f;
    for (int i = 0; i < vm.Count; i++) { int f = vm[i].dedo + 1; if (dv[i] < dmin[vm[i].lado, f]) dmin[vm[i].lado, f] = dv[i]; }
    foreach (var (a, b) in arestas) {
      if (!objB.Contains(pv[a]) && !objB.Contains(pv[b])) continue;
      if (CortaObj(pv[a], pv[b])) { cz[vm[a].lado, vm[a].dedo + 1]++; }
    }
    var s = new System.Text.StringBuilder(); int cruzT = 0; float[] dl = new float[2]; int contato = 0;
    for (int lado = 0; lado < 2; lado++) {
      float d = 1f; int c = 0; for (int f = 0; f < 6; f++) { d = Mathf.Min(d, dmin[lado, f]); c += cz[lado, f]; }
      cruzT += c; dl[lado] = d;
      s.Append($"mão {(lado == 0 ? "E" : "D")}: {Mm(d)} mm, {c} arestas atravessando [");
      for (int f = 0; f < 6; f++) { if (f > 0 && dmin[lado, f] <= 0.003f && cz[lado, f] == 0) contato++;
        s.Append($"{(f == 0 ? "palma" : DEDOS[f - 1])} {Mm(dmin[lado, f])}{(cz[lado, f] > 0 ? "/" + cz[lado, f] + "x" : "")} "); }
      s.Append("]; ");
    }
    // corpo (tronco, braços, roupa) × objeto: só o que está perto do objeto
    int cc = 0; float dc = 1f;
    for (int i = 0; i < corpoV.Count; i++) if (objB.Contains(corpoV[i])) { float d = Dist(corpoV[i], 0.02f); if (d < dc) dc = d; }
    foreach (var (a, b) in corpoA) if ((objB.Contains(corpoV[a]) || objB.Contains(corpoV[b])) && CortaObj(corpoV[a], corpoV[b])) cc++;
    s.Append($"corpo: {Mm(dc)} mm, {cc} arestas atravessando; dedos encostando (≤3 mm): {contato}");
    return (s.ToString(), cruzT, dl[0], dl[1], cc, contato);
  }

  // ---------------------------------------------------------------- dedos: abre o que atravessa, fecha até encostar
  class Dedo { public int lado, dedo; public Transform[] b = new Transform[3]; public Transform mao; }
  static List<Dedo> Dedos() {
    var l = new List<Dedo>();
    for (int lado = 0; lado < 2; lado++) for (int d = 0; d < 5; d++) {
      string pre = lado == 0 ? "LeftHand" : "RightHand"; var dd = new Dedo { lado = lado, dedo = d, mao = Osso(lado == 0 ? "LeftHand" : "RightHand") };
      for (int k = 0; k < 3; k++) dd.b[k] = Osso(pre + DEDOS[d] + (k + 1));
      if (dd.b.All(x => x != null) && dd.mao != null) l.Add(dd);
    }
    return l;
  }
  // limites (graus de flexão absoluta) — mão humana: MCP −15…90, PIP 0…105, DIP −5…80; polegar CMC −20…50, MCP −10…60, IP −15…80
  static readonly float[,] LIM_DEDO = { { -15f, 90f }, { 0f, 105f }, { -5f, 80f } }, LIM_POL = { { -20f, 50f }, { -10f, 60f }, { -15f, 80f } };
  const float MUDA_MAX = 40f, MUDA_MAX_POL = 80f, ENCOSTO = 0.0012f;
  static Vector3 Ponta(Dedo d) {
    // vértice mais distante do último osso, na direção dele
    // o vértice do último segmento mais distante da junta (a ponta de verdade, não a direção do osso)
    var dir = (d.b[2].position - d.b[1].position).normalized; float melhor = 0f; var p = d.b[2].position + dir * 0.015f;
    if (vDedo.TryGetValue((d.lado, d.dedo), out var l)) foreach (var i in l) if (vm[i].seg == 2) { var w = P(i); float s = (w - d.b[2].position).sqrMagnitude; if (s > melhor) { melhor = s; p = w; } }
    return p;
  }
  static Vector3[] Segs(Dedo d) => new[] { d.b[0].position - d.mao.position, d.b[1].position - d.b[0].position, d.b[2].position - d.b[1].position, Ponta(d) - d.b[2].position };
  static Vector3 Eixo(Dedo d) {
    var s = Segs(d); var a = Vector3.zero; for (int k = 1; k < 4; k++) a += Vector3.Cross(s[k - 1], s[k]).normalized * Vector3.Angle(s[k - 1], s[k]);
    if (a.magnitude < 3f) {   // dedo reto: eixo dos nós (indicador → mínimo), sentido = o dos outros dedos já dobrados
      var k1 = Osso((d.lado == 0 ? "LeftHand" : "RightHand") + "Pinky1").position - Osso((d.lado == 0 ? "LeftHand" : "RightHand") + "Index1").position;
      return k1.normalized * (d.lado == 0 ? 1f : -1f);
    }
    return a.normalized;
  }
  static float[] Flexao(Dedo d, Vector3 A) { var s = Segs(d); return new[] { Vector3.SignedAngle(s[0], s[1], A), Vector3.SignedAngle(s[1], s[2], A), Vector3.SignedAngle(s[2], s[3], A) }; }
  static void Aplicar(Dedo d, Quaternion[] orig, Vector3 A, float[] th) {
    for (int k = 0; k < 3; k++) d.b[k].rotation = orig[k];   // filhos primeiro não importa: rotações de mundo guardadas de pai para filho
    for (int k = 0; k < 3; k++) d.b[k].rotation = orig[k];
    for (int k = 0; k < 3; k++) if (th[k] != 0f) d.b[k].rotation = Quaternion.AngleAxis(th[k], A) * d.b[k].rotation;
  }
  // vértices e arestas de cada dedo (índices), feitos uma vez por LerMaos
  static Dictionary<(int, int), List<int>> vDedo = new Dictionary<(int, int), List<int>>(); static Dictionary<(int, int), List<(int, int)>> aDedo = new Dictionary<(int, int), List<(int, int)>>();
  static void IndicesDedos() {
    vDedo.Clear(); aDedo.Clear();
    for (int i = 0; i < vm.Count; i++) { var k = (vm[i].lado, vm[i].dedo); if (!vDedo.TryGetValue(k, out var l)) vDedo[k] = l = new List<int>(); l.Add(i); }
    // toda aresta que tem um vértice do dedo (inclusive as que ligam o dedo à palma); o 1º do par é sempre o do dedo
    foreach (var (a, b) in arestas) foreach (var (x, y) in new[] { (a, b), (b, a) }) {
      if (vm[x].dedo < 0 || (vm[y].lado == vm[x].lado && vm[y].dedo == vm[x].dedo && x > y)) continue;
      var k = (vm[x].lado, vm[x].dedo); if (!aDedo.TryGetValue(k, out var l)) aDedo[k] = l = new List<(int, int)>(); l.Add((x, y)); }
  }
  static bool CruzaDedo(Dedo d, int desde) {
    if (!aDedo.TryGetValue((d.lado, d.dedo), out var l)) return false;
    foreach (var (a, b) in l) if ((vm[a].seg >= desde || (vm[b].dedo == vm[a].dedo && vm[b].seg >= desde)) && CortaObj(P(a), P(b))) return true;
    return false;
  }
  static float DistDedo(Dedo d, int desde, float max) {
    float m = max; if (!vDedo.TryGetValue((d.lado, d.dedo), out var l)) return m;
    foreach (var i in l) if (vm[i].seg >= desde) { float x = Dist(P(i), m); if (x < m) m = x; }
    return m;
  }
  static (float d, int c) MedirDedo(Dedo d, int desde) => (DistDedo(d, desde, 0.02f), CruzaDedo(d, desde) ? 1 : 0);
  static string dbg = "";
  static string ResolverDedo(Dedo d) {
    var orig = d.b.Select(x => x.rotation).ToArray(); var A = Eixo(d); var phi = Flexao(d, A);
    var lim = d.dedo == 0 ? LIM_POL : LIM_DEDO;
    float[] lo = new float[3], hi = new float[3];
    float mm = d.dedo == 0 ? MUDA_MAX_POL : MUDA_MAX;
    for (int k = 0; k < 3; k++) { lo[k] = Mathf.Max(-mm, lim[k, 0] - phi[k]); hi[k] = Mathf.Min(mm, lim[k, 1] - phi[k]); if (lo[k] > 0f) lo[k] = 0f; if (hi[k] < 0f) hi[k] = 0f; }
    var th = new float[3];
    var (d0, c0) = MedirDedo(d, 0);
    string ini = $"{Mm(d0)}{(c0 > 0 ? "/" + c0 + "x" : "")}";
    // 1) atravessando: abre as três juntas juntas até sair
    if (c0 > 0) {
      bool saiu = false;
      for (float t = 1f; t <= MUDA_MAX + 0.01f; t += 1f) { for (int k = 0; k < 3; k++) th[k] = Mathf.Max(lo[k], -t); Aplicar(d, orig, A, th); if (!CruzaDedo(d, 0)) { saiu = true; break; } }
      if (!saiu) { Aplicar(d, orig, A, new float[3]); return $"{DEDOS[d.dedo]}{(d.lado == 0 ? "E" : "D")}: NÃO SAI (atravessa aberto) {ini}"; }
    }
    var aberto = (float[])th.Clone();
    // 2) fecha junta por junta (da base para a ponta) até encostar, sem atravessar
    for (int k = 0; k < 3; k++) {
      if (DistDedo(d, k, 0.004f) <= ENCOSTO) continue;
      float bom = th[k];
      while (th[k] + 1.5f <= hi[k]) {
        th[k] += 1.5f; Aplicar(d, orig, A, th);
        if (CruzaDedo(d, k)) { float a = bom, b = th[k]; for (int it = 0; it < 7; it++) { th[k] = (a + b) * 0.5f; Aplicar(d, orig, A, th); if (CruzaDedo(d, k)) b = th[k]; else a = th[k]; } th[k] = a; break; }
        bom = th[k]; if (DistDedo(d, k, 0.004f) <= ENCOSTO) break;
      }
      Aplicar(d, orig, A, th);
    }
    var (d1, c1) = MedirDedo(d, 0);
    float beta = 0f; Vector3 B = Vector3.zero;
    if (d1 > 0.003f) {
      // 3) não encostou só dobrando: a base gira na direção do ponto mais perto do objeto (polegar: oposição até 40°; dedos: até 15°), e dobra de novo
      var thB = (float[])th.Clone();
      var tip = Ponta(d); var alvo = PertoObj(tip, 0.08f);
      if (alvo.HasValue) {
        var piv = d.b[0].position; B = Vector3.Cross(tip - piv, alvo.Value - piv).normalized;
        float limB = d.dedo == 0 ? 40f : 15f; float bom = 0f;
        void Ap(float bb, float[] t) { Aplicar(d, orig, A, t); if (bb != 0f) { var q = Quaternion.AngleAxis(bb, B); d.b[0].rotation = q * d.b[0].rotation; } }
        for (beta = 1f; beta <= limB; beta += 1f) {
          Ap(beta, thB);
          if (CruzaDedo(d, 0)) { float a = bom, b = beta; for (int it = 0; it < 7; it++) { beta = (a + b) * 0.5f; Ap(beta, thB); if (CruzaDedo(d, 0)) b = beta; else a = beta; } beta = a; break; }
          bom = beta; if (DistDedo(d, 0, 0.004f) <= ENCOSTO) break;
        }
        beta = Mathf.Min(beta, limB); Ap(beta, thB);
        for (int k = 1; k < 3; k++) {
          if (DistDedo(d, k, 0.004f) <= ENCOSTO) continue;
          float bk = thB[k];
          while (thB[k] + 1.5f <= hi[k]) {
            thB[k] += 1.5f; Ap(beta, thB);
            if (CruzaDedo(d, k)) { float a = bk, b = thB[k]; for (int it = 0; it < 7; it++) { thB[k] = (a + b) * 0.5f; Ap(beta, thB); if (CruzaDedo(d, k)) b = thB[k]; else a = thB[k]; } thB[k] = a; break; }
            bk = thB[k]; if (DistDedo(d, k, 0.004f) <= ENCOSTO) break;
          }
          Ap(beta, thB);
        }
        var (d2, c2) = MedirDedo(d, 0);
        dbg += $"[{DEDOS[d.dedo]}{d.lado} mirar: alvo a {(alvo.Value - tip).magnitude * 1000f:F0} mm, beta {beta:F1}, d2 {d2 * 1000f:F1} c2 {c2}] ";
        if (c2 == 0 && d2 < d1) { th = thB; d1 = d2; c1 = c2; } else { beta = 0f; Aplicar(d, orig, A, th); }
      } else beta = 0f;
    }
    if (d1 > 0.006f) { th = aberto; beta = 0f; Aplicar(d, orig, A, th); (d1, c1) = MedirDedo(d, 0); }   // não alcança o objeto: fica como estava (sem atravessar)
    var phi2 = Flexao(d, A);
    return $"{DEDOS[d.dedo]}{(d.lado == 0 ? "E" : "D")}: {ini} → {Mm(d1)}{(c1 > 0 ? "/" + c1 + "x" : "")} Δ=({th[0]:F0},{th[1]:F0},{th[2]:F0})°{(beta != 0f ? $" base girada {beta:F0}°" : "")} flexão=({phi2[0]:F0},{phi2[1]:F0},{phi2[2]:F0})°";
  }

  // ---------------------------------------------------------------- pipa / armação: borda / vareta entre o polegar e os dedos
  static Vector3 Centro(int lado, int dedo, int seg) { var s = Vector3.zero; int n = 0; for (int i = 0; i < vm.Count; i++) if (vm[i].lado == lado && vm[i].dedo == dedo && vm[i].seg == seg) { s += P(i); n++; } return n > 0 ? s / n : Vector3.zero; }
  static Vector3 AvL(Vector3 w) => Quaternion.Inverse(R) * (w - O);   // mundo → referencial do avatar
  // pontos da pipa (no referencial local do objeto montado, escala 1 da malha): vareta horizontal e borda de baixo, por x
  static List<Vector3> varetaV = new List<Vector3>(), velaV = new List<Vector3>(); static float yCruz, meiaLarg, yMin;
  static void LerPipa(GameObject k) {
    varetaV.Clear(); velaV.Clear(); var inv = k.transform.worldToLocalMatrix;
    foreach (var r in k.GetComponentsInChildren<Renderer>(true)) {
      if (r.transform.parent == null || r.transform.parent.name != "LOD0") continue;
      var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
      var M = inv * r.transform.localToWorldMatrix;
      var lista = r.name.StartsWith("Varetas") ? varetaV : r.name.StartsWith("Vela") ? velaV : null; if (lista == null) continue;
      foreach (var v in mf.sharedMesh.vertices) lista.Add(M.MultiplyPoint3x4(v));
    }
    var bx = varetaV.Aggregate(new Bounds(varetaV[0], Vector3.zero), (b, v) => { b.Encapsulate(v); return b; });
    meiaLarg = bx.max.x; yMin = bx.min.y;
    // a vareta horizontal: a faixa de y com mais vértices longe do centro
    var hist = new Dictionary<int, int>(); foreach (var v in varetaV) if (Mathf.Abs(v.x) > meiaLarg * 0.3f) { int h = Mathf.RoundToInt(v.y * 200f); hist[h] = hist.TryGetValue(h, out var c) ? c + 1 : 1; }
    yCruz = hist.OrderByDescending(x => x.Value).First().Key / 200f;
  }
  // centro da vareta horizontal em x (local)
  static Vector3 NaVareta(float x) {
    var s = Vector3.zero; int n = 0; foreach (var v in varetaV) if (Mathf.Abs(v.x - x) < 0.006f && Mathf.Abs(v.y - yCruz) < 0.03f) { s += v; n++; }
    return n > 0 ? s / n : new Vector3(x, yCruz, 0f);
  }
  // borda de baixo da vela em x: o ponto mais baixo da seda naquela coluna (lado do x)
  static Vector3 NaBorda(float x) {
    Vector3 m = Vector3.zero; float ym = float.MaxValue; foreach (var v in velaV) if (Mathf.Abs(v.x - x) < 0.006f && v.y < yCruz && v.y < ym) { ym = v.y; m = v; }
    return ym < float.MaxValue ? m : new Vector3(x, yCruz, 0f);
  }

  // por quadro: onde a pegada fica em cada mão (meio entre a polpa do polegar e a 2ª falange do indicador) e a direção polegar → dedos
  static (Vector3 g, Vector3 n) Pega(int lado) {
    var pol = Centro(lado, 0, 2); var ind = (Centro(lado, 1, 1) + Centro(lado, 2, 1)) * 0.5f;
    return ((pol + ind) * 0.5f, (ind - pol).normalized);
  }

  // pipa: orientação e profundidade aprovadas (pipa_na_mao.json, 05/10); desliza no próprio plano até as BORDAS encostarem nas
  // duas palmas (≈1 mm, 0 arestas da palma atravessando), com os dedos na frente da seda e o polegar atrás
  static Vector3 pos0; static Quaternion rot0; static bool corrPronta; static Vector3 corrT, corrE;
  static Dictionary<Vector2Int, float> zSeda;
  static float ZSeda(Vector3 l) {   // z da seda (malha) em (x,y): média dos vértices da vela na coluna
    var c = new Vector2Int(Mathf.FloorToInt(l.x / 0.01f), Mathf.FloorToInt(l.y / 0.01f));
    for (int r = 0; r <= 4; r++) for (int x = -r; x <= r; x++) for (int y = -r; y <= r; y++) if (zSeda.TryGetValue(new Vector2Int(c.x + x, c.y + y), out var z)) return z;
    return 0f;
  }
  static void LugarPipaBorda(GameObject k, int q, out Vector3 pos, out Quaternion rot, out string info) {
    var d = JsonUtility.FromJson<Dados>(System.IO.File.ReadAllText(RES + "pipa_na_mao.json").TrimStart('﻿')); var qs = d.q; int a = q % d.quadros;
    System.Func<int, Vector3> V = kk => new Vector3(qs[9 * a + kk], qs[9 * a + kk + 1], qs[9 * a + kk + 2]);
    pos0 = O + R * V(0); rot0 = Quaternion.LookRotation(R * V(6), R * V(3));
    if (corrPronta) { pos = pos0 + rot0 * corrT; rot = rot0 * Quaternion.Euler(corrE); info = $"correção fixa sobre o aprovado T={corrT.ToString("F3")} giro={corrE.ToString("F1")}"; return; }
    if (zSeda == null) { var soma = new Dictionary<Vector2Int, Vector2>(); foreach (var v in velaV) { var c = new Vector2Int(Mathf.FloorToInt(v.x / 0.01f), Mathf.FloorToInt(v.y / 0.01f)); soma[c] = (soma.TryGetValue(c, out var s0) ? s0 : Vector2.zero) + new Vector2(v.z, 1f); } zSeda = soma.ToDictionary(x => x.Key, x => x.Value.x / x.Value.y); }
    // grade da pipa no referencial dela (escala 1 da malha)
    var guardaP = k.transform.position; var guardaR = k.transform.rotation; var guardaS = k.transform.localScale;
    k.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); k.transform.localScale = Vector3.one;
    Grade(k, new Bounds(Vector3.zero, Vector3.one * 4f));
    k.transform.SetPositionAndRotation(guardaP, guardaR); k.transform.localScale = guardaS;
    var palma = new List<int>[2] { new List<int>(), new List<int>() }; for (int i = 0; i < vm.Count; i++) if (vm[i].dedo < 0) palma[vm[i].lado].Add(i);
    var arMao = new List<(int, int)>[2] { new List<(int, int)>(), new List<(int, int)>() }; foreach (var (x, y) in arestas) if (vm[x].dedo <= 0 || vm[y].dedo <= 0) arMao[vm[x].lado].Add((x, y));   // toda aresta que toca a palma ou o polegar
    // corpo perto da pipa
    var bk = new Bounds(pos0, Vector3.one * 0.9f); var corpoPerto = new List<(Vector3, Vector3)>(); foreach (var (x, y) in corpoA) if (bk.Contains(corpoV[x])) corpoPerto.Add((corpoV[x], corpoV[y]));
    float Custo(Vector3 t, Vector3 eu, bool det, out string txt) {
      var M = Matrix4x4.TRS(pos0 + rot0 * t, rot0 * Quaternion.Euler(eu), Vector3.one * 0.6f).inverse; float c = 0f; txt = "";
      for (int lado = 0; lado < 2; lado++) {
        int cruz = 0; foreach (var (x, y) in arMao[lado]) if (CortaObj(M.MultiplyPoint3x4(P(x)), M.MultiplyPoint3x4(P(y)))) cruz++;
        float m = 0.04f / 0.6f; foreach (var i in palma[lado]) { float x = Dist(M.MultiplyPoint3x4(P(i)), m); if (x < m) m = x; }
        float folga = m * 0.6f;
        var pol = M.MultiplyPoint3x4((Centro(lado, 0, 1) + Centro(lado, 0, 2)) * 0.5f); float sdPol = (pol.z - ZSeda(pol)) * 0.6f;
        var ded = M.MultiplyPoint3x4((Centro(lado, 1, 1) + Centro(lado, 2, 1)) * 0.5f); float sdDed = (ded.z - ZSeda(ded)) * 0.6f;
        c += cruz * 5f + Mathf.Max(0f, folga - 0.0015f) * 1000f + Mathf.Max(0f, sdPol + 0.005f) * 300f + Mathf.Max(0f, 0.005f - sdDed) * 300f;
        // os quatro dedos e o polegar perto da seda (para fecharem nela): distância das falanges do meio
        for (int f = 0; f < 5; f++) { var cf = M.MultiplyPoint3x4(Centro(lado, f, f == 0 ? 2 : 1)); float df = Dist(cf, 0.06f / 0.6f) * 0.6f; c += Mathf.Max(0f, df - 0.03f) * (f == 0 ? 60f : 40f); }
        if (det) txt += $"{(lado == 0 ? "E" : "D")}: palma/polegar atravessando {cruz}, folga da palma {folga * 1000f:F1} mm, polegar {sdPol * 1000f:F0} mm (atrás<0), dedos {sdDed * 1000f:F0} mm (frente>0); ";
      }
      int cc = 0; foreach (var (x, y) in corpoPerto) if (CortaObj(M.MultiplyPoint3x4(x), M.MultiplyPoint3x4(y))) cc++;
      c += cc * 5f + t.magnitude * 2f + eu.magnitude * 0.01f;
      if (det) txt += $"corpo atravessando {cc}";
      return c;
    }
    Vector3 T0 = Vector3.zero, E0 = Vector3.zero; float best = Custo(T0, E0, false, out _);
    foreach (var (pt, pr) in new[] { (0.04f, 10f), (0.02f, 6f), (0.01f, 3f), (0.005f, 1.5f), (0.0025f, 0.75f), (0.001f, 0.3f) }) {
      bool melhorou = true; int voltas = 0;
      while (melhorou && voltas++ < 25) {
        melhorou = false;
        for (int kk = 0; kk < 6; kk++) foreach (float sg in new[] { 1f, -1f }) {
          var t2 = T0; var e2 = E0; if (kk < 3) t2[kk] += sg * pt; else e2[kk - 3] += sg * pr;
          float c2 = Custo(t2, e2, false, out _);
          if (c2 < best - 1e-5f) { best = c2; T0 = t2; E0 = e2; melhorou = true; }
        }
      }
    }
    Custo(T0, E0, true, out var det2);
    corrT = T0; corrE = E0; corrPronta = true;
    pos = pos0 + rot0 * T0; rot = rot0 * Quaternion.Euler(E0);
    info = $"correção sobre o aprovado T={T0.ToString("F3")} m giro={E0.ToString("F1")}° custo={best:F3}: {det2}";
  }

  // carretel / rabiola / armação: correção rígida fixa (otimizada no q0) sobre o lugar aprovado, girando em volta do centro da malha:
  // nenhuma aresta da palma/polegar atravessando, corpo livre, o objeto continua na mão (palma ou base dos dedos a ≤ 2 mm)
  static bool corrObjPronta; static Vector3 corrObjT, corrObjE; static string corrObjInfo = "";
  static void CorrigirObjeto(GameObject obj) {
    var rs = obj.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
    var piv = bb.center; var p0 = obj.transform.position; var r0 = obj.transform.rotation;
    void Por(Vector3 t, Vector3 e) { var Qw = r0 * Quaternion.Euler(e) * Quaternion.Inverse(r0); obj.transform.SetPositionAndRotation(piv + Qw * (p0 - piv) + r0 * t, Qw * r0); }
    if (!corrObjPronta) {
      // grade no referencial do objeto (uma vez): pontos da mão vão para o local dele
      var gp = obj.transform.position; var gr = obj.transform.rotation; var gs = obj.transform.localScale;
      obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); obj.transform.localScale = Vector3.one;
      var bl = rs[0].bounds; foreach (var r in rs) bl.Encapsulate(r.bounds); bl.Expand(0.1f);
      Grade(obj, bl);
      obj.transform.SetPositionAndRotation(gp, gr); obj.transform.localScale = gs;
      var arMao = new List<(int, int)>[2] { new List<(int, int)>(), new List<(int, int)>() }; foreach (var (x, y) in arestas) if (vm[x].dedo <= 0 || vm[y].dedo <= 0) arMao[vm[x].lado].Add((x, y));
      var arDed = new List<(int, int)>[2] { new List<(int, int)>(), new List<(int, int)>() }; foreach (var (x, y) in arestas) if (vm[x].dedo > 0 && vm[y].dedo > 0) arDed[vm[x].lado].Add((x, y));
      var base_ = new List<int>[2] { new List<int>(), new List<int>() }; for (int i = 0; i < vm.Count; i++) if (vm[i].dedo < 0 || vm[i].seg == 0) base_[vm[i].lado].Add(i);
      var bk = new Bounds(piv, Vector3.one * 0.8f); var corpoPerto = new List<(Vector3, Vector3)>(); foreach (var (x, y) in corpoA) if (bk.Contains(corpoV[x])) corpoPerto.Add((corpoV[x], corpoV[y]));
      float sc = obj.transform.lossyScale.x;
      float Custo(Vector3 t, Vector3 e, bool det, out string txt) {
        Por(t, e); var M = obj.transform.worldToLocalMatrix; float c = 0f; txt = "";
        for (int lado = 0; lado < 2; lado++) {
          int cruz = 0; foreach (var (x, y) in arMao[lado]) if (CortaObj(M.MultiplyPoint3x4(P(x)), M.MultiplyPoint3x4(P(y)))) cruz++;
          int cruzD = 0; foreach (var (x, y) in arDed[lado]) if (CortaObj(M.MultiplyPoint3x4(P(x)), M.MultiplyPoint3x4(P(y)))) cruzD++;
          c += cruzD * 0.3f;
          float m = 0.03f / sc; foreach (var i in base_[lado]) { float x = Dist(M.MultiplyPoint3x4(P(i)), m); if (x < m) m = x; }
          c += cruz * 5f + Mathf.Max(0f, m * sc - 0.002f) * 300f;
          if (det) txt += $"{(lado == 0 ? "E" : "D")}: palma/polegar atravessando {cruz}, palma/base dos dedos a {m * sc * 1000f:F1} mm; ";
        }
        int cc = 0; foreach (var (x, y) in corpoPerto) if (CortaObj(M.MultiplyPoint3x4(x), M.MultiplyPoint3x4(y))) cc++;
        c += cc * 5f + t.magnitude * 3f + e.magnitude * 0.01f;
        if (det) txt += $"corpo atravessando {cc}";
        return c;
      }
      Vector3 T0 = Vector3.zero, E0 = Vector3.zero; Custo(T0, E0, true, out var ini); float best = Custo(T0, E0, false, out _);
      foreach (var (pt, pr) in new[] { (0.01f, 4f), (0.005f, 2f), (0.0025f, 1f), (0.001f, 0.4f), (0.0005f, 0.2f) }) {
        bool melhorou = true; int voltas = 0;
        while (melhorou && voltas++ < 25) { melhorou = false;
          for (int kk = 0; kk < 6; kk++) foreach (float sg in new[] { 1f, -1f }) {
            var t2 = T0; var e2 = E0; if (kk < 3) t2[kk] += sg * pt; else e2[kk - 3] += sg * pr;
            float c2 = Custo(t2, e2, false, out _); if (c2 < best - 1e-5f) { best = c2; T0 = t2; E0 = e2; melhorou = true; } } }
      }
      Custo(T0, E0, true, out var fim);
      corrObjT = T0; corrObjE = E0; corrObjPronta = true; corrObjInfo = $"antes: {ini} → correção T={T0.ToString("F4")} m giro={E0.ToString("F1")}° (centro da malha): {fim}";
    }
    Por(corrObjT, corrObjE);
  }

  // armação: na pose aprovada do carretel, a vareta horizontal entra no lugar do eixo que as mãos fecham (o cruzamento entre as mãos)
  static GameObject carretelRef;
  static void LugarArmacao(GameObject k, int q, out Vector3 pos, out Quaternion rot, out string info) {
    if (carretelRef == null) carretelRef = Montar(ItemDe("carretel"));
    Colocar(carretelRef, "carretel", q, true);
    // eixo do carretel: a direção de maior extensão dos vértices (potência na covariância) e o centro
    var pts = new List<Vector3>();
    foreach (var r in carretelRef.GetComponentsInChildren<MeshFilter>()) if (r.sharedMesh != null && r.sharedMesh.isReadable && !r.name.Contains("_1")) { var M = r.transform.localToWorldMatrix; foreach (var v in r.sharedMesh.vertices) pts.Add(M.MultiplyPoint3x4(v)); }
    var c = Vector3.zero; foreach (var p in pts) c += p; c /= pts.Count;
    var e = R * Vector3.right; for (int it = 0; it < 30; it++) { var n = Vector3.zero; foreach (var p in pts) { var x = p - c; n += x * Vector3.Dot(x, e); } e = n.normalized; }
    if (Vector3.Dot(e, R * Vector3.right) < 0f) e = -e;
    var mE = Osso("LeftHand").position; var mD = Osso("RightHand").position;
    var gE = c + e * Vector3.Dot((Centro(0, -1, 0) - c), e); var gD = c + e * Vector3.Dot((Centro(1, -1, 0) - c), e);
    // vareta: ±s (malha) no centro da vareta horizontal; a corda entre os dois pontos = a distância entre as pegadas
    float dist = (gD - gE).magnitude; float a = 0.01f, b = meiaLarg * 0.9f;
    for (int it = 0; it < 30; it++) { float m = (a + b) * 0.5f; if ((NaVareta(m) - NaVareta(-m)).magnitude * 0.6f < dist) a = m; else b = m; }
    float s = (a + b) * 0.5f; var pE = NaVareta(-s) * 0.6f; var pD = NaVareta(s) * 0.6f;
    var q0 = Quaternion.FromToRotation((pD - pE).normalized, e);
    // giro em volta do eixo: o topo da armação para cima
    float melhor = -2f; Quaternion qm = q0;
    for (float g = -180f; g < 180f; g += 1f) { var qq = Quaternion.AngleAxis(g, e) * q0; float sc = Vector3.Dot(qq * Vector3.up, Vector3.up) + 0.3f * Vector3.Dot(qq * Vector3.forward, R * Vector3.forward); if (sc > melhor) { melhor = sc; qm = qq; } }
    rot = qm; pos = (gE + gD) * 0.5f - qm * ((pE + pD) * 0.5f);
    info = $"eixo do carretel {AvL(c).ToString("F3")} dir {(Quaternion.Inverse(R) * e).ToString("F2")}; pegadas a {dist * 100f:F1} cm; vareta em ±{s * 0.6f * 100f:F1} cm do centro";
  }

  // ---------------------------------------------------------------- resolver
  static readonly string[] PEGADAS = { "carretel", "rabiola", "pipa", "armacao" };
  static Catalogo.Item ItemDe(string peg) => peg == "carretel" ? Item("linha", "linha", 1, Color.white) : peg == "rabiola" ? Item("rabiola", "rabiola", 1, Color.white)
    : peg == "armacao" ? Item("componente", "armacao", 1, COR_ARM) : Item("pipa", "pipa", 1, Color.white);

  // resolver[:pegada[:quadro]]  — sem quadro: quadros-chave a cada 5, interpolação do ajuste, e os que falharem na conferência são resolvidos um a um
  static void Resolver() {
    var partes = modo.Split(':'); string so = partes.Length > 1 ? partes[1] : null; int soQ = partes.Length > 2 ? int.Parse(partes[2]) : -1;
    var relogio = System.Diagnostics.Stopwatch.StartNew();
    foreach (var peg in PEGADAS) {
      if (so != null && peg != so) continue;
      if (soQ < 0) foreach (var f in new[] { DIR + "novo/" + ArqPose(peg) + ".json", DIR + "novo/" + ArqLugar(peg) + ".json" }) if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
      jsons.Clear();
      var it = ItemDe(peg);
      var jv = Json(RES + ClipeCorpo(peg) + ".json");
      var jn = (JObject)jv.DeepClone(); jn["acao"] = (string)jv["acao"] + "_T19_pegada"; jn["t19"] = "21/10/2026: dedos encostando no objeto sem atravessar (tools/agentes_21-10/T19_inventario_pipa/t19b.cs)";
      var ossos = ((JArray)jv["ossos"]).Select(x => (string)x).ToList(); int nO = ossos.Count; var rotN = (JArray)jn["rot"];
      int nq = (int)jv["quadros"];
      var lugarQ = new float[nq * 9]; bool pipa = peg == "pipa" || peg == "armacao";
      log.AppendLine($"== {peg} (clipe {ClipeCorpo(peg)}, {nq} quadros)");
      corrObjPronta = false; corrPronta = false; zSeda = null;
      var escalaObj = pipa ? 0.6f : Lugar(peg).escala;
      var obj = Montar(it);
      if (pipa) { LerPipa(obj); log.AppendLine($"  pipa: meia largura {meiaLarg:F3} yCruz {yCruz:F3} yMin {yMin:F3} (malha, escala 1)"); }
      var delta = new Quaternion[nq, nO]; var resolvido = new bool[nq];
      for (int q = 0; q < nq; q++) for (int i = 0; i < nO; i++) delta[q, i] = Quaternion.identity;

      void Por(int q) {   // corpo aprovado + objeto no lugar (pipa: pela pegada deste quadro)
        Posar(peg, q); LerMaos(); IndicesDedos();
        if (pipa) {
          obj.transform.localScale = Vector3.one * 0.6f;
          Vector3 p; Quaternion r; string info;
          if (peg == "armacao") LugarArmacao(obj, q, out p, out r, out info); else LugarPipaBorda(obj, q, out p, out r, out info);
          obj.transform.SetPositionAndRotation(p, r);
          if (peg == "armacao") { CorrigirObjeto(obj); if (q == 0) info += " | " + corrObjInfo; }
          if (q % 15 == 0) log.AppendLine($"  q{q} lugar: {info}");
          var o = AvL(obj.transform.position); var y = Quaternion.Inverse(R) * obj.transform.up * 0.6f; var z = Quaternion.Inverse(R) * obj.transform.forward * 0.6f;
          lugarQ[9 * q] = o.x; lugarQ[9 * q + 1] = o.y; lugarQ[9 * q + 2] = o.z; lugarQ[9 * q + 3] = y.x; lugarQ[9 * q + 4] = y.y; lugarQ[9 * q + 5] = y.z; lugarQ[9 * q + 6] = z.x; lugarQ[9 * q + 7] = z.y; lugarQ[9 * q + 8] = z.z;
        } else {
          Colocar(obj, peg, q, true); CorrigirObjeto(obj);
          if (q == 0) log.AppendLine("  q0 lugar: " + corrObjInfo);
          var o = AvL(obj.transform.position); var y = Quaternion.Inverse(R) * obj.transform.up; var z = Quaternion.Inverse(R) * obj.transform.forward;
          lugarQ[9 * q] = o.x; lugarQ[9 * q + 1] = o.y; lugarQ[9 * q + 2] = o.z; lugarQ[9 * q + 3] = y.x; lugarQ[9 * q + 4] = y.y; lugarQ[9 * q + 5] = y.z; lugarQ[9 * q + 6] = z.x; lugarQ[9 * q + 7] = z.y; lugarQ[9 * q + 8] = z.z;
        }
        Grade(obj, BoundsMaos());
      }
      void Resolve(int q) {
        Por(q);
        var dedos = Dedos(); var antes = new Dictionary<Transform, Quaternion>();
        foreach (var d in dedos) foreach (var bb in d.b) antes[bb] = bb.rotation;
        var linhas = new List<string>();
        foreach (var d in dedos.OrderBy(x => x.dedo == 0 ? 1 : 0)) linhas.Add(ResolverDedo(d));   // polegar por último
        if (q % 15 == 0 || soQ >= 0) log.AppendLine($"  q{q} dedos: " + string.Join(" | ", linhas) + " || " + dbg); dbg = "";
        // Δ no referencial da animação: Dn = Δ·Dv, Δ = R⁻¹·novo·atual⁻¹·R
        foreach (var d in dedos) foreach (var bb in d.b) { int i = ossos.IndexOf(bb.name); if (i >= 0) delta[q, i] = Quaternion.Inverse(R) * bb.rotation * Quaternion.Inverse(antes[bb]) * R; }
        resolvido[q] = true;
        if (q % 15 == 0 || soQ >= 0) log.AppendLine($"  q{q} medida: {Medir(obj).txt}  [{relogio.Elapsed.TotalSeconds:F0} s]");
      }
      if (soQ >= 0) { Resolve(soQ); Object.DestroyImmediate(obj); continue; }
      const int PASSO = 5;
      for (int q = 0; q < nq; q += PASSO) Resolve(q);
      for (int q = 0; q < nq; q++) {
        if (resolvido[q]) continue;
        int a0 = q / PASSO * PASSO, b0 = (a0 + PASSO) % nq; float w = (q - a0) / (float)PASSO;
        for (int i = 0; i < nO; i++) delta[q, i] = Quaternion.Slerp(delta[a0, i], delta[b0, i], w);
        Por(q);   // lugar do objeto em todos os quadros
      }
      void Gravar() {
        for (int q = 0; q < nq; q++) for (int i = 0; i < nO; i++) {
          if (!ossos[i].Contains("Hand") || ossos[i].EndsWith("Hand")) continue;
          var dn = delta[q, i] * Rot(jv, q, i); int k = 4 * (q * nO + i);
          rotN[k] = System.Math.Round(dn.x, 6); rotN[k + 1] = System.Math.Round(dn.y, 6); rotN[k + 2] = System.Math.Round(dn.z, 6); rotN[k + 3] = System.Math.Round(dn.w, 6);
        }
        System.IO.File.WriteAllText(DIR + "novo/" + ArqPose(peg) + ".json", jn.ToString(Newtonsoft.Json.Formatting.None));
        {
          var lj = new JObject { ["quadros"] = nq, ["escala"] = pipa ? 0.6 : (double)escalaObj, ["t19"] = "21/10/2026: borda/vareta entre o polegar e os dedos (t19b.cs)", ["q"] = new JArray(lugarQ.Select(v => (object)System.Math.Round(v, 6)).ToArray()) };
          System.IO.File.WriteAllText(DIR + "novo/" + ArqLugar(peg) + ".json", lj.ToString(Newtonsoft.Json.Formatting.None));
        }
        jsons.Clear();
      }
      Gravar();
      // conferência dos 60 quadros com o que foi gravado; o que atravessar ou soltar é resolvido no próprio quadro
      var refazer = new List<int>();
      for (int q = 0; q < nq; q++) {
        if (resolvido[q]) continue;
        Posar(peg, q); Colocar(obj, peg, q); var m = Medir(obj);
        if (m.cruz > 0 || m.cruzCorpo > 0 || m.dE > 0.008f || m.dD > 0.008f) refazer.Add(q);
      }
      log.AppendLine($"  interpolados que falharam e foram resolvidos um a um: {refazer.Count} ({string.Join(",", refazer)})");
      if (refazer.Count > 0) {
        // resolve a partir do aprovado (sem o novo) e grava de novo
        var guarda = DIR + "novo/" + ArqPose(peg) + ".json"; System.IO.File.Move(guarda, guarda + ".tmp"); jsons.Clear();
        foreach (var q in refazer) Resolve(q);
        System.IO.File.Delete(guarda + ".tmp");
        Gravar();
      }
      Object.DestroyImmediate(obj);
      log.AppendLine($"  {peg}: {relogio.Elapsed.TotalSeconds:F0} s");
    }
    if (soQ < 0) MedirTudo();
  }

  // ---------------------------------------------------------------- medir todos os casos, 60 quadros
  static (string nome, Catalogo.Item it)[] Casos() => new[] {
    ("pipa", Item("pipa", "pipa", 1, Color.white)),
    ("armacao1", Item("componente", "armacao", 1, COR_ARM)), ("armacao2", Item("componente", "armacao", 2, COR_ARM)),
    ("armacao3", Item("componente", "armacao", 3, COR_ARM)), ("armacao4", Item("componente", "armacao", 4, COR_ARM)),
    ("carretel1", Item("linha", "carretel", 1, Color.white)), ("carretel2", Item("linha", "carretel", 2, Color.white)),
    ("carretel3", Item("linha", "carretel", 3, Color.white)), ("carretel4", Item("linha", "carretel", 4, Color.white)),
    ("linha1", Item("linha", "linha", 1, Color.white)), ("linha2", Item("linha", "linha", 2, Color.white)),
    ("linha3", Item("linha", "linha", 3, Color.white)), ("linha4", Item("linha", "linha", 4, Color.white)),
    ("rabiola1", Item("rabiola", "rabiola", 1, Color.white)), ("rabiola2", Item("rabiola", "rabiola", 2, Color.white)),
    ("rabiola3", Item("rabiola", "rabiola", 3, Color.white)), ("rabiola4", Item("rabiola", "rabiola", 4, Color.white)),
    // o caso do print do Eduardo: o carretel nível 2 dele, com linha nível 2 instalada (não vende), e a rabiola nível 2 à venda
    ("vender_carretel2_com_linha", new Catalogo.Item { id = "vender_eq_carretel_2", uid = "@UID_CARRETEL@", oferta = "vender", tipo = "linha", eqTipo = "carretel", nivel = 2, cor = Color.white, nome = "Vender: Carretel nível 2" }),
    ("vender_rabiola2", new Catalogo.Item { id = "vender_eq_rabiola_2", oferta = "vender", tipo = "rabiola", eqTipo = "rabiola", nivel = 2, cor = Color.white, nome = "Vender: Rabiola nível 2" }),
  };
  static void MedirTudo() {
    int falhas = 0;
    foreach (var (nome, it) in Casos()) {
      string peg = Pegada(it); var obj = Montar(it);
      int piorC = 0, piorCorpo = 0; float piorE = 0f, piorD = 0f; int minCont = 99; string q0 = "";
      // níveis 2–4 só mudam o acabamento (mesma malha do nível 1): q0 e q30; nível 1 e os do print: os 60 quadros
      bool todos = !(char.IsDigit(nome[nome.Length - 1]) && nome[nome.Length - 1] != '1') || nome.StartsWith("vender");
      for (int q = 0; q < 60; q += todos ? 1 : 30) {
        Posar(peg, q); Colocar(obj, peg, q); var m = Medir(obj);
        piorC = Mathf.Max(piorC, m.cruz); piorCorpo = Mathf.Max(piorCorpo, m.cruzCorpo); piorE = Mathf.Max(piorE, m.dE); piorD = Mathf.Max(piorD, m.dD); minCont = Mathf.Min(minCont, m.dedosEmContato);
        if (q == 0) q0 = m.txt;
      }
      bool ok = piorC == 0 && piorCorpo == 0 && piorE <= 0.008f && piorD <= 0.008f;
      if (!ok) falhas++;
      log.AppendLine($"{(ok ? "OK " : "FALHA")} {nome} ({(UsarNovo(peg) ? "novo" : Instalado(peg) ? "instalado" : "aprovado antigo")}) {(todos ? "60 quadros" : "q0+q30")}: pior contato E {Mm(piorE)} mm, D {Mm(piorD)} mm; arestas da mão atravessando (pior) {piorC}; corpo {piorCorpo}; dedos encostando (mín) {minCont}");
      log.AppendLine($"     q0: {q0}");
      Object.DestroyImmediate(obj);
    }
    log.AppendLine($"falhas: {falhas}");
  }

  // ---------------------------------------------------------------- geo
  static void Geo() {
    foreach (var peg in new[] { "pipa", "carretel", "rabiola" }) {
      Posar(peg, 0); LerMaos();
      log.AppendLine($"== {peg} q0 (referencial do avatar: x direita, y cima, z frente)");
      for (int lado = 0; lado < 2; lado++) {
        var mao = Osso(lado == 0 ? "LeftHand" : "RightHand");
        log.AppendLine($"  {(lado == 0 ? "E" : "D")} mão {AvL(mao.position).ToString("F3")} palma(centro) {AvL(Centro(lado, -1, 0)).ToString("F3")}");
        for (int d = 0; d < 5; d++) log.AppendLine($"    {DEDOS[d]}: s1 {AvL(Centro(lado, d, 0)).ToString("F3")} s2 {AvL(Centro(lado, d, 1)).ToString("F3")} s3 {AvL(Centro(lado, d, 2)).ToString("F3")}");
        var (g, n) = Pega(lado); log.AppendLine($"    pegada {AvL(g).ToString("F3")} polegar→dedos {(Quaternion.Inverse(R) * n).ToString("F2")}");
      }
      var nomes = new Dictionary<string, int>(); foreach (var v in vm) { var k = v.osso.name; nomes[k] = nomes.TryGetValue(k, out var c) ? c + 1 : 1; }
      if (peg == "pipa") log.AppendLine("  ossos: " + string.Join(", ", nomes.Select(x => x.Key + "=" + x.Value)));
    }
  }

  // ---------------------------------------------------------------- fotos (na loja)
  static void Fotos(Camera cam) {
    // luz do estúdio da loja (como a LuzEstudio do jogo) só para as fotos; a cena aparece atrás
    cam.cullingMask = ~0; cam.clearFlags = CameraClearFlags.Skybox; cam.nearClipPlane = 0.02f;
    foreach (var (lp, cor, f) in new[] { (new Vector3(-1.2f, 2.0f, 1.8f), new Color(1f, 0.95f, 0.88f), 5f), (new Vector3(1.4f, 1.6f, 1.4f), new Color(0.85f, 0.9f, 1f), 3f), (new Vector3(0f, 2.2f, -1.2f), new Color(1f, 1f, 1f), 2f) }) {
      var lg = new GameObject("t19_luz_tmp"); var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 6f; l.intensity = f; l.color = cor; l.shadows = LightShadows.None;
      lg.transform.position = O + R * lp; Temp(lg);
    }
    string so = modo.Length > 6 ? modo.Substring(6) : null;   // fotos:<nome>
    foreach (var (nome, it) in Casos()) {
      if (so != null && !so.Split(',').Any(x => nome == x || (x.EndsWith("*") && nome.StartsWith(x.TrimEnd('*'))))) continue;
      string peg = Pegada(it);
      if (nome.StartsWith("vender_carretel")) it.uid = UidCarretel();
      var obj = Montar(it); Posar(peg, 0); Colocar(obj, peg, 0);
      var m = Medir(obj); log.AppendLine($"{nome} q0: {m.txt}");
      var mz = (an.GetBoneTransform(HumanBodyBones.LeftHand).position + an.GetBoneTransform(HumanBodyBones.RightHand).position) * 0.5f;
      var F = R * Vector3.forward;
      // câmera do jogo (CameraCena, "pipas": dist 3,1 m, giro −22°, alvo 1,05 m, câmera 1,4 m, fov 50)
      var dirJ = Quaternion.Euler(0f, -22f, 0f) * F; var posJ = O + dirJ * 3.1f + Vector3.up * 1.4f; var alvoJ = O + Vector3.up * 1.05f;
      if (Physics.Linecast(alvoJ, posJ, out var bate, ~0, QueryTriggerInteraction.Ignore)) posJ = bate.point + (alvoJ - posJ).normalized * 0.2f;
      Foto(cam, $"{nome}_jogo", posJ, alvoJ, 50f, 1100, 1000);
      Foto(cam, $"{nome}_maos_frente", mz + F * 0.75f, mz, 40f, 1000, 1000);
      Foto(cam, $"{nome}_maos_esq", mz + (Quaternion.AngleAxis(-55f, Vector3.up) * F * 0.55f) + Vector3.up * 0.15f, mz, 40f, 1000, 1000);
      Foto(cam, $"{nome}_maos_dir", mz + (Quaternion.AngleAxis(55f, Vector3.up) * F * 0.55f) + Vector3.up * 0.15f, mz, 40f, 1000, 1000);
      Foto(cam, $"{nome}_maos_cima", mz + F * 0.2f + Vector3.up * 0.55f, mz, 40f, 1000, 1000);
      // close de cada mão (zoom na pegada)
      foreach (var (lado, osso) in new[] { (0, HumanBodyBones.LeftHand), (1, HumanBodyBones.RightHand) }) {
        var (g, n) = Pega(lado); var h = an.GetBoneTransform(osso).position; var alvo = (g + h) * 0.5f;
        var lateral = (h - O); lateral.y = 0f; lateral = lateral - F * Vector3.Dot(lateral, F);
        Foto(cam, $"{nome}_zoom_{(lado == 0 ? "E" : "D")}_frente", alvo + F * 0.28f + lateral.normalized * 0.06f, alvo, 35f, 900, 900);
        Foto(cam, $"{nome}_zoom_{(lado == 0 ? "E" : "D")}_lado", alvo + lateral.normalized * 0.26f + F * 0.06f + Vector3.up * 0.05f, alvo, 35f, 900, 900);
      }
      Object.DestroyImmediate(obj);
    }
  }
  static string UidCarretel() {
    // o carretel nível 2 do save do Eduardo (com a linha instalada) — se não houver, o primeiro carretel com linha
    var save = JObject.Parse(System.IO.File.ReadAllText(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData) + "Low/Pipa Verse/Pipa Verse/save/jogador.json"));
    log.AppendLine("save: chaves " + string.Join(",", save.Properties().Select(p => p.Name)));
    return "";
  }

  static void Foto(Camera cam, string nome, Vector3 pos, Vector3 alvo, float fov, int W, int H) {
    cam.fieldOfView = fov; cam.transform.position = pos; cam.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 24) { msaaSamples = 8, sRGB = true });
    // a pele em modo de edição só é recalculada no próximo quadro do editor: desenha a malha "assada" da pose atual (a mesma que foi medida)
    var assadas = new List<GameObject>(); var smrs = avatar.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x => x.enabled).ToArray();
    foreach (var smr in smrs) { var mb = new Mesh(); smr.BakeMesh(mb, true);
      var go = new GameObject("t19_assada"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = smr.gameObject.layer; go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
      go.AddComponent<MeshFilter>().sharedMesh = mb; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = smr.sharedMaterials; assadas.Add(go); smr.enabled = false; }
    cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    foreach (var smr in smrs) smr.enabled = true; foreach (var go in assadas) { Object.DestroyImmediate(go.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(go); }
    var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply();
    System.IO.File.WriteAllBytes(DIR + "fotos2/" + nome + ".png", tx.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
  }
}

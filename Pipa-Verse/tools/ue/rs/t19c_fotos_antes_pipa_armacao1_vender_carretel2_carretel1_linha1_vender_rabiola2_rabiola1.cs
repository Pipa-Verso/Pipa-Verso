// T19 (21/10/2026, 3ª rodada) — loja de pipas: PEGADA de verdade, 0 arestas atravessando em TODOS os casos e quadros.
// Avatar do jogador (ficha do save, MontadorAvatar) no corpo da pose aprovada de cada item (PoseCalculadaGenies, igual ao jogo).
//  resolver:<pegada> : (1) lugar do objeto = lugar aprovado (antes2/) + uma correção rígida fixa escolhida entre candidatos, cada um
//                      avaliado com os dedos já fechados (0 arestas, palma/polegar/dedos encostando); (2) em CADA um dos 60 quadros, cada
//                      dedo abre o que atravessa e fecha junta por junta (MCP, PIP, DIP) até encostar na malha (≤ 1,2 mm), dentro dos
//                      limites da mão humana; grava novo2/pose_segurar_<pegada>.json e o lugar do objeto; mede os 60 quadros.
//  medir              : todos os casos (pipa, armação 1–4, carretel 1–4, linha 1–4, rabiola 1–4, os dois do print), 60 quadros
//  fotos[:lista]      : na própria Reelo Pipas (Interiores/Interior_pipas/cena): câmera do jogo (mesmo ângulo dos prints) + closes
//  cartoes            : o ícone do cartão de cada caso, montado pelo próprio VitrinePrevia.Criar (como no painel)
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
  const string NOVO = DIR + "novo2/", FOT = DIR + "fotos3/", APROV = DIR + "antes2/";
  const string RES = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/";
  const int CAM = 13;
  static Vector3 O = new Vector3(0f, 520f, 0f);
  static Quaternion R = Quaternion.Euler(0f, 180f, 0f);
  static readonly List<GameObject> temp = new List<GameObject>();
  static void Temp(GameObject g, int camada = CAM) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) { t.gameObject.hideFlags = HideFlags.HideAndDontSave; t.gameObject.layer = camada; } temp.Add(g); }
  static GameObject avatar; static Animator an; static PoseCalculadaGenies pose; static Fonte fonte; static MethodInfo lateUpd;
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static string modo;
  static int linhaDoSave = 2;   // nível da linha instalada no carretel nível 2 do save (lido em Run)

  // ---------------------------------------------------------------- casos
  static Catalogo.Item Item(string tipo, string eqTipo, int nivel, Color cor, string id = null, string oferta = "comprar") =>
    new Catalogo.Item { id = id ?? $"of_{eqTipo}_{nivel}", oferta = oferta, tipo = tipo, eqTipo = eqTipo, nivel = nivel, cor = cor, nome = eqTipo + " " + nivel };
  static readonly Color COR_ARM = new Color(0.78f, 0.62f, 0.42f);
  static string Pegada(Catalogo.Item it) => it.tipo == "rabiola" ? "rabiola" : it.tipo == "linha" ? "carretel" : it.tipo == "componente" && it.eqTipo == "armacao" ? "armacao" : "pipa";
  static string ClipeCorpo(string peg) => peg == "armacao" ? "pose_segurar_carretel" : "pose_segurar_" + peg;   // armação: o corpo da pose aprovada que fecha as mãos numa barra
  static string ArqPose(string peg) => "pose_segurar_" + peg;
  static string ArqLugar(string peg) => peg == "pipa" ? "pipa_na_mao" : "segurar_" + peg + "_na_mao";

  // ---------------------------------------------------------------- Run
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: só fora do Play";
    modo = "fotos:antes+pipa,armacao1,vender_carretel2,carretel1,linha1,vender_rabiola2,rabiola1";
    log.Clear();
    lateUpd = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
    var camGo = new GameObject("t19_cam_tmp"); camGo.hideFlags = HideFlags.HideAndDontSave; var cam = camGo.AddComponent<Camera>();
    cam.cullingMask = 1 << CAM; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0.918f, 0.694f); cam.nearClipPlane = 0.02f; cam.farClipPlane = 80f;
    try {
      System.IO.Directory.CreateDirectory(NOVO); System.IO.Directory.CreateDirectory(FOT);
      var save = JObject.Parse(System.IO.File.ReadAllText(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData) + "Low/Pipa Verse/Pipa Verse/save/jogador.json"));
      var def = (string)save["avatarGenies"];
      LerSaveCarretel(save);
      if (modo.StartsWith("fotos") || modo == "cartoes") {
        var ponto = GameObject.Find("Interiores")?.transform.Find("Interior_pipas/cena");
        if (ponto != null) { var f = ponto.forward; f.y = 0f; O = ponto.position; R = Quaternion.LookRotation(f.normalized, Vector3.up); log.AppendLine($"loja: cena em {O} frente {f.normalized}"); }
        else log.AppendLine("AVISO: Interiores/Interior_pipas/cena não achado; fotos no fundo liso");
      }
      if (modo == "cartoes") Cartoes(cam);
      else {
        avatar = PipaVerse.AvatarProprio.MontadorAvatar.Montar(def, "t19_avatar", new List<string>(), false); Temp(avatar);
        an = avatar.GetComponentInChildren<Animator>(true);
        avatar.transform.SetPositionAndRotation(O, R);
        pose = avatar.AddComponent<PoseCalculadaGenies>(); fonte = new Fonte { O = O, R = R }; pose.Configurar(fonte, avatar.transform);
        if (modo.StartsWith("resolver")) Resolver();
        else if (modo.StartsWith("medir")) MedirTudo(modo.Length > 6 ? modo.Substring(6) : null);
        else if (modo.StartsWith("fotos")) Fotos(cam);
      }
    } catch (System.Exception ex) { log.Append("ERRO " + ex); }
    finally { foreach (var g in temp) if (g) Object.DestroyImmediate(g); temp.Clear(); Object.DestroyImmediate(camGo); }
    System.IO.File.WriteAllText(DIR + "c_saida_" + modo.Replace(":", "_").Replace(",", "+").Replace("*", "") + ".txt", log.ToString());
    return log.ToString();
  }

  // o carretel nível 2 do save do Eduardo (o do print "Vender: Carretel nível 2") e a linha instalada nele
  static string uidCarretel = "";
  static void LerSaveCarretel(JObject save) {
    try {
      var itens = (JArray)save["equip"]?["itens"]; if (itens == null) return;
      var c = itens.FirstOrDefault(x => (string)x["tipo"] == "carretel" && (int)x["nivel"] == 2) ?? itens.FirstOrDefault(x => (string)x["tipo"] == "carretel");
      if (c == null) return; uidCarretel = (string)c["uid"];
      var l = itens.FirstOrDefault(x => (string)x["tipo"] == "linha" && (string)x["dentro"] == uidCarretel);
      linhaDoSave = l != null ? (int)l["nivel"] : 0;
      log.AppendLine($"save: carretel nível {(int)c["nivel"]} uid {uidCarretel}, linha instalada nível {linhaDoSave}");
    } catch (System.Exception e) { log.AppendLine("save: " + e.Message); }
  }

  // ---------------------------------------------------------------- pose (corpo do clipe aprovado + dedos do novo2/, se houver)
  static readonly Dictionary<string, JObject> jsons = new Dictionary<string, JObject>();
  static JObject Json(string caminho) {
    if (jsons.TryGetValue(caminho, out var j)) return j;
    j = System.IO.File.Exists(caminho) ? JObject.Parse(System.IO.File.ReadAllText(caminho).TrimStart('\uFEFF')) : null; jsons[caminho] = j; return j;
  }
  static bool semNovo;   // resolver: parte do aprovado (sem o novo2)
  static bool Instalado(string peg) => System.IO.File.Exists(RES + ArqPose(peg) + ".json") && Json(RES + ArqPose(peg) + ".json")?["t19c"] != null;
  static bool UsarNovo(string peg) => !semNovo && !Instalado(peg) && System.IO.File.Exists(NOVO + ArqPose(peg) + ".json");
  static Quaternion Rot(JObject j, int f, int i) { var r = (JArray)j["rot"]; int n = ((JArray)j["ossos"]).Count; int k = 4 * (f * n + i); return new Quaternion((float)r[k], (float)r[k + 1], (float)r[k + 2], (float)r[k + 3]); }
  // clipe aprovado (corpo): sempre o de antes2/ (o Resources pode já ter o novo instalado)
  static JObject Aprovado(string peg) => Json(APROV + ClipeCorpo(peg) + ".json");

  static void Posar(string peg, int q) {
    string clipe = Instalado(peg) ? ArqPose(peg) : ClipeCorpo(peg);
    fonte.clipe = clipe; fonte.q = q; fonte.O = O; fonte.R = R; avatar.transform.SetPositionAndRotation(O, R); lateUpd.Invoke(pose, null);
    if (Instalado(peg) && !semNovo) return;
    // o clipe do Resources pode ser o novo (instalado): para resolver, volta os dedos ao aprovado; para medir o novo2, põe os dedos do novo2
    JObject jRes = Json(RES + clipe + ".json"); JObject jAlvo = !semNovo && UsarNovo(peg) ? Json(NOVO + ArqPose(peg) + ".json") : Aprovado(peg);
    if (jAlvo == null || jRes == null || ReferenceEquals(jRes, jAlvo)) return;
    var ossos = ((JArray)jAlvo["ossos"]).Select(x => (string)x).ToList(); var ossosR = ((JArray)jRes["ossos"]).Select(x => (string)x).ToList();
    var alvo = new List<(Transform t, Quaternion r)>();
    for (int i = 0; i < ossos.Count; i++) {
      if (!ossos[i].Contains("Hand") || ossos[i].EndsWith("Hand")) continue;
      int iR = ossosR.IndexOf(ossos[i]); if (iR < 0) continue;
      var t = Osso(ossos[i]); if (t == null) continue;
      var dv = Rot(jRes, q, iR); var dn = Rot(jAlvo, q, i);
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
    string c = orig ? APROV + n + ".json" : !Instalado(peg) && System.IO.File.Exists(NOVO + n + ".json") ? NOVO + n + ".json" : RES + n + ".json";
    return System.IO.File.Exists(c) ? JsonUtility.FromJson<Dados>(System.IO.File.ReadAllText(c).TrimStart('\uFEFF')) : null;
  }
  static GameObject Montar(Catalogo.Item it) {
    string peg = Pegada(it);
    if (peg == "carretel" || peg == "rabiola") {
      var p = Resources.Load<GameObject>("Lojas/segurar_" + peg + "_na_mao");
      var g = new GameObject("segurar_" + peg); Object.Instantiate(p, g.transform, false);
      Jogo.ItemNaMao(g, peg, it);
      g.transform.localScale = Vector3.one * Lugar(peg, true).escala; Temp(g);
      return g;
    }
    GameObject k;
    if (peg == "armacao") { k = Pipa.ConstruirMalha(it.cor, baixo: it.cor, material: MaterialPipa.Papel, vitrine: true); VitrinePrevia.SoArmacao(k, it); }
    else { bool daSkin = it.tipo == "pipa" || it.tipo == "skin"; k = Pipa.ConstruirMalha(it.cor, baixo: daSkin ? it.CorBaixo : it.cor, material: daSkin ? it.material : MaterialPipa.Papel, vitrine: true); }
    Temp(k);
    return k;
  }
  static void Colocar(GameObject obj, string peg, int q, bool orig = false) {
    var d = Lugar(peg, orig); var qs = d.q; int a = q % d.quadros;
    System.Func<int, Vector3> V = k => new Vector3(qs[9 * a + k], qs[9 * a + k + 1], qs[9 * a + k + 2]);
    obj.transform.SetPositionAndRotation(O + R * V(0), Quaternion.LookRotation(R * V(6), R * V(3)));
    obj.transform.localScale = Vector3.one * d.escala;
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
  static string Mm(float d) => d >= 0.0199f ? ">20" : (d * 1000f).ToString("F1");
  static Bounds objB;
  class Medida { public string txt; public int cruz, cruzCorpo; public float dE, dD; public int[] dedosCont = new int[2]; public float[] polegar = new float[2], palma = new float[2]; public float[,] dmin = new float[2, 6]; public int[,] cz = new int[2, 6]; }
  static Medida Medir(GameObject obj) {
    LerMaos(); Grade(obj, BoundsMaos());
    var md = new Medida();
    objB = new Bounds(); bool tem = false; for (int t = 0; t < T.Count; t++) { if (!tem) { objB = new Bounds(T[t], Vector3.zero); tem = true; } else objB.Encapsulate(T[t]); }
    objB.Expand(0.04f);
    var dv = new float[vm.Count]; var pv = new Vector3[vm.Count];
    for (int i = 0; i < vm.Count; i++) { pv[i] = P(i); dv[i] = objB.Contains(pv[i]) ? Dist(pv[i], 0.02f) : 1f; }
    var dmin = md.dmin; int[,] cz = md.cz;
    for (int l = 0; l < 2; l++) for (int f = 0; f < 6; f++) dmin[l, f] = 1f;
    for (int i = 0; i < vm.Count; i++) { int f = vm[i].dedo + 1; if (dv[i] < dmin[vm[i].lado, f]) dmin[vm[i].lado, f] = dv[i]; }
    foreach (var (a, b) in arestas) {
      if (!objB.Contains(pv[a]) && !objB.Contains(pv[b])) continue;
      if (CortaObj(pv[a], pv[b])) { cz[vm[a].lado, vm[a].dedo + 1]++; }
    }
    var s = new System.Text.StringBuilder(); int cruzT = 0;
    for (int lado = 0; lado < 2; lado++) {
      float d = 1f; int c = 0; for (int f = 0; f < 6; f++) { d = Mathf.Min(d, dmin[lado, f]); c += cz[lado, f]; }
      cruzT += c; if (lado == 0) md.dE = d; else md.dD = d;
      md.palma[lado] = dmin[lado, 0]; md.polegar[lado] = dmin[lado, 1];
      for (int f = 2; f < 6; f++) if (dmin[lado, f] <= 0.003f && cz[lado, f] == 0) md.dedosCont[lado]++;
      s.Append($"mão {(lado == 0 ? "E" : "D")}: {Mm(d)} mm, {c} arestas atravessando [");
      for (int f = 0; f < 6; f++) s.Append($"{(f == 0 ? "palma" : DEDOS[f - 1])} {Mm(dmin[lado, f])}{(cz[lado, f] > 0 ? "/" + cz[lado, f] + "x" : "")} ");
      s.Append("]; ");
    }
    int cc = 0; float dc = 1f;
    for (int i = 0; i < corpoV.Count; i++) if (objB.Contains(corpoV[i])) { float d = Dist(corpoV[i], 0.02f); if (d < dc) dc = d; }
    foreach (var (a, b) in corpoA) if ((objB.Contains(corpoV[a]) || objB.Contains(corpoV[b])) && CortaObj(corpoV[a], corpoV[b])) cc++;
    s.Append($"corpo: {Mm(dc)} mm, {cc} arestas atravessando");
    md.txt = s.ToString(); md.cruz = cruzT; md.cruzCorpo = cc;
    return md;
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
  static float MUDA_MAX = 60f; const float MUDA_MAX_POL = 80f, ENCOSTO = 0.0012f;
  static Vector3 Ponta(Dedo d) {
    var dir = (d.b[2].position - d.b[1].position).normalized; float melhor = 0f; var p = d.b[2].position + dir * 0.015f;
    if (vDedo.TryGetValue((d.lado, d.dedo), out var l)) foreach (var i in l) if (vm[i].seg == 2) { var w = P(i); float s = (w - d.b[2].position).sqrMagnitude; if (s > melhor) { melhor = s; p = w; } }
    return p;
  }
  static Vector3[] Segs(Dedo d) => new[] { d.b[0].position - d.mao.position, d.b[1].position - d.b[0].position, d.b[2].position - d.b[1].position, Ponta(d) - d.b[2].position };
  static Vector3 Eixo(Dedo d) {
    var s = Segs(d); var a = Vector3.zero; for (int k = 1; k < 4; k++) a += Vector3.Cross(s[k - 1], s[k]).normalized * Vector3.Angle(s[k - 1], s[k]);
    if (a.magnitude < 3f) {
      var k1 = Osso((d.lado == 0 ? "LeftHand" : "RightHand") + "Pinky1").position - Osso((d.lado == 0 ? "LeftHand" : "RightHand") + "Index1").position;
      return k1.normalized * (d.lado == 0 ? 1f : -1f);
    }
    return a.normalized;
  }
  static float[] Flexao(Dedo d, Vector3 A) { var s = Segs(d); return new[] { Vector3.SignedAngle(s[0], s[1], A), Vector3.SignedAngle(s[1], s[2], A), Vector3.SignedAngle(s[2], s[3], A) }; }
  static void Aplicar(Dedo d, Quaternion[] orig, Vector3 A, float[] th) {
    for (int k = 0; k < 3; k++) d.b[k].rotation = orig[k];
    for (int k = 0; k < 3; k++) if (th[k] != 0f) d.b[k].rotation = Quaternion.AngleAxis(th[k], A) * d.b[k].rotation;
  }
  static Dictionary<(int, int), List<int>> vDedo = new Dictionary<(int, int), List<int>>(); static Dictionary<(int, int), List<(int, int)>> aDedo = new Dictionary<(int, int), List<(int, int)>>();
  static void IndicesDedos() {
    vDedo.Clear(); aDedo.Clear();
    for (int i = 0; i < vm.Count; i++) { var k = (vm[i].lado, vm[i].dedo); if (!vDedo.TryGetValue(k, out var l)) vDedo[k] = l = new List<int>(); l.Add(i); }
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
  // pior flexão/giro registrado (biomecânica dos dedos)
  static readonly Dictionary<string, float[]> bioMin = new Dictionary<string, float[]>(), bioMax = new Dictionary<string, float[]>(); static float bioBeta = 0f; static int naoSai = 0;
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
      for (float t = 1f; t <= mm + 0.01f; t += 1f) { for (int k = 0; k < 3; k++) th[k] = Mathf.Max(lo[k], -t); Aplicar(d, orig, A, th); if (!CruzaDedo(d, 0)) { saiu = true; break; } }
      if (!saiu) { Aplicar(d, orig, A, new float[3]); naoSai++; return $"{DEDOS[d.dedo]}{(d.lado == 0 ? "E" : "D")}: NÃO SAI (atravessa aberto) {ini}"; }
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
        if (c2 == 0 && d2 < d1) { th = thB; d1 = d2; c1 = c2; } else { beta = 0f; Aplicar(d, orig, A, th); }
      } else beta = 0f;
    }
    if (d1 > 0.006f) { th = aberto; beta = 0f; Aplicar(d, orig, A, th); (d1, c1) = MedirDedo(d, 0); }   // não alcança o objeto: fica como estava (sem atravessar)
    var phi2 = Flexao(d, A);
    string chave = $"{DEDOS[d.dedo]}{(d.lado == 0 ? "E" : "D")}";
    if (!bioMin.ContainsKey(chave)) { bioMin[chave] = new[] { 999f, 999f, 999f }; bioMax[chave] = new[] { -999f, -999f, -999f }; }
    for (int k = 0; k < 3; k++) { bioMin[chave][k] = Mathf.Min(bioMin[chave][k], phi2[k]); bioMax[chave][k] = Mathf.Max(bioMax[chave][k], phi2[k]); }
    bioBeta = Mathf.Max(bioBeta, Mathf.Abs(beta));
    return $"{chave}: {ini} → {Mm(d1)}{(c1 > 0 ? "/" + c1 + "x" : "")} Δ=({th[0]:F0},{th[1]:F0},{th[2]:F0})°{(beta != 0f ? $" base girada {beta:F0}°" : "")} flexão=({phi2[0]:F0},{phi2[1]:F0},{phi2[2]:F0})°";
  }
  static List<string> ResolverDedos() {
    var linhas = new List<string>();
    foreach (var d in Dedos().OrderBy(x => x.dedo == 0 ? 1 : 0)) linhas.Add(ResolverDedo(d));   // polegar por último
    return linhas;
  }

  // ---------------------------------------------------------------- pipa / armação: geometria
  static Vector3 Centro(int lado, int dedo, int seg) { var s = Vector3.zero; int n = 0; for (int i = 0; i < vm.Count; i++) if (vm[i].lado == lado && vm[i].dedo == dedo && vm[i].seg == seg) { s += P(i); n++; } return n > 0 ? s / n : Vector3.zero; }
  static Vector3 AvL(Vector3 w) => Quaternion.Inverse(R) * (w - O);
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
    var hist = new Dictionary<int, int>(); foreach (var v in varetaV) if (Mathf.Abs(v.x) > meiaLarg * 0.3f) { int h = Mathf.RoundToInt(v.y * 200f); hist[h] = hist.TryGetValue(h, out var c) ? c + 1 : 1; }
    yCruz = hist.OrderByDescending(x => x.Value).First().Key / 200f;
  }
  static Vector3 NaVareta(float x) {
    var s = Vector3.zero; int n = 0; foreach (var v in varetaV) if (Mathf.Abs(v.x - x) < 0.006f && Mathf.Abs(v.y - yCruz) < 0.03f) { s += v; n++; }
    return n > 0 ? s / n : new Vector3(x, yCruz, 0f);
  }

  // lugar base por quadro (o aprovado) e a correção fixa (t no referencial do objeto, giro e em graus)
  static void Base(GameObject obj, string peg, int q, out Vector3 pos, out Quaternion rot) {
    if (peg == "armacao") { BaseArmacao(q, out pos, out rot); return; }
    var d = Lugar(peg, true); var qs = d.q; int a = q % d.quadros;
    System.Func<int, Vector3> V = kk => new Vector3(qs[9 * a + kk], qs[9 * a + kk + 1], qs[9 * a + kk + 2]);
    pos = O + R * V(0); rot = Quaternion.LookRotation(R * V(6), R * V(3));
  }
  static Vector3 pivoLocal;   // centro do objeto (no referencial dele, escala da malha): o giro da correção é em volta dele
  static void PorCorr(GameObject obj, string peg, int q, Vector3 t, Vector3 e) {
    Base(obj, peg, q, out var p0, out var r0);
    float esc = peg == "pipa" || peg == "armacao" ? 0.6f : Lugar(peg, true).escala;
    var rq = Quaternion.Euler(e);
    obj.transform.SetPositionAndRotation(p0 + r0 * (t + (pivoLocal - rq * pivoLocal) * esc), r0 * rq);
    obj.transform.localScale = Vector3.one * esc;
  }
  static void MedirPivo(GameObject obj) {
    var gp = obj.transform.position; var gr = obj.transform.rotation; var gs = obj.transform.localScale;
    obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); obj.transform.localScale = Vector3.one;
    var rs = obj.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
    pivoLocal = bb.center;
    obj.transform.SetPositionAndRotation(gp, gr); obj.transform.localScale = gs;
  }

  // armação: no corpo da pose aprovada do carretel, a vareta de atravessado no eixo que as mãos fecham
  static GameObject carretelRef;
  static void BaseArmacao(int q, out Vector3 pos, out Quaternion rot) {
    if (carretelRef == null) carretelRef = Montar(Item("linha", "linha", 1, Color.white));
    Colocar(carretelRef, "carretel", q, true);
    var pts = new List<Vector3>();
    foreach (var r in carretelRef.GetComponentsInChildren<MeshFilter>()) if (r.sharedMesh != null && r.sharedMesh.isReadable && !r.name.Contains("_1")) { var M = r.transform.localToWorldMatrix; foreach (var v in r.sharedMesh.vertices) pts.Add(M.MultiplyPoint3x4(v)); }
    var c = Vector3.zero; foreach (var p in pts) c += p; c /= pts.Count;
    var e = R * Vector3.right; for (int it = 0; it < 30; it++) { var n = Vector3.zero; foreach (var p in pts) { var x = p - c; n += x * Vector3.Dot(x, e); } e = n.normalized; }
    if (Vector3.Dot(e, R * Vector3.right) < 0f) e = -e;
    // a vareta de atravessado: o centro dela no meio do eixo, ao longo dele; o topo da armação para cima, a frente para longe do corpo
    var pE = NaVareta(-meiaLarg * 0.35f) * 0.6f; var pD = NaVareta(meiaLarg * 0.35f) * 0.6f;
    var q0 = Quaternion.FromToRotation((pD - pE).normalized, e);
    float melhor = -2f; Quaternion qm = q0;
    for (float g = -180f; g < 180f; g += 1f) { var qq = Quaternion.AngleAxis(g, e) * q0; float sc = Vector3.Dot(qq * Vector3.up, Vector3.up) + 0.3f * Vector3.Dot(qq * Vector3.forward, R * Vector3.forward); if (sc > melhor) { melhor = sc; qm = qq; } }
    rot = qm; pos = c - qm * ((pE + pD) * 0.5f);
  }

  // ---------------------------------------------------------------- escolha do lugar (q0): candidatos avaliados com os dedos fechados
  static float Nota(Medida m, string peg) {
    float s = 1000f * (m.cruz + m.cruzCorpo);
    for (int l = 0; l < 2; l++) {
      bool apoio = peg == "rabiola" && l == 0;   // rabiola: a mão esquerda apoia os laços por baixo (palma para cima)
      float toque = Mathf.Min(m.palma[l], Mathf.Min(m.polegar[l], m.dmin[l, 2]));
      s += Mathf.Max(0f, Mathf.Min(m.dE, m.dD) * 0f);
      s += Mathf.Max(0f, (l == 0 ? m.dE : m.dD) - 0.0015f) * 4000f;   // a mão encosta
      if (!apoio) { s += Mathf.Max(0f, m.polegar[l] - 0.003f) * 6000f; s += (4 - m.dedosCont[l]) * 4f; }
      else s += (3 - Mathf.Min(3, m.dedosCont[l])) * 3f;
    }
    return s;
  }
  static Medida AvaliarQ0(GameObject obj, string peg, Vector3 t, Vector3 e, bool det, out List<string> linhas) {
    semNovo = true; Posar(peg, 0); PorCorr(obj, peg, 0, t, e);
    LerMaos(); IndicesDedos(); Grade(obj, BoundsMaos());
    linhas = ResolverDedos();
    var m = Medir(obj);
    return m;
  }

  // custo rápido (sem fechar os dedos) para gerar candidatos: palma/polegar sem atravessar e perto, corpo livre
  static List<(Vector3 t, Vector3 e, float c)> Candidatos(GameObject obj, string peg) {
    semNovo = true; Posar(peg, 0); PorCorr(obj, peg, 0, Vector3.zero, Vector3.zero); LerMaos();
    // grade do objeto no referencial dele (uma vez)
    var gp = obj.transform.position; var gr = obj.transform.rotation; var gs = obj.transform.localScale;
    obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); obj.transform.localScale = Vector3.one;
    Grade(obj, new Bounds(pivoLocal, Vector3.one * 4f));   // a malha pode estar longe da origem (nó do glTF)
    obj.transform.SetPositionAndRotation(gp, gr); obj.transform.localScale = gs;
    float esc = gs.x;
    var arPalma = new List<(int, int)>[2] { new List<(int, int)>(), new List<(int, int)>() }; foreach (var (x, y) in arestas) if (vm[x].dedo <= 0 || vm[y].dedo <= 0) arPalma[vm[x].lado].Add((x, y));
    var arDed = new List<(int, int)>[2] { new List<(int, int)>(), new List<(int, int)>() }; foreach (var (x, y) in arestas) if (vm[x].dedo > 0 && vm[y].dedo > 0) arDed[vm[x].lado].Add((x, y));
    var palma = new List<int>[2] { new List<int>(), new List<int>() }; for (int i = 0; i < vm.Count; i++) if (vm[i].dedo < 0 || (vm[i].dedo > 0 && vm[i].seg == 0)) palma[vm[i].lado].Add(i);
    var pol = new List<int>[2] { new List<int>(), new List<int>() }; for (int i = 0; i < vm.Count; i++) if (vm[i].dedo == 0 && vm[i].seg >= 1) pol[vm[i].lado].Add(i);
    var bk = new Bounds(gp, Vector3.one * 1.0f); var corpoPerto = new List<(Vector3, Vector3)>(); foreach (var (x, y) in corpoA) if (bk.Contains(corpoV[x])) corpoPerto.Add((corpoV[x], corpoV[y]));
    var res = new List<(Vector3, Vector3, float)>();
    // pipa/armação: várias partidas (giros diferentes), a busca local a partir de cada uma
    var partidas = new List<(Vector3 t, Vector3 e, int v)>();
    if (peg == "pipa" || peg == "armacao") {
      foreach (var yaw in new[] { -12f, 0f, 12f }) foreach (var roll in new[] { -8f, 0f, 8f }) foreach (var pit in new[] { 0f })
        partidas.Add((peg == "pipa" ? new Vector3(-0.05f, 0.015f, 0f) : Vector3.zero, new Vector3(pit, yaw, roll), 0));
      partidas.Add((Vector3.zero, Vector3.zero, 1)); partidas.Add((Vector3.zero, Vector3.zero, 2));
    } else foreach (var v in new[] { 0, 1, 2 }) partidas.Add((Vector3.zero, Vector3.zero, v));
    var achados = new List<(Vector3, Vector3, float)>();
    foreach (var (tIni, eIni, variante) in partidas) {
      float Custo(Vector3 t, Vector3 e) {
        PorCorr(obj, peg, 0, t, e); var M = obj.transform.worldToLocalMatrix; float c = 0f;
        for (int lado = 0; lado < 2; lado++) {
          int cruz = 0; foreach (var (x, y) in arPalma[lado]) if (CortaObj(M.MultiplyPoint3x4(P(x)), M.MultiplyPoint3x4(P(y)))) cruz++;
          int cruzD = 0; foreach (var (x, y) in arDed[lado]) if (CortaObj(M.MultiplyPoint3x4(P(x)), M.MultiplyPoint3x4(P(y)))) cruzD++;
          float mp = 0.04f / esc; foreach (var i in palma[lado]) { float x = Dist(M.MultiplyPoint3x4(P(i)), mp); if (x < mp) mp = x; }
          float mt = 0.04f / esc; foreach (var i in pol[lado]) { float x = Dist(M.MultiplyPoint3x4(P(i)), mt); if (x < mt) mt = x; }
          mp *= esc; mt *= esc;
          bool apoio = peg == "rabiola" && lado == 0;
          float alvoP = variante == 0 ? 0.0015f : variante == 1 ? 0.004f : 0.008f;   // a palma encostando mais ou menos (os dedos fecham depois)
          c += cruz * 6f + cruzD * (peg == "rabiola" || peg == "carretel" ? 2f : 0.6f) + Mathf.Max(0f, mp - alvoP) * 600f;
          if (!apoio) c += Mathf.Max(0f, mt - 0.006f) * (peg == "pipa" || peg == "armacao" ? 500f : 150f);
          if (peg == "pipa" || peg == "armacao") {
            // a palma bem na borda/vareta e os quatro dedos perto da malha (para fecharem nela)
            c += Mathf.Max(0f, mp - 0.003f) * 1500f;
            for (int f = 1; f < 5; f++) foreach (int sg in new[] { 0, 1 }) {
              var cf = M.MultiplyPoint3x4(Centro(lado, f, sg)); float df = Dist(cf, 0.03f / esc) * esc;
              c += Mathf.Max(0f, df - (variante == 2 ? 0.02f : 0.012f)) * 150f;
            }
          }
        }
        int cc = 0; foreach (var (x, y) in corpoPerto) if (CortaObj(M.MultiplyPoint3x4(x), M.MultiplyPoint3x4(y))) cc++;
        c += cc * 6f + t.magnitude * 2f + e.magnitude * 0.01f;
        return c;
      }
      Vector3 T0 = tIni, E0 = eIni; float best = Custo(T0, E0);
      var passos = peg == "pipa" || peg == "armacao" ? new[] { (0.015f, 4f), (0.006f, 1.5f), (0.002f, 0.5f) } : new[] { (0.01f, 4f), (0.005f, 2f), (0.0025f, 1f), (0.001f, 0.4f), (0.0005f, 0.2f) };
      foreach (var (pt, pr) in passos) {
        bool melhorou = true; int voltas = 0;
        while (melhorou && voltas++ < 12) {
          melhorou = false;
          for (int kk = 0; kk < 6; kk++) foreach (float sg in new[] { 1f, -1f }) {
            var t2 = T0; var e2 = E0; if (kk < 3) t2[kk] += sg * pt; else e2[kk - 3] += sg * pr;
            float c2 = Custo(t2, e2); if (c2 < best - 1e-5f) { best = c2; T0 = t2; E0 = e2; melhorou = true; }
          }
        }
      }
      achados.Add((T0, E0, best));
    }
    // os melhores (distintos)
    foreach (var a in achados.OrderBy(x => x.Item3)) {
      if (res.Any(r => (r.Item1 - a.Item1).magnitude < 0.004f && (r.Item2 - a.Item2).magnitude < 2f)) continue;
      res.Add(a); log.AppendLine($"  candidato: T={a.Item1.ToString("F4")} giro={a.Item2.ToString("F1")} custo {a.Item3:F3}");
      if (res.Count >= (peg == "pipa" || peg == "armacao" ? 6 : 3)) break;
    }
    res.Add((Vector3.zero, Vector3.zero, -1f));   // o lugar aprovado, sem correção
    if (peg == "rabiola")   // e pequenos deslocamentos em volta do aprovado (a pinça da mão direita na linha fica)
      foreach (var d in new[] { 0.002f, 0.004f, -0.002f, -0.004f }) for (int k = 0; k < 3; k++) { var t = Vector3.zero; t[k] = d; res.Add((t, Vector3.zero, -1f)); }
    return res;
  }

  // ---------------------------------------------------------------- resolver
  static readonly string[] PEGADAS = { "carretel", "rabiola", "pipa", "armacao" };
  static Catalogo.Item ItemDe(string peg) => peg == "carretel" ? Item("linha", "linha", 1, Color.white) : peg == "rabiola" ? Item("rabiola", "rabiola", 1, Color.white)
    : peg == "armacao" ? Item("componente", "armacao", 1, COR_ARM) : Item("pipa", "pipa", 1, Color.white);

  static void Resolver() {
    var partes = modo.Split(':'); string so = partes.Length > 1 ? partes[1] : null;
    var relogio = System.Diagnostics.Stopwatch.StartNew();
    foreach (var peg in PEGADAS) {
      if (so != null && peg != so) continue;
      jsons.Clear(); bioMin.Clear(); bioMax.Clear(); bioBeta = 0f; naoSai = 0;
      MUDA_MAX = peg == "armacao" ? 85f : 60f;
      var it = ItemDe(peg);
      var jv = Aprovado(peg);
      var jn = (JObject)jv.DeepClone(); jn["acao"] = (string)jv["acao"] + "_T19c_pegada"; jn["t19c"] = "21/10/2026: dedos encostando no objeto sem atravessar, resolvido quadro a quadro (tools/agentes_21-10/T19_inventario_pipa/t19c.cs)";
      var ossos = ((JArray)jv["ossos"]).Select(x => (string)x).ToList(); int nO = ossos.Count; var rotN = (JArray)jn["rot"];
      int nq = (int)jv["quadros"];
      log.AppendLine($"== {peg} (corpo do clipe aprovado {ClipeCorpo(peg)}, {nq} quadros)");
      var obj = Montar(it);
      if (peg == "pipa" || peg == "armacao") { LerPipa(obj); log.AppendLine($"  pipa: meia largura {meiaLarg:F3} yCruz {yCruz:F3} (malha, escala 1)"); }
      MedirPivo(obj);
      // 1) candidatos e escolha com os dedos fechados (q0)
      float melhor = float.MaxValue; Vector3 tB = Vector3.zero, eB = Vector3.zero;
      var cands = new List<(Vector3, Vector3, float)>();
      if (partes.Length > 2) {   // lugar já escolhido numa rodada anterior: resolver:<pegada>:tx;ty;tz;ex;ey;ez
        var v = partes[2].Split(';').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        tB = new Vector3(v[0], v[1], v[2]); eB = new Vector3(v[3], v[4], v[5]); melhor = 0f;
        log.AppendLine($"  lugar dado (escolhido antes entre os candidatos): T={tB.ToString("F4")} giro={eB.ToString("F1")}");
      } else cands = Candidatos(obj, peg);
      foreach (var (t, e, c) in cands) {
        foreach (var dz in peg == "pipa" ? new[] { 0f, -0.003f, 0.003f } : new[] { 0f }) {
          var t2 = t + new Vector3(0f, 0f, dz);
          var m = AvaliarQ0(obj, peg, t2, e, false, out var ls);
          float n = Nota(m, peg);
          log.AppendLine($"  avaliado T={t2.ToString("F4")} giro={e.ToString("F1")}: nota {n:F1} | {m.txt} | dedos encostando E {m.dedosCont[0]} D {m.dedosCont[1]}");
          if (n < melhor) { melhor = n; tB = t2; eB = e; }
        }
      }
      log.AppendLine($"  ESCOLHIDO T={tB.ToString("F4")} giro={eB.ToString("F1")} nota {melhor:F1}  [{relogio.Elapsed.TotalSeconds:F0} s]");
      // 2) os 60 quadros, um por um
      var lugarQ = new float[nq * 9];
      var delta = new Quaternion[nq, nO];
      for (int q = 0; q < nq; q++) {
        for (int i = 0; i < nO; i++) delta[q, i] = Quaternion.identity;
        // se algum dedo não consegue sair da malha neste quadro, o objeto desliza até 3 mm (invisível) e resolve de novo
        List<string> linhas = null; List<Dedo> dedos = null; Dictionary<Transform, Quaternion> antes = null; float desliz = 0f;
        foreach (var dz in new[] { 0f, -0.0005f, 0.0005f, -0.001f, 0.001f, -0.0015f, 0.0015f, -0.002f, 0.002f }) {
          semNovo = true; Posar(peg, q); PorCorr(obj, peg, q, tB + new Vector3(0f, 0f, dz), eB);
          LerMaos(); IndicesDedos(); Grade(obj, BoundsMaos());
          dedos = Dedos(); antes = new Dictionary<Transform, Quaternion>();
          foreach (var d in dedos) foreach (var bb in d.b) antes[bb] = bb.rotation;
          linhas = ResolverDedos(); desliz = dz;
          var mq = Medir(obj);
          // a pele de verdade (malha assada, pesos misturados nas juntas) pode passar um pouco da aproximação rígida do resolvedor:
          // o dedo que ainda atravessa abre mais 1,5° por junta, até sair (no máximo 9°)
          for (int ab = 0; ab < 6 && mq.cruz > 0; ab++) {
            bool algum = false;
            foreach (var d in dedos) if (mq.cz[d.lado, d.dedo + 1] > 0) { var A = Eixo(d); foreach (var bb in d.b) bb.rotation = Quaternion.AngleAxis(-1.5f, A) * bb.rotation; algum = true; }
            if (!algum) break;
            mq = Medir(obj);
          }
          if (mq.cruz == 0 && mq.cruzCorpo == 0) break;
          log.AppendLine($"  q{q} desliza {dz * 1000f:F0} mm: ainda {mq.cruz} arestas — tenta outro");
        }
        if (desliz != 0f) log.AppendLine($"  q{q}: objeto deslizado {desliz * 1000f:F0} mm");
        foreach (var d in dedos) foreach (var bb in d.b) { int i = ossos.IndexOf(bb.name); if (i >= 0) delta[q, i] = Quaternion.Inverse(R) * bb.rotation * Quaternion.Inverse(antes[bb]) * R; }
        var o = AvL(obj.transform.position); var esc = obj.transform.localScale.x; var y = Quaternion.Inverse(R) * obj.transform.up * esc; var z = Quaternion.Inverse(R) * obj.transform.forward * esc;
        lugarQ[9 * q] = o.x; lugarQ[9 * q + 1] = o.y; lugarQ[9 * q + 2] = o.z; lugarQ[9 * q + 3] = y.x; lugarQ[9 * q + 4] = y.y; lugarQ[9 * q + 5] = y.z; lugarQ[9 * q + 6] = z.x; lugarQ[9 * q + 7] = z.y; lugarQ[9 * q + 8] = z.z;
        if (q % 15 == 0) { log.AppendLine($"  q{q} dedos: " + string.Join(" | ", linhas)); log.AppendLine($"  q{q} medida: {Medir(obj).txt}  [{relogio.Elapsed.TotalSeconds:F0} s]"); }
      }
      // grava
      void GravarPose() {
        for (int q = 0; q < nq; q++) for (int i = 0; i < nO; i++) {
          if (!ossos[i].Contains("Hand") || ossos[i].EndsWith("Hand")) continue;
          var dn = delta[q, i] * Rot(jv, q, i); int k = 4 * (q * nO + i);
          rotN[k] = System.Math.Round(dn.x, 6); rotN[k + 1] = System.Math.Round(dn.y, 6); rotN[k + 2] = System.Math.Round(dn.z, 6); rotN[k + 3] = System.Math.Round(dn.w, 6);
        }
        System.IO.File.WriteAllText(NOVO + ArqPose(peg) + ".json", jn.ToString(Newtonsoft.Json.Formatting.None));
        jsons.Clear();
      }
      // sem tremor: a correção de cada osso é suavizada no tempo (média de 7 quadros, o laço é circular)
      {
        var sm = new Quaternion[nq, nO];
        for (int q = 0; q < nq; q++) for (int i = 0; i < nO; i++) {
          var c = delta[q, i]; Vector4 acc = Vector4.zero;
          for (int w = -3; w <= 3; w++) { var x = delta[(q + w + nq) % nq, i]; if (Quaternion.Dot(x, c) < 0f) x = new Quaternion(-x.x, -x.y, -x.z, -x.w); acc += new Vector4(x.x, x.y, x.z, x.w); }
          acc.Normalize(); sm[q, i] = new Quaternion(acc.x, acc.y, acc.z, acc.w);
        }
        delta = sm;
      }
      GravarPose();
      {
        // o lugar do objeto já vale; confere cada quadro com a malha de verdade e abre 1,5° o dedo que ainda atravessar
        var lj0 = new JObject { ["quadros"] = nq, ["escala"] = peg == "pipa" || peg == "armacao" ? 0.6f : Lugar(peg, true).escala, ["q"] = new JArray(lugarQ.Select(v => (object)System.Math.Round(v, 6)).ToArray()) };
        System.IO.File.WriteAllText(NOVO + ArqLugar(peg) + ".json", lj0.ToString(Newtonsoft.Json.Formatting.None));
        semNovo = false; int corrigidos = 0;
        for (int q = 0; q < nq; q++) {
          Posar(peg, q); Colocar(obj, peg, q); var mq = Medir(obj);
          if (mq.cruz == 0) continue;
          var dedos2 = Dedos(); var antes2 = new Dictionary<Transform, Quaternion>(); foreach (var d in dedos2) foreach (var bb in d.b) antes2[bb] = bb.rotation;
          for (int ab = 0; ab < 8 && mq.cruz > 0; ab++) {
            bool algum = false;
            foreach (var d in dedos2) if (mq.cz[d.lado, d.dedo + 1] > 0) { var A = Eixo(d); foreach (var bb in d.b) bb.rotation = Quaternion.AngleAxis(-1.5f, A) * bb.rotation; algum = true; }
            if (!algum) break;
            mq = Medir(obj);
          }
          foreach (var d in dedos2) foreach (var bb in d.b) { int i = ossos.IndexOf(bb.name); if (i >= 0) delta[q, i] = Quaternion.Inverse(R) * bb.rotation * Quaternion.Inverse(antes2[bb]) * R * delta[q, i]; }
          corrigidos++;
          log.AppendLine($"  suavizado q{q}: dedo aberto até sair (agora {mq.cruz} arestas)");
        }
        log.AppendLine($"  suavização: {corrigidos} quadros precisaram abrir um dedo");
        GravarPose(); semNovo = true;
      }
      float escG = peg == "pipa" || peg == "armacao" ? 0.6f : Lugar(peg, true).escala;
      var lj = new JObject { ["quadros"] = nq, ["escala"] = escG, ["t19c"] = $"21/10/2026: lugar aprovado + correção T={tB.ToString("F4")} giro={eB.ToString("F1")} (t19c.cs)", ["q"] = new JArray(lugarQ.Select(v => (object)System.Math.Round(v, 6)).ToArray()) };
      System.IO.File.WriteAllText(NOVO + ArqLugar(peg) + ".json", lj.ToString(Newtonsoft.Json.Formatting.None));
      jsons.Clear();
      log.AppendLine($"  biomecânica dos dedos (flexão absoluta MCP/PIP/DIP, graus; limites dedo MCP −15…90, PIP 0…105, DIP −5…80; polegar −20…50, −10…60, −15…80); giro de base máx {bioBeta:F0}° (≤ 15° dedos, ≤ 40° polegar); dedos que não saíram: {naoSai}");
      foreach (var kv in bioMin) log.AppendLine($"    {kv.Key}: {kv.Value[0]:F0}…{bioMax[kv.Key][0]:F0} / {kv.Value[1]:F0}…{bioMax[kv.Key][1]:F0} / {kv.Value[2]:F0}…{bioMax[kv.Key][2]:F0}");
      Object.DestroyImmediate(obj);
      if (carretelRef != null) { Object.DestroyImmediate(carretelRef); carretelRef = null; }
      log.AppendLine($"  {peg}: {relogio.Elapsed.TotalSeconds:F0} s");
      semNovo = false;
      MedirTudo(peg);
    }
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
    // os dois cartões do print do Eduardo: o carretel nível 2 dele (com a linha instalada, "não vende") e a rabiola nível 2 à venda
    ("vender_carretel2", new Catalogo.Item { id = "vender_eq_" + uidCarretel, uid = uidCarretel, oferta = "vender", tipo = "linha", eqTipo = "carretel", nivel = 2, linhaNivel = linhaDoSave, cor = Color.white, nome = "Vender: Carretel nível 2" }),
    ("vender_rabiola2", new Catalogo.Item { id = "vender_eq_rabiola_2", oferta = "vender", tipo = "rabiola", eqTipo = "rabiola", nivel = 2, cor = Color.white, nome = "Vender: Rabiola nível 2" }),
  };
  static void MedirTudo(string so) {
    int falhas = 0;
    foreach (var (nome, it) in Casos()) {
      string peg = Pegada(it);
      if (so != null && peg != so) continue;
      if (!Instalado(peg) && !UsarNovo(peg) && peg == "armacao") { log.AppendLine($"-- {nome}: sem lugar da armação ainda"); continue; }
      var obj = Montar(it);
      int piorC = 0, piorCorpo = 0, minContE = 9, minContD = 9; float piorE = 0f, piorD = 0f, piorPolE = 0f, piorPolD = 0f; string q0 = "";
      for (int q = 0; q < 60; q++) {
        Posar(peg, q); Colocar(obj, peg, q); var m = Medir(obj);
        piorC = Mathf.Max(piorC, m.cruz); piorCorpo = Mathf.Max(piorCorpo, m.cruzCorpo); piorE = Mathf.Max(piorE, m.dE); piorD = Mathf.Max(piorD, m.dD);
        piorPolE = Mathf.Max(piorPolE, m.polegar[0]); piorPolD = Mathf.Max(piorPolD, m.polegar[1]); minContE = Mathf.Min(minContE, m.dedosCont[0]); minContD = Mathf.Min(minContD, m.dedosCont[1]);
        if (q == 0) q0 = m.txt;
      }
      bool ok = piorC == 0 && piorCorpo == 0 && piorE <= 0.008f && piorD <= 0.008f;
      if (!ok) falhas++;
      log.AppendLine($"{(ok ? "OK " : "FALHA")} {nome} ({(Instalado(peg) ? "instalado" : UsarNovo(peg) ? "novo2" : "aprovado antigo")}) 60 quadros: arestas da mão atravessando (pior) {piorC}; corpo×objeto {piorCorpo}; mão E a ≤ {Mm(piorE)} mm, mão D a ≤ {Mm(piorD)} mm; polegar E ≤ {Mm(piorPolE)} mm, D ≤ {Mm(piorPolD)} mm; dedos encostando (mín) E {minContE} D {minContD}");
      log.AppendLine($"     q0: {q0}");
      Object.DestroyImmediate(obj);
    }
    log.AppendLine($"falhas: {falhas}");
  }

  // ---------------------------------------------------------------- fotos (na loja)
  static void Fotos(Camera cam) {
    cam.cullingMask = ~0; cam.clearFlags = CameraClearFlags.Skybox; cam.nearClipPlane = 0.02f;
    foreach (var (lp, cor, f) in new[] { (new Vector3(-1.2f, 2.0f, 1.8f), new Color(1f, 0.95f, 0.88f), 5f), (new Vector3(1.4f, 1.6f, 1.4f), new Color(0.85f, 0.9f, 1f), 3f), (new Vector3(0f, 2.2f, -1.2f), new Color(1f, 1f, 1f), 2f) }) {
      var lg = new GameObject("t19_luz_tmp"); var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 6f; l.intensity = f; l.color = cor; l.shadows = LightShadows.None;
      lg.transform.position = O + R * lp; Temp(lg);
    }
    string so = modo.Length > 6 ? modo.Substring(6) : null;   // fotos:<nome>,<nome>,prefixo*
    string pre = "";
    if (so != null && so.StartsWith("antes+")) { pre = "antes_"; so = so.Substring(6); }
    foreach (var (nome, it) in Casos()) {
      if (so != null && !so.Split(',').Any(x => nome == x || (x.EndsWith("*") && nome.StartsWith(x.TrimEnd('*'))))) continue;
      string peg = Pegada(it);
      bool antes = pre != "";
      // ANTES = o que o Eduardo viu no print (antes de 21/10): poses e lugares aprovados, objeto fixo da pose (carretel com linha
      // branca, rabiola vermelha/amarela/branca) e a armação como a pipa inteira na pose da pipa
      semNovo = antes;
      if (antes && peg == "armacao") peg = "pipa";
      GameObject obj;
      if (antes && (peg == "carretel" || peg == "rabiola")) {
        var pf = Resources.Load<GameObject>("Lojas/segurar_" + peg + "_na_mao"); obj = new GameObject("antes_" + peg); Object.Instantiate(pf, obj.transform, false); Temp(obj);
      } else if (antes) { obj = Pipa.ConstruirMalha(it.cor, baixo: it.cor, material: MaterialPipa.Papel, vitrine: true); Temp(obj); }
      else obj = Montar(it);
      Posar(peg, 0);
      if (antes) { Base(obj, peg, 0, out var p0, out var r0); obj.transform.SetPositionAndRotation(p0, r0); obj.transform.localScale = Vector3.one * (peg == "pipa" ? 0.6f : Lugar(peg, true).escala); }
      else Colocar(obj, peg, 0);
      var m = Medir(obj); log.AppendLine($"{pre}{nome} q0: {m.txt} | dedos encostando E {m.dedosCont[0]} D {m.dedosCont[1]}");
      var mz = (an.GetBoneTransform(HumanBodyBones.LeftHand).position + an.GetBoneTransform(HumanBodyBones.RightHand).position) * 0.5f;
      var F = R * Vector3.forward;
      // câmera do jogo (Jogo.CameraCena, "pipas": dist 3,1 m, giro −22°, alvo 1,05 m, câmera 1,4 m, fov 50, mira à direita: o jogador a ~27% da tela)
      var dirJ = Quaternion.Euler(0f, -22f, 0f) * F; var posJ = O + dirJ * 3.1f + Vector3.up * 1.4f; var alvoJ = O + Vector3.up * 1.05f;
      if (Physics.Linecast(alvoJ, posJ, out var bate, ~0, QueryTriggerInteraction.Ignore)) posJ = bate.point + (alvoJ - posJ).normalized * 0.2f;
      float aspecto = 16f / 9f, distJ = (alvoJ - posJ).magnitude;
      float meiaL = distJ * Mathf.Tan(Camera.VerticalToHorizontalFieldOfView(50f, aspecto) * 0.5f * Mathf.Deg2Rad);
      var fc = (alvoJ - posJ).normalized; var dc = Vector3.Cross(Vector3.up, fc).normalized; var mira = alvoJ + dc * meiaL * 0.46f;
      Foto(cam, $"{pre}{nome}_jogo", posJ, mira, 50f, 1600, 900);
      // o mesmo ângulo do jogo, aproximado nas mãos (como o recorte do print do Eduardo)
      Foto(cam, $"{pre}{nome}_jogo_maos", posJ, mz, 16f, 1000, 800);
      Foto(cam, $"{pre}{nome}_maos_frente", mz + F * 0.75f, mz, 40f, 1000, 1000);
      Foto(cam, $"{pre}{nome}_maos_esq", mz + (Quaternion.AngleAxis(-55f, Vector3.up) * F * 0.55f) + Vector3.up * 0.15f, mz, 40f, 1000, 1000);
      Foto(cam, $"{pre}{nome}_maos_dir", mz + (Quaternion.AngleAxis(55f, Vector3.up) * F * 0.55f) + Vector3.up * 0.15f, mz, 40f, 1000, 1000);
      Foto(cam, $"{pre}{nome}_maos_cima", mz + F * 0.2f + Vector3.up * 0.55f, mz, 40f, 1000, 1000);
      foreach (var (lado, osso) in new[] { (0, HumanBodyBones.LeftHand), (1, HumanBodyBones.RightHand) }) {
        var h = an.GetBoneTransform(osso).position; var palm = Centro(lado, -1, 0); var alvo = (palm + Centro(lado, 2, 1)) * 0.5f;
        var lateral = (h - O); lateral.y = 0f; lateral = lateral - F * Vector3.Dot(lateral, F);
        Foto(cam, $"{pre}{nome}_zoom_{(lado == 0 ? "E" : "D")}_frente", alvo + F * 0.28f + lateral.normalized * 0.06f, alvo, 35f, 900, 900);
        Foto(cam, $"{pre}{nome}_zoom_{(lado == 0 ? "E" : "D")}_lado", alvo + lateral.normalized * 0.26f + F * 0.06f + Vector3.up * 0.05f, alvo, 35f, 900, 900);
        Foto(cam, $"{pre}{nome}_zoom_{(lado == 0 ? "E" : "D")}_baixo", alvo + F * 0.18f - Vector3.up * 0.2f + lateral.normalized * 0.04f, alvo, 35f, 900, 900);
      }
      Object.DestroyImmediate(obj);
    }
  }

  static void Foto(Camera cam, string nome, Vector3 pos, Vector3 alvo, float fov, int W, int H) {
    cam.fieldOfView = fov; cam.transform.position = pos; cam.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 24) { msaaSamples = 8, sRGB = true });
    // a pele em modo de edição só é recalculada no próximo quadro do editor: desenha a malha "assada" da pose atual (a mesma que foi medida)
    var assadas = new List<GameObject>(); var smrs = avatar != null ? avatar.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x => x.enabled).ToArray() : new SkinnedMeshRenderer[0];
    foreach (var smr in smrs) { var mb = new Mesh(); smr.BakeMesh(mb, true); mb.RecalculateBounds();
      var go = new GameObject("t19_assada"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = smr.gameObject.layer; go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
      go.AddComponent<MeshFilter>().sharedMesh = mb; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = smr.sharedMaterials; assadas.Add(go); smr.enabled = false; }
    cam.aspect = W / (float)H; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    foreach (var smr in smrs) smr.enabled = true; foreach (var go in assadas) { Object.DestroyImmediate(go.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(go); }
    var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply();
    System.IO.File.WriteAllBytes(FOT + nome + ".png", tx.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; cam.ResetAspect(); RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
  }

  // ---------------------------------------------------------------- cartões: o ícone que o painel mostra (VitrinePrevia.Criar + Enquadrar)
  static void Cartoes(Camera cam) {
    var tipo = typeof(VitrinePrevia);
    var criar = tipo.GetMethod("Criar", BindingFlags.NonPublic | BindingFlags.Instance);
    var enquadrar = tipo.GetMethod("Enquadrar", BindingFlags.NonPublic | BindingFlags.Static);
    var campoJogo = tipo.GetField("jogo", BindingFlags.NonPublic | BindingFlags.Instance);
    var vistaM = tipo.GetMethod("Vista", BindingFlags.NonPublic | BindingFlags.Static);
    var vgo = new GameObject("t19_vitrine_tmp"); vgo.hideFlags = HideFlags.HideAndDontSave; temp.Add(vgo);
    var v = vgo.AddComponent<VitrinePrevia>(); campoJogo.SetValue(v, Object.FindAnyObjectByType<Jogo>());
    var palco = new Vector3(60f, 420f, 0f);
    cam.cullingMask = 1 << CAM; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0.918f, 0.694f); cam.fieldOfView = 28f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 30f;
    cam.transform.position = palco + new Vector3(0f, 0f, -3f); cam.transform.LookAt(palco);
    foreach (var (lp, cor, f) in new[] { (new Vector3(-2.2f, 2.2f, -2.6f), new Color(1f, 0.95f, 0.88f), 9f), (new Vector3(2.4f, 1.6f, 2.2f), new Color(0.7f, 0.82f, 1f), 7f), (new Vector3(2.2f, -0.6f, -2.4f), new Color(0.9f, 0.9f, 1f), 3.5f) }) {
      var lg = new GameObject("t19_luz_tmp"); var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 8f; l.intensity = f; l.color = cor; l.shadows = LightShadows.None; l.cullingMask = 1 << CAM;
      lg.transform.position = palco + lp; Temp(lg);
    }
    foreach (var (nome, it) in Casos()) {
      var obj = (GameObject)criar.Invoke(v, new object[] { it });
      if (obj == null) { log.AppendLine($"cartão {nome}: nada"); continue; }
      Temp(obj);
      obj.transform.position = palco;
      bool deFrente = it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" || vistaM.Invoke(null, new object[] { it }) != null;
      obj.transform.rotation = Quaternion.Euler(0f, deFrente ? 0f : 200f, 0f) * obj.transform.rotation;
      enquadrar.Invoke(null, new object[] { obj, cam, palco, false });
      var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(480, 480, RenderTextureFormat.ARGB32, 24) { msaaSamples = 8, sRGB = true });
      cam.aspect = 1f; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
      var tx = new Texture2D(480, 480, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 480, 480), 0, 0); tx.Apply();
      System.IO.File.WriteAllBytes(FOT + "cartao_" + nome + ".png", tx.EncodeToPNG());
      RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
      Object.DestroyImmediate(obj);
      log.AppendLine($"cartão {nome}: ok");
    }
  }
}

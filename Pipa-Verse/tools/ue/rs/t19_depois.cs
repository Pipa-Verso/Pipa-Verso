// T19 (21/10/2026) — loja de pipas: o avatar do jogador (ficha do save, MontadorAvatar) na pose de segurar de cada item
// (PoseCalculadaGenies, igual ao jogo) com o objeto no lugar dos dados (Resources/*_na_mao.json). MODO DE EDIÇÃO, tudo
// temporário (HideAndDontSave, destruído no fim, cena não é gravada). Mede a malha das mãos × malha do objeto:
// menor distância (mm) e arestas da mão que ATRAVESSAM o objeto (penetração). ARG = antes | depois | busca
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  class Fonte : IFontePose { public string clipe; public float q; public Vector3 O; public Quaternion R = Quaternion.identity;
    public bool PoseAtiva => true; public string PoseClipe => clipe; public float PosePeso => 1f; public float PoseQuadro => q; public Vector3 PoseOrigem => O; public Quaternion PoseRot => R;
    public string PoseClipe2 => null; public float PoseMistura => 0f; public bool PoseZerarLateral => false; public bool PoseTransicao => false; public Quaternion PoseGiro => Quaternion.identity;
    public float PoseQuadro2 => 0f; public Vector3 PoseOrigem2 => Vector3.zero; public Quaternion PoseRot2 => Quaternion.identity; public float PoseEscala => 1f; }
  [System.Serializable] class Dados { public int quadros; public float escala; public float[] q; }
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T19_inventario_pipa/fotos/";
  const int CAM = 13;
  static readonly Vector3 O = new Vector3(0f, 520f, 0f);
  static readonly Quaternion R = Quaternion.Euler(0f, 180f, 0f);   // avatar olhando para −Z (a câmera fica em −Z)
  static readonly List<GameObject> temp = new List<GameObject>();
  static void Temp(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) { t.gameObject.hideFlags = HideFlags.HideAndDontSave; t.gameObject.layer = CAM; } temp.Add(g); }
  static GameObject avatar; static Animator an; static PoseCalculadaGenies pose; static Fonte fonte; static MethodInfo lateUpd;

  static Catalogo.Item Item(string tipo, string eqTipo, int nivel, Color cor) => new Catalogo.Item { id = $"of_{eqTipo}_{nivel}", oferta = "comprar", tipo = tipo, eqTipo = eqTipo, nivel = nivel, cor = cor, nome = eqTipo + " " + nivel };
  static (string nome, Catalogo.Item it)[] Casos() => new[] {
    ("pipa", Item("pipa", "pipa", 1, Color.white)),
    ("armacao1", Item("componente", "armacao", 1, new Color(0.78f, 0.62f, 0.42f))),
    ("armacao3", Item("componente", "armacao", 3, new Color(0.78f, 0.62f, 0.42f))),
    ("carretel1", Item("linha", "carretel", 1, Color.white)),
    ("carretel2", Item("linha", "carretel", 2, Color.white)),
    ("carretel4", Item("linha", "carretel", 4, Color.white)),
    ("linha1", Item("linha", "linha", 1, Color.white)),
    ("linha2", Item("linha", "linha", 2, Color.white)),
    ("linha3", Item("linha", "linha", 3, Color.white)),
    ("rabiola1", Item("rabiola", "rabiola", 1, Color.white)),
    ("rabiola2", Item("rabiola", "rabiola", 2, Color.white)),
  };

  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: só fora do Play";
    string modo = "depois";
    var sb = new System.Text.StringBuilder();
    lateUpd = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
    var camGo = new GameObject("t19_cam_tmp"); camGo.hideFlags = HideFlags.HideAndDontSave; var cam = camGo.AddComponent<Camera>();
    cam.cullingMask = 1 << CAM; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0.918f, 0.694f); cam.nearClipPlane = 0.02f; cam.farClipPlane = 50f;
    try {
      var save = System.IO.File.ReadAllText(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData) + "Low/Pipa Verse/Pipa Verse/save/jogador.json");
      var def = (string)Newtonsoft.Json.Linq.JObject.Parse(save)["avatarGenies"];
      avatar = PipaVerse.AvatarProprio.MontadorAvatar.Montar(def, "t19_avatar", new List<string>(), false); Temp(avatar);
      an = avatar.GetComponentInChildren<Animator>(true);
      avatar.transform.SetPositionAndRotation(O, R);
      pose = avatar.AddComponent<PoseCalculadaGenies>(); fonte = new Fonte { O = O, R = R }; pose.Configurar(fonte, avatar.transform);
      foreach (var (lp, cor, f) in new[] { (new Vector3(-1.6f, 2.2f, -2.4f), new Color(1f, 0.95f, 0.88f), 6f), (new Vector3(2f, 1.6f, 1.8f), new Color(0.75f, 0.85f, 1f), 4f), (new Vector3(1.8f, 0.6f, -2.2f), new Color(0.95f, 0.95f, 1f), 3f) }) {
        var lg = new GameObject("t19_luz_tmp"); var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 9f; l.intensity = f; l.color = cor; l.cullingMask = 1 << CAM; l.shadows = LightShadows.None;
        lg.transform.position = O + lp; Temp(lg);
      }
      if (modo.StartsWith("otim")) { casoOtim = modo.Length > 4 ? int.Parse(modo.Substring(4)) : 0; Otim(sb); System.IO.File.WriteAllText(SAI + "medidas_" + modo + ".txt", sb.ToString()); return sb.ToString(); }
      if (modo == "busca") { Busca(sb); System.IO.File.WriteAllText(SAI + "medidas_busca.txt", sb.ToString()); return sb.ToString(); }
      foreach (var (nome, it) in Casos()) {
        foreach (int q in new[] { 0, 30 }) {
          var (obj, clipe, dados) = Montar(modo, it);
          if (obj == null) { sb.Append($"{nome}: sem objeto\n"); continue; }
          Posar(clipe, q); Colocar(obj, dados, q, modo, it);
          var m = Medir(obj);
          sb.Append($"{modo} {nome} q={q} clipe={clipe}: {m}\n");
          if (q == 0) {
            Foto(cam, $"{modo}_{nome}_corpo", O + Vector3.up * 1.0f, Quaternion.Euler(0f, -22f, 0f) * Vector3.back, 2.4f, 34f, 900, 1000);
            var mz = (an.GetBoneTransform(HumanBodyBones.LeftHand).position + an.GetBoneTransform(HumanBodyBones.RightHand).position) * 0.5f;
            Foto(cam, $"{modo}_{nome}_maos_frente", mz, Vector3.back, 0.85f, 40f, 1000, 1000);
            Foto(cam, $"{modo}_{nome}_maos_esq", mz, Quaternion.Euler(0f, 55f, 0f) * Vector3.back + Vector3.up * 0.25f, 0.6f, 40f, 1000, 1000);
            Foto(cam, $"{modo}_{nome}_maos_dir", mz, Quaternion.Euler(0f, -55f, 0f) * Vector3.back + Vector3.up * 0.25f, 0.6f, 40f, 1000, 1000);
            Foto(cam, $"{modo}_{nome}_maos_cima", mz, Vector3.back * 0.35f + Vector3.up, 0.6f, 40f, 1000, 1000);
          }
          Object.DestroyImmediate(obj);
        }
      }
    } catch (System.Exception ex) { sb.Append("ERRO " + ex); }
    finally { foreach (var g in temp) if (g) Object.DestroyImmediate(g); temp.Clear(); Object.DestroyImmediate(camGo); }
    System.IO.File.WriteAllText(SAI + "medidas_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }

  static void Posar(string clipe, float q) {
    fonte.clipe = clipe; fonte.q = q; avatar.transform.SetPositionAndRotation(O, R); lateUpd.Invoke(pose, null);
  }

  static Dados Ler(string n) { var ta = Resources.Load<TextAsset>(n); return ta ? JsonUtility.FromJson<Dados>(ta.text) : null; }

  // ---- o que o jogo monta hoje (JogoCenasLoja.AoSelecionarNaLoja / PrepararSegurar), ou a correção (modo depois)
  static string Seg(Catalogo.Item it) => it.tipo == "rabiola" ? "rabiola" : it.tipo == "linha" ? "carretel" : it.tipo == "componente" && it.eqTipo == "cabresto" ? "amarracao" : null;
  static (GameObject, string, Dados) Montar(string modo, Catalogo.Item it) {
    string seg = Seg(it);
    if (seg != null) {
      var d = Ler("segurar_" + seg + "_na_mao"); var p = Resources.Load<GameObject>("Lojas/segurar_" + seg + "_na_mao");
      var g = new GameObject("segurar_" + seg); Object.Instantiate(p, g.transform, false);
      if (modo == "depois") Jogo.ItemNaMao(g, seg, it);
      g.transform.localScale = Vector3.one * d.escala; Temp(g);
      return (g, "pose_segurar_" + seg, d);
    }
    var cor = it.cor; bool daSkin = it.tipo == "pipa" || it.tipo == "skin";
    var k = Pipa.ConstruirMalha(cor, baixo: daSkin ? it.CorBaixo : cor, material: daSkin ? it.material : MaterialPipa.Papel, vitrine: true);
    if (modo == "depois" && it.tipo == "componente" && it.eqTipo == "armacao") VitrinePrevia.SoArmacao(k, it);
    Temp(k);
    return (k, "pose_segurar_pipa", Ler("pipa_na_mao"));
  }

  static float frente = 0f;   // busca: deslocamento da pipa no eixo z dela (para longe do avatar)
  static void Colocar(GameObject obj, Dados d, float q, string modo, Catalogo.Item it) {
    var qs = d.q; int a = Mathf.FloorToInt(q) % d.quadros;
    System.Func<int, Vector3> V = k => new Vector3(qs[9 * a + k], qs[9 * a + k + 1], qs[9 * a + k + 2]);
    obj.transform.SetPositionAndRotation(O + R * V(0), Quaternion.LookRotation(R * V(6), R * V(3)));
    bool pipa = Seg(it) == null;
    obj.transform.localScale = Vector3.one * (pipa ? 0.6f : d.escala);
    if (pipa && modo == "depois") Jogo.CorrigirPipaNaMao(obj.transform);
    if (pipa && frente != 0f) obj.transform.position += obj.transform.forward * frente;
    if (usarCorr) { var r0 = obj.transform.rotation; obj.transform.SetPositionAndRotation(obj.transform.position + r0 * corrT, r0 * Quaternion.Euler(corrR)); }
  }

  // ---- medida: malha das mãos (vértices com o osso dominante da mão/dedos) × triângulos do objeto
  static List<Vector3> maoE = new List<Vector3>(), maoD = new List<Vector3>(), corpoV = new List<Vector3>(); static List<(int, int)> arE = new List<(int, int)>(), arD = new List<(int, int)>(), arC = new List<(int, int)>();
  static void Maos() {
    maoE.Clear(); maoD.Clear(); arE.Clear(); arD.Clear(); corpoV.Clear(); arC.Clear();
    foreach (var smr in avatar.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || smr.sharedMesh == null) continue;
      var bw = smr.sharedMesh.boneWeights; if (bw == null || bw.Length == 0) continue;
      var bake = new Mesh(); smr.BakeMesh(bake, true); var vs = bake.vertices; var tr = bake.triangles; var M = smr.transform.localToWorldMatrix;
      var lado = new int[vs.Length]; var idxE = new Dictionary<int, int>(); var idxD = new Dictionary<int, int>(); var idxC = new Dictionary<int, int>();
      for (int i = 0; i < vs.Length; i++) {
        var b = smr.bones[bw[i].boneIndex0]; string n = b ? b.name : "";
        if (n.Contains("LeftHand")) { idxE[i] = maoE.Count; maoE.Add(M.MultiplyPoint3x4(vs[i])); } else if (n.Contains("RightHand")) { idxD[i] = maoD.Count; maoD.Add(M.MultiplyPoint3x4(vs[i])); } else { idxC[i] = corpoV.Count; corpoV.Add(M.MultiplyPoint3x4(vs[i])); }
      }
      for (int t = 0; t < tr.Length; t += 3) for (int e = 0; e < 3; e++) { int i0 = tr[t + e], i1 = tr[t + (e + 1) % 3];
        if (idxE.TryGetValue(i0, out var a0) && idxE.TryGetValue(i1, out var a1)) arE.Add((a0, a1));
        if (idxD.TryGetValue(i0, out var b0) && idxD.TryGetValue(i1, out var b1)) arD.Add((b0, b1));
        if (idxC.TryGetValue(i0, out var c0) && idxC.TryGetValue(i1, out var c1)) arC.Add((c0, c1)); }
      Object.DestroyImmediate(bake);
    }
  }
  static List<Vector3> Tris(GameObject obj) {
    var l = new List<Vector3>();
    foreach (var r in obj.GetComponentsInChildren<Renderer>()) {
      if (!r.enabled) continue;
      var lod = r.transform.parent; if (lod != null && lod.name.StartsWith("LOD") && lod.name != "LOD0") continue;
      Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh; if (m == null || !m.isReadable) continue;
      var vs = m.vertices; var tr = m.triangles; var M = r.transform.localToWorldMatrix;
      for (int i = 0; i < tr.Length; i++) l.Add(M.MultiplyPoint3x4(vs[tr[i]]));
    }
    return l;
  }
  // grade de 2 cm com os triângulos do objeto: cada vértice/aresta da mão só testa as células vizinhas (rápido)
  const float CEL = 0.02f;
  static Vector3Int Cel(Vector3 p) => new Vector3Int(Mathf.FloorToInt(p.x / CEL), Mathf.FloorToInt(p.y / CEL), Mathf.FloorToInt(p.z / CEL));
  static float[] ultimo = new float[4];   // dE, cruzE, dD, cruzD
  static string Medir(GameObject obj) {
    Maos(); var T = Tris(obj); var s = ""; int h = 0;
    var bm = new Bounds(); bool tem = false; foreach (var v in maoE.Concat(maoD).Concat(corpoV)) { if (!tem) { bm = new Bounds(v, Vector3.zero); tem = true; } else bm.Encapsulate(v); }
    bm.Expand(0.06f);
    var grade = new Dictionary<Vector3Int, List<int>>();
    for (int t = 0; t < T.Count; t += 3) {
      var tb = new Bounds(T[t], Vector3.zero); tb.Encapsulate(T[t + 1]); tb.Encapsulate(T[t + 2]); if (!tb.Intersects(bm)) continue;
      var c0 = Cel(tb.min); var c1 = Cel(tb.max);
      for (int x = c0.x; x <= c1.x; x++) for (int y = c0.y; y <= c1.y; y++) for (int z = c0.z; z <= c1.z; z++) { var k = new Vector3Int(x, y, z); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(t); }
    }
    foreach (var (nome, vs, ar) in new[] { ("E", maoE, arE), ("D", maoD, arD), ("corpo", corpoV, arC) }) {
      if (vs.Count == 0) { s += nome + ": sem malha; "; h++; continue; }
      float dmin = 0.04f * 0.04f;
      foreach (var v in vs) { var c = Cel(v);
        for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
          if (grade.TryGetValue(new Vector3Int(c.x + x, c.y + y, c.z + z), out var l)) foreach (var t in l) { float d = (Perto(v, T[t], T[t + 1], T[t + 2]) - v).sqrMagnitude; if (d < dmin) dmin = d; } }
      dmin = Mathf.Sqrt(dmin);
      int cruz = 0; var vistos = new HashSet<int>();
      foreach (var (i0, i1) in ar) { var c0 = Cel(Vector3.Min(vs[i0], vs[i1])); var c1 = Cel(Vector3.Max(vs[i0], vs[i1])); bool achou = false; vistos.Clear();
        for (int x = c0.x; x <= c1.x && !achou; x++) for (int y = c0.y; y <= c1.y && !achou; y++) for (int z = c0.z; z <= c1.z && !achou; z++)
          if (grade.TryGetValue(new Vector3Int(x, y, z), out var l)) foreach (var t in l) if (vistos.Add(t) && Corta(vs[i0], vs[i1], T[t], T[t + 1], T[t + 2])) { achou = true; break; }
        if (achou) cruz++; }
      if (h < 2) { ultimo[h * 2] = dmin; ultimo[h * 2 + 1] = cruz; } h++;
      s += $"{(nome == "corpo" ? "corpo" : "mão " + nome)}: {(dmin >= 0.0399f ? ">40" : (dmin * 1000f).ToString("F1"))} mm, {cruz} arestas atravessando; ";
    }
    return s;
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

  static int casoOtim = 0; static bool usarCorr; static Vector3 corrT, corrR;
  static float Custo(int[] qs, Catalogo.Item it) {
    float c = 0f;
    foreach (var q in qs) {
      var (obj, clipe, d) = Montar("antes", it); Posar(clipe, q); Colocar(obj, d, q, "antes", it); Medir(obj); Object.DestroyImmediate(obj);
      for (int h = 0; h < 2; h++) { float dm = ultimo[h * 2]; c += ultimo[h * 2 + 1] * 10f + Mathf.Max(0f, dm - 0.006f) * 1000f + (dm < 0.0008f ? 1f : 0f); }
    }
    return c;
  }
  static void Otim(System.Text.StringBuilder sb) {
    var it = Casos()[casoOtim].it; usarCorr = true; corrT = Vector3.zero; corrR = Vector3.zero;
    var qs = new[] { 0 }; float c = Custo(qs, it); sb.AppendLine($"inicio custo={c:F2}");
    foreach (var (pt, pr) in new[] { (0.02f, 4f), (0.01f, 2f), (0.005f, 1f), (0.0025f, 0.5f), (0.001f, 0.25f) }) {
      bool melhorou = true; int voltas = 0;
      while (melhorou && voltas++ < 12) {
        melhorou = false;
        for (int k = 0; k < 6; k++) foreach (float sg in new[] { 1f, -1f }) {
          var t0 = corrT; var r0 = corrR;
          if (k < 3) { var v = corrT; v[k] += sg * pt; corrT = v; } else { var v = corrR; v[k - 3] += sg * pr; corrR = v; }
          float c2 = Custo(qs, it);
          if (c2 < c - 1e-4f) { c = c2; melhorou = true; } else { corrT = t0; corrR = r0; }
        }
      }
      sb.Append($"passo {pt}: custo={c:F2} T={corrT.ToString("F4")} R={corrR.ToString("F2")}");
    }
    for (int q = 0; q < 60; q += 6) { var (obj, clipe, d) = Montar("antes", it); Posar(clipe, q); Colocar(obj, d, q, "antes", it); sb.AppendLine($"  q{q}: {Medir(obj)}"); Object.DestroyImmediate(obj); }
    usarCorr = false;
  }
  static void Busca(System.Text.StringBuilder sb) {
    var it = Casos()[0].it;
    foreach (float f in new[] { 0f, 0.02f, 0.03f, 0.04f, 0.05f, 0.06f, 0.07f, 0.08f }) {
      frente = f; float pior = 0f; int cruz = 0; string lin = "";
      for (int q = 0; q < 60; q += 6) {
        var (obj, clipe, d) = Montar("antes", it); Posar(clipe, q); Colocar(obj, d, q, "antes", it);
        var m = Medir(obj); lin += $"   q{q}: {m}\n"; Object.DestroyImmediate(obj);
      }
      sb.Append($"frente={f * 100:F0} cm\n{lin}");
    }
    frente = 0f;
  }

  static void Foto(Camera cam, string nome, Vector3 alvo, Vector3 dir, float dist, float fov, int W, int H) {
    cam.fieldOfView = fov; cam.transform.position = alvo + dir.normalized * dist; cam.transform.LookAt(alvo);
    var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 24) { msaaSamples = 8, sRGB = true });
    // a pele em modo de edição só é recalculada no próximo quadro do editor: desenha a malha "assada" da pose atual (a mesma que foi medida)
    var assadas = new List<GameObject>(); var smrs = avatar.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x => x.enabled).ToArray();
    foreach (var smr in smrs) { var mb = new Mesh(); smr.BakeMesh(mb, true);
      var go = new GameObject("t19_assada"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = CAM; go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
      go.AddComponent<MeshFilter>().sharedMesh = mb; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = smr.sharedMaterials; assadas.Add(go); smr.enabled = false; }
    cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    foreach (var smr in smrs) smr.enabled = true; foreach (var go in assadas) { Object.DestroyImmediate(go.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(go); }
    var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply();
    System.IO.File.WriteAllBytes(SAI + nome + ".png", tx.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
  }
}

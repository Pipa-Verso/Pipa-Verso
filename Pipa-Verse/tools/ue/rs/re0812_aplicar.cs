// [09/12/2026] Eduardo: "Leva ao unity agora" — rede elétrica 3D APROVADA no Blender (Rede_Eletrica_3D_2026-12-08.blend, commit 1da82de16):
// 102 postes + 93 fios, 0 fio dentro de construção. Dados: tools/energia/rede_0812/unity/rede_unity.json (dados.py, coordenadas Unity).
// APLICADOR, fora do Play, na FONTE Assets/PipaVerse/Cenas/ReeloCity.unity:
//   ReeloCityBairros/RedeEletrica/RE_Postes/RE0812_Poste_### (poste de concreto cônico 8 lados, do pé -0,3 m até 0,4 m acima do fio;
//     cápsula de colisão; nome sem "Poste" no começo para o CicloDiaNoite não pôr lâmpada: a rede aprovada não tem luminária)
//   ReeloCityBairros/RedeEletrica/RE_Fiacao/Fios_RE0812_### (cabo, tubo 6 lados r 1,2 cm, catenária com barriga 0,5 % do vão; sem colisor,
//     "Fios_" = só no anel perto dos setores, como a fiação antiga)
// Malhas em Assets/PipaVerse/Cenario/RedeEletrica/R0812/RE0812_Malhas.asset; materiais RE0812_Concreto/RE0812_Cabo.
// Reaplicável: apaga RE_Postes/RE_Fiacao antes. Cópia da cena antes em tools/energia/rede_0812/unity/antes/.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.IO; using System.Text; using Newtonsoft.Json.Linq;
public static class Script {
  const string R = "D:/Pipa Verse/Pipa-Verse/";
  const string DADOS = R + "tools/energia/rede_0812/unity/rede_unity.json";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Cenario/RedeEletrica/R0812";

  static Mesh Poste(float h) {
    // concreto: raio 0,15 no pé -> 0,09 no topo, 8 lados, tampa em cima; pivô no pé (y=0 = pé real, malha começa em -0,3)
    const int L = 8; float y0 = -0.3f, y1 = h, r0 = 0.15f, r1 = 0.09f;
    var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
    for (int i = 0; i <= L; i++) {
      float a = i * Mathf.PI * 2 / L; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
      v.Add(d * r0 + Vector3.up * y0); v.Add(d * r1 + Vector3.up * y1);
      var nn = (d + Vector3.up * ((r0 - r1) / (y1 - y0))).normalized; n.Add(nn); n.Add(nn);
    }
    for (int i = 0; i < L; i++) { int a = i * 2; tri.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
    int c = v.Count; v.Add(Vector3.up * y1); n.Add(Vector3.up);
    for (int i = 0; i < L; i++) {
      float a0 = i * Mathf.PI * 2 / L, a1 = (i + 1) * Mathf.PI * 2 / L;
      v.Add(new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r1 + Vector3.up * y1); n.Add(Vector3.up);
      v.Add(new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r1 + Vector3.up * y1); n.Add(Vector3.up);
      tri.AddRange(new[] { c, c + 2 + i * 2, c + 1 + i * 2 });
    }
    var m = new Mesh { name = "RE0812_Poste_h" + h.ToString("0.00") }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tri, 0); m.RecalculateBounds(); return m;
  }

  static Mesh Cabo(List<Vector3> pts, Vector3 o, string nome) {
    const int L = 6; const float r = 0.012f;
    var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
    for (int k = 0; k < pts.Count; k++) {
      var t = (k == 0 ? pts[1] - pts[0] : k == pts.Count - 1 ? pts[k] - pts[k - 1] : pts[k + 1] - pts[k - 1]).normalized;
      var u = Vector3.Cross(t, Vector3.up); if (u.sqrMagnitude < 1e-6f) u = Vector3.right; u.Normalize(); var w = Vector3.Cross(u, t);
      for (int i = 0; i < L; i++) { float a = i * Mathf.PI * 2 / L; var d = u * Mathf.Cos(a) + w * Mathf.Sin(a); v.Add(pts[k] - o + d * r); n.Add(d); }
    }
    for (int k = 0; k + 1 < pts.Count; k++) for (int i = 0; i < L; i++) {
      int a = k * L + i, b = k * L + (i + 1) % L, c = a + L, d = b + L; tri.AddRange(new[] { a, c, b, b, c, d });
    }
    var m = new Mesh { name = nome }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tri, 0); m.RecalculateBounds(); return m;
  }

  static Material Mat(string nome, Color cor, float liso) {
    string p = PASTA + "/" + nome + ".mat";
    var m = AssetDatabase.LoadAssetAtPath<Material>(p);
    if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
    m.SetColor("_BaseColor", cor); m.SetFloat("_Smoothness", liso); m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (File.Exists(R + "tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena aberta com mudança por gravar";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (cena.isDirty) return "RECUSADO: a fonte já está suja";
    Directory.CreateDirectory(R + "tools/energia/rede_0812/unity/antes");
    File.Copy(R + "PipaVerse-Unity63/" + FONTE, R + "tools/energia/rede_0812/unity/antes/ReeloCity_antes_re0812_" + System.DateTime.Now.ToString("HHmmss") + ".unity", true);

    var J = JObject.Parse(File.ReadAllText(DADOS));
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "R0812");
    var concreto = Mat("RE0812_Concreto", new Color(0.63f, 0.62f, 0.59f), 0.12f);
    var cabo = Mat("RE0812_Cabo", new Color(0.04f, 0.04f, 0.045f), 0.35f);

    var cidade = GameObject.Find("ReeloCityBairros"); if (cidade == null) return "ERRO: sem ReeloCityBairros";
    var rede = cidade.transform.Find("RedeEletrica");
    if (rede == null) { rede = new GameObject("RedeEletrica").transform; rede.SetParent(cidade.transform, false); }
    foreach (var g in new[] { "RE_Postes", "RE_Fiacao" }) { var velho = rede.Find(g); if (velho) Object.DestroyImmediate(velho.gameObject); }
    var gp = new GameObject("RE_Postes").transform; gp.SetParent(rede, false); gp.position = Vector3.zero; gp.rotation = Quaternion.identity;
    var gf = new GameObject("RE_Fiacao").transform; gf.SetParent(rede, false); gf.position = Vector3.zero; gf.rotation = Quaternion.identity;

    var malhas = new List<Mesh>(); var porAltura = new Dictionary<string, Mesh>();
    int np = 0; var sb = new StringBuilder();
    foreach (var p in J["postes"]) {
      float x = (float)p["x"], z = (float)p["z"], pe = (float)p["pe"], topo = (float)p["topo"];
      float h = Mathf.Round((topo - pe) * 100f) / 100f; string k = h.ToString("0.00");
      if (!porAltura.TryGetValue(k, out var m)) { m = Poste(h); porAltura[k] = m; malhas.Add(m); }
      var go = new GameObject($"RE0812_Poste_{np:000}"); go.transform.SetParent(gp, false); go.transform.position = new Vector3(x, pe, z);
      go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = concreto;
      var c = go.AddComponent<CapsuleCollider>(); c.radius = 0.15f; c.height = h + 0.3f; c.center = new Vector3(0, (h - 0.3f) * 0.5f, 0);
      go.isStatic = true; np++;
    }
    int nf = 0;
    foreach (var f in J["fios"]) {
      var pts = new List<Vector3>(); foreach (var q in f["pts"]) pts.Add(new Vector3((float)q[0], (float)q[1], (float)q[2]));
      var nome = $"Fios_RE0812_{nf:000}";
      var m = Cabo(pts, pts[0], nome); malhas.Add(m);
      var go = new GameObject(nome); go.transform.SetParent(gf, false); go.transform.position = pts[0];
      go.AddComponent<MeshFilter>().sharedMesh = m;
      var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = cabo; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      go.isStatic = true; nf++;
    }
    string arq = PASTA + "/RE0812_Malhas.asset";
    if (AssetDatabase.LoadAssetAtPath<Object>(arq) != null) AssetDatabase.DeleteAsset(arq);
    AssetDatabase.CreateAsset(malhas[0], arq); for (int i = 1; i < malhas.Count; i++) AssetDatabase.AddObjectToAsset(malhas[i], arq);
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(cena);
    bool ok = EditorSceneManager.SaveScene(cena);
    var b = new Bounds(); bool tem = false;
    foreach (var r in rede.GetComponentsInChildren<Renderer>()) { if (r.transform.parent != gp && r.transform.parent != gf) continue; if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
    sb.Append($"RE0812 {System.DateTime.Now:dd/MM HH:mm:ss}: postes {np} ({porAltura.Count} alturas), fios {nf}, malhas {malhas.Count}, caixa {b.min} -> {b.max}, cena gravada {ok}; RedeEletrica filhos:");
    foreach (Transform t in rede) sb.Append(" " + t.name + "(" + t.childCount + ")");
    File.WriteAllText(R + "tools/energia/rede_0812/unity/re0812_aplicar.txt", sb.ToString());
    return sb.ToString();
  }
}

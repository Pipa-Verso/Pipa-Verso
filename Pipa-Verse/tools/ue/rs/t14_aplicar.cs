// T14 (20/10/2026) — Laje Nova, RUA DO PÁTIO (trecho x 8,0 -> 42,2 entre a rua curvada do T7 e o final do T12): aplica o que
// tools/agentes_20-10/T14/py gerou. FORA DO PLAY, com a trava. ARG: "simular" (só lista) | "aplicar" (grava).
//  1. backup da cena e dos .asset mexidos em tools/agentes_20-10/T14/antes/
//  2. recortes14.bin: malhas ANTIGAS recortadas na pegada nova (conteúdo trocado no mesmo asset); malha que fica vazia = APAGADA
//  3. rua14.bin: cria MalhaViaria/Asfalto_Rua_do_Patio_T14 e Calcada_Rua_do_Patio_T14 (materiais das ruas aprovadas da Laje Nova,
//     MeshCollider, camada/flags do asfalto antigo)
//  4. patio14.bin: Bandeirinhas_Patio e Lona_Patio_Vermelha com malha nova (assets em Recortes/T14), colisor atualizado
//  5. Vaso_009 sai de cima da guia (patio14.json); Lona_Patio_Laranja (desligada, no meio da pista) APAGADA
//  6. salva a cena; confere 0 blocos !u!115
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Rendering;
using System.IO; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string T14 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T14/";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/T14/";
  const string MV = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/";
  static List<(string nome, List<(Vector3[] p, float[] a)> subs)> Ler(string arq) {
    var r = new List<(string, List<(Vector3[], float[])>)>();
    using (var b = new BinaryReader(File.OpenRead(arq))) {
      int nm = b.ReadInt32();
      for (int i = 0; i < nm; i++) {
        var nome = System.Text.Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())); int ns = b.ReadInt32(); var subs = new List<(Vector3[], float[])>();
        for (int s = 0; s < ns; s++) { int nt = b.ReadInt32(); var p = new Vector3[nt * 3]; for (int k = 0; k < nt * 3; k++) p[k] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
          var a = new float[nt * 3 * 5]; for (int k = 0; k < a.Length; k++) a[k] = b.ReadSingle(); subs.Add((p, a)); }
        r.Add((nome, subs)); } }
    return r;
  }
  static int Encher(Mesh m, Transform t, List<(Vector3[] p, float[] a)> subs) {
    var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var idx = new List<int[]>();
    foreach (var (p, a) in subs) { var I = new int[p.Length];
      for (int k = 0; k < p.Length; k++) { I[k] = V.Count; V.Add(t.InverseTransformPoint(p[k])); U.Add(new Vector2(a[k * 5], a[k * 5 + 1]));
        N.Add(t.InverseTransformDirection(new Vector3(a[k * 5 + 2], a[k * 5 + 3], a[k * 5 + 4])).normalized); }
      idx.Add(I); }
    m.Clear(); m.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
    m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = idx.Count;
    for (int s = 0; s < idx.Count; s++) m.SetTriangles(idx[s], s, false);
    m.RecalculateBounds(); m.RecalculateTangents(); return idx.Sum(x => x.Length) / 3;
  }
  static Mesh NovoAsset(Mesh m, string pasta, string nome) {
    var arq = pasta + nome + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq); m.name = nome; AssetDatabase.CreateAsset(m, arq); return m;
  }
  static void Backup(Transform t, string antes, System.Text.StringBuilder rel) {
    var mf = t ? t.GetComponent<MeshFilter>() : null; if (!mf || !mf.sharedMesh) return; var ap = AssetDatabase.GetAssetPath(mf.sharedMesh);
    if (string.IsNullOrEmpty(ap)) return; var dst = antes + t.name + "__" + Path.GetFileName(ap); if (!File.Exists(dst)) File.Copy(Path.GetFullPath(ap), dst);
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = "@ARG@" == "aplicar"; var rel = new System.Text.StringBuilder(aplicar ? "APLICADO\n" : "SIMULAÇÃO\n");
    var raiz = GameObject.Find("ReeloCityBairros").transform; var mv = raiz.Find("MalhaViaria"); var ln = raiz.Find("Bairro_LajeNova"); var cena = raiz.gameObject.scene;
    var recortes = Ler(T14 + "saida/recortes14.bin"); var novas = Ler(T14 + "saida/rua14.bin"); var patio = Ler(T14 + "saida/patio14.bin");
    var PJ = JObject.Parse(File.ReadAllText(T14 + "saida/patio14.json"));
    foreach (var (n, s) in recortes) rel.Append($"recorte {n}: {(raiz.Find(n) ? "ok" : "SUMIU")}\n");
    foreach (var (n, s) in patio) rel.Append($"pátio {n}: {(raiz.Find(n) ? "ok" : "SUMIU")}\n");
    if (!aplicar) return rel.ToString().Replace("\n", " | ");
    // ---- 1. backup
    var antes = T14 + "antes/"; Directory.CreateDirectory(antes);
    var cenaArq = Path.GetFullPath(cena.path); if (!File.Exists(antes + "ReeloCity.unity")) File.Copy(cenaArq, antes + "ReeloCity.unity");
    foreach (var (n, s) in recortes.Concat(patio)) Backup(raiz.Find(n), antes, rel);
    if (!AssetDatabase.IsValidFolder(PASTA.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/Recortes", "T14");
    // materiais/modelo das ruas da Laje Nova
    var matAsf = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Asfalto_LajeNova.mat");
    var matCal = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada_LajeNova.mat");
    var matGuia = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Meio_fio.002.mat");
    if (!matAsf || !matCal || !matGuia) return "ERRO: material das ruas não achado";
    var modelo = (mv.Find("Asfalto_Rua_do_Patio") ?? mv.Find("Asfalto_LN_Rampa_S")).gameObject; var mrMod = modelo.GetComponent<MeshRenderer>();
    int layer = modelo.layer; var flags = GameObjectUtility.GetStaticEditorFlags(modelo); var sombra = mrMod.shadowCastingMode;
    // ---- 2. recortes
    foreach (var (nome, subs) in recortes) {
      var t = raiz.Find(nome); if (!t) continue;
      var mf = t.GetComponent<MeshFilter>(); var m = mf.sharedMesh; int vAntes = m.vertexCount; var ap = AssetDatabase.GetAssetPath(m);
      int ntri = subs.Sum(s => s.p.Length / 3);
      if (ntri == 0) {   // ficou vazia: apaga o objeto e o asset (se for só dele)
        Object.DestroyImmediate(t.gameObject);
        if (!string.IsNullOrEmpty(ap) && ap.EndsWith(".asset") && AssetDatabase.LoadAllAssetsAtPath(ap).Length == 1) AssetDatabase.DeleteAsset(ap);
        rel.Append($"APAGADO {nome} (vazio) asset {ap}\n"); continue; }
      bool proprio = !string.IsNullOrEmpty(ap) && ap.EndsWith(".asset") && AssetDatabase.LoadAllAssetsAtPath(ap).Length == 1;
      if (proprio) { Encher(m, t, subs); EditorUtility.SetDirty(m); }
      else { var m2 = new Mesh(); Encher(m2, t, subs); m = NovoAsset(m2, PASTA, nome.Replace("/", "_") + "_T14"); mf.sharedMesh = m; }
      var mc = t.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
      rel.Append($"{nome}: {vAntes} -> {m.vertexCount} vért ({(proprio ? "mesmo asset" : "asset novo")})\n");
    }
    // ---- 3. rua nova
    foreach (var (nome, subs) in novas) {
      var velho = mv.Find(nome); if (velho) Object.DestroyImmediate(velho.gameObject);
      var go = new GameObject(nome); go.transform.SetParent(mv, false); go.layer = layer; GameObjectUtility.SetStaticEditorFlags(go, flags);
      var m = new Mesh(); int nt = Encher(m, go.transform, subs); m = NovoAsset(m, MV, nome);
      go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = sombra; mr.receiveShadows = true;
      bool sinal = nome.StartsWith("Sinalizacao"); var am = mv.Find("Sinalizacao_amarela").gameObject;
      mr.sharedMaterials = nome.StartsWith("Asfalto") ? new[] { matAsf } : sinal ? new[] { am.GetComponent<MeshRenderer>().sharedMaterials[0] } : new[] { matCal, matGuia };
      if (sinal) { mr.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(am)); go.layer = am.layer; }
      else go.AddComponent<MeshCollider>().sharedMesh = m;
      rel.Append($"novo {nome}: {m.vertexCount} vért, {nt} tri, {m.subMeshCount} sub\n");
    }
    // ---- 4. pátio
    foreach (var (nome, subs) in patio) {
      var t = raiz.Find(nome); if (!t) { rel.Append($"sem {nome}\n"); continue; }
      var mf = t.GetComponent<MeshFilter>(); var m = new Mesh(); int nt = Encher(m, t, subs); m = NovoAsset(m, PASTA, t.name + "_T14"); mf.sharedMesh = m;
      var mr = t.GetComponent<MeshRenderer>(); if (mr.sharedMaterials.Length < m.subMeshCount) rel.Append($"AVISO {nome}: {mr.sharedMaterials.Length} materiais < {m.subMeshCount} sub\n");
      var mc = t.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
      rel.Append($"pátio {nome}: {nt} tri\n");
    }
    // ---- 5. vaso e lona laranja
    var vaso = ln.Find("Vaso_009");
    if (vaso) { var d = PJ["vaso_009"]["para"]; var rs = vaso.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      var p0 = vaso.position; vaso.position += new Vector3((float)d[0] - b.center.x, 0, (float)d[1] - b.center.z); rel.Append($"Vaso_009 {p0} -> {vaso.position}\n"); }
    var lar = ln.Find("Lona_Patio_Laranja"); if (lar) { Object.DestroyImmediate(lar.gameObject); rel.Append("APAGADA Lona_Patio_Laranja (desligada, no meio da pista)\n"); }
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
    int n115 = File.ReadAllText(cenaArq).Split('\n').Count(l => l.StartsWith("--- !u!115"));
    rel.Append($"cena salva={ok} blocos !u!115={n115}\n");
    File.WriteAllText(T14 + "saida/aplicar.log", rel.ToString());
    return rel.ToString().Replace("\n", " | ");
  }
}

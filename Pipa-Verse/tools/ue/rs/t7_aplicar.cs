// T7 (20/10/2026) — Laje Nova, RUA CURVADA (LN_Rua_Media): aplica a malha nova gerada por
// tools/agentes_20-10/T7_rua_curva/py/parte2.py. FORA DO PLAY, com a trava.
//  1. backup da cena e dos .asset das malhas mexidas em tools/agentes_20-10/T7_rua_curva/antes/
//  2. recortes.bin: troca o CONTEÚDO das malhas vizinhas (mesmo asset, mesmas referências) pela versão recortada na zona da rua
//  3. rua_nova.bin: cria MalhaViaria/LN_RuaCurva_* (asfalto, calçada+meio-fio, muro, faixas) com os materiais das ruas aprovadas,
//     MeshCollider, camada e flags estáticas do asfalto antigo
//  4. APAGA MalhaViaria/Asfalto_LN_Rua_Media e Calcada_LN_Rua_Media (objetos e .asset)
//  5. salva a cena; confere 0 blocos !u!115
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Rendering;
using System.IO; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string T7 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/";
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
  static void Encher(Mesh m, Transform t, List<(Vector3[] p, float[] a)> subs) {
    var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var idx = new List<int[]>();
    foreach (var (p, a) in subs) { var I = new int[p.Length];
      for (int k = 0; k < p.Length; k++) { I[k] = V.Count; V.Add(t.InverseTransformPoint(p[k])); U.Add(new Vector2(a[k * 5], a[k * 5 + 1]));
        N.Add(t.InverseTransformDirection(new Vector3(a[k * 5 + 2], a[k * 5 + 3], a[k * 5 + 4])).normalized); }
      idx.Add(I); }
    m.Clear(); m.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
    m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = idx.Count;
    for (int s = 0; s < idx.Count; s++) m.SetTriangles(idx[s], s, false);
    m.RecalculateBounds(); m.RecalculateTangents();
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var raiz = GameObject.Find("ReeloCityBairros").transform; var mv = raiz.Find("MalhaViaria"); var cena = raiz.gameObject.scene;
    var rel = new System.Text.StringBuilder();
    // ---- 1. backup
    var antes = T7 + "antes/"; Directory.CreateDirectory(antes);
    var cenaArq = Path.GetFullPath(cena.path); if (!File.Exists(antes + "ReeloCity.unity")) File.Copy(cenaArq, antes + "ReeloCity.unity");
    var recortes = Ler(T7 + "saida/recortes.bin"); var novas = Ler(T7 + "saida/rua_nova.bin");
    // segurança: a malha viva tem que ser a mesma do dump (outro agente pode ter mexido nela depois)
    var vd = (Newtonsoft.Json.Linq.JObject)Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(T7 + "saida/relatorio.json"))["vert_dump"];
    foreach (var (nome, _) in recortes) { var t = raiz.Find(nome); if (!t) return "ABORTADO: sumiu " + nome;
      int vv = t.GetComponent<MeshFilter>().sharedMesh.vertexCount; var esp = vd[nome]; if (esp != null && (int)esp != vv) return $"ABORTADO: {nome} mudou desde o dump ({(int)esp} -> {vv}); refazer dump"; }
    if (mv.Find("Asfalto_LN_Rua_Media") == null) return "ABORTADO: Asfalto_LN_Rua_Media já não existe (já aplicado?)";
    var tocadas = recortes.Select(r => r.nome).Concat(new[] { "MalhaViaria/Asfalto_LN_Rua_Media", "MalhaViaria/Calcada_LN_Rua_Media" });
    foreach (var n in tocadas) { var t = raiz.Find(n); if (!t) continue; var ap = AssetDatabase.GetAssetPath(t.GetComponent<MeshFilter>().sharedMesh);
      if (string.IsNullOrEmpty(ap) || !ap.EndsWith(".asset")) { rel.Append($"AVISO {n}: malha fora de .asset ({ap})\n"); continue; }
      var dst = antes + n.Replace("/", "__") + "__" + Path.GetFileName(ap); if (!File.Exists(dst)) File.Copy(Path.GetFullPath(ap), dst); }
    // ---- 2. recortes
    foreach (var (nome, subs) in recortes) {
      var t = raiz.Find(nome); if (!t) { rel.Append($"sem {nome}\n"); continue; }
      var mf = t.GetComponent<MeshFilter>(); var m = mf.sharedMesh; int antesV = m.vertexCount;
      int usos = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(f => f.sharedMesh == m);
      if (usos > 1 || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m)) || !AssetDatabase.GetAssetPath(m).EndsWith(".asset")) {   // malha de modelo importado: vira .asset novo
        var m2 = new Mesh { name = m.name + "_T7" }; Encher(m2, t, subs); var cam = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/" + nome.Replace("/", "_") + "_T7.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(cam)) AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m2, cam); mf.sharedMesh = m2; m = m2; }
      else { Encher(m, t, subs); EditorUtility.SetDirty(m); }
      var mc = t.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
      rel.Append($"{nome}: {antesV} -> {m.vertexCount} vért\n");
    }
    // ---- 3. novas
    var asfV = mv.Find("Asfalto_LN_Rua_Media"); var calV = mv.Find("Calcada_LN_Rua_Media");
    Material[] matAsf = asfV ? asfV.GetComponent<MeshRenderer>().sharedMaterials : null, matCal = calV ? calV.GetComponent<MeshRenderer>().sharedMaterials : null;
    if (matAsf == null) { var a = mv.Find("Asfalto_LN_Rampa_S"); matAsf = a.GetComponent<MeshRenderer>().sharedMaterials; }
    if (matCal == null) { var a = mv.Find("Calcada_LN_Rampa_S"); matCal = a.GetComponent<MeshRenderer>().sharedMaterials; }
    var matMuro = mv.Find("Rampa_muros").GetComponent<MeshRenderer>().sharedMaterials[0];
    var matAm = mv.Find("Sinalizacao_amarela").GetComponent<MeshRenderer>().sharedMaterials[0];
    var matBr = mv.Find("Sinalizacao_branca").GetComponent<MeshRenderer>().sharedMaterials[0];
    var modelo = (asfV ? asfV : mv.Find("Asfalto_LN_Rampa_S")).gameObject; var mrMod = modelo.GetComponent<MeshRenderer>();
    var flags = GameObjectUtility.GetStaticEditorFlags(modelo);
    var sinalMod = mv.Find("Sinalizacao_branca").gameObject;
    foreach (var (nome, subs) in novas) {
      var velho = mv.Find(nome); if (velho) Object.DestroyImmediate(velho.gameObject);
      var go = new GameObject(nome); go.transform.SetParent(mv, false); bool sinal = nome.Contains("Faixa");
      go.layer = (sinal ? sinalMod : modelo).layer; GameObjectUtility.SetStaticEditorFlags(go, sinal ? GameObjectUtility.GetStaticEditorFlags(sinalMod) : flags);
      var m = new Mesh { name = nome }; Encher(m, go.transform, subs);
      var cam = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/" + nome + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam)) AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam);
      go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>();
      mr.shadowCastingMode = sinal ? ShadowCastingMode.Off : mrMod.shadowCastingMode; mr.receiveShadows = true;
      if (nome.EndsWith("Asfalto")) mr.sharedMaterials = new[] { matAsf[0] };
      else if (nome.EndsWith("Calcada")) mr.sharedMaterials = new[] { matCal[0], matCal.Length > 1 ? matCal[1] : matCal[0] };
      else if (nome.EndsWith("Muro")) mr.sharedMaterials = new[] { matMuro };
      else if (nome.EndsWith("amarela")) mr.sharedMaterials = new[] { matAm };
      else mr.sharedMaterials = new[] { matBr };
      if (!sinal) go.AddComponent<MeshCollider>().sharedMesh = m;
      rel.Append($"novo {nome}: {m.vertexCount} vért, {m.subMeshCount} sub\n");
    }
    // ---- 4. apagar o antigo
    foreach (var t in new[] { asfV, calV }) { if (!t) continue; var ap = AssetDatabase.GetAssetPath(t.GetComponent<MeshFilter>().sharedMesh); var n = t.name;
      Object.DestroyImmediate(t.gameObject);
      if (!string.IsNullOrEmpty(ap) && ap.EndsWith(".asset") && AssetDatabase.LoadAllAssetsAtPath(ap).Length == 1) { AssetDatabase.DeleteAsset(ap); rel.Append($"apagado {n} + {ap}\n"); } else rel.Append($"apagado {n} (asset {ap} mantido: compartilhado)\n"); }
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
    int n115 = File.ReadAllText(cenaArq).Split('\n').Count(l => l.StartsWith("--- !u!115"));
    rel.Append($"cena salva={ok} blocos !u!115={n115}\n");
    File.WriteAllText(T7 + "saida/aplicar.log", rel.ToString());
    return rel.ToString().Replace("\n", " | ");
  }
}

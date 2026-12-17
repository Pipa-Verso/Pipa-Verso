// t24g (22/11/2026, Eduardo: "Esse graffite ta errado, pode remover ele."): APAGA o grafite "Junk the Funk" (Pixacoes_7.png,
// MAT_Pix_7.png) das pistas de skate PISTA_SkateReelo. Ele é uma peça do objeto SM_Pix_PISTA_SkateReelo do FBX, que também tem as
// outras 3 pixações (3, 5, 9), que ficam. Pela LEI "tirar = apagar" a GEOMETRIA dele sai: uma cópia da malha sem a submalha do MAT_Pix_7
// (e sem os vértices que só ela usava) vai em Models/SM_Pix_PISTA_SkateReelo_sem7.asset, e as instâncias passam a usar essa malha
// com a lista de materiais sem o MAT_Pix_7. Não troca material de nada, não mexe no concreto (a parede) nem no FBX.
// Faz na FONTE (Cenas/ReeloCity.unity) e no NÚCLEO gerado (Gerado/Cidade/ReeloCity.unity, onde a pista fica no Play por setores; ela
// não está em nenhuma cena de setor), e acerta a marca geracao.json se os setores estavam em dia antes (as duas cenas mudaram igual).
// ARG: "seco" = só lista; "aplicar" = cria a malha, troca e grava.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.IO; using System.Collections.Generic;
public static class Script {
  const string MODO = "@ARG@";
  const string NOME = "SM_Pix_PISTA_SkateReelo", MAT = "MAT_Pix_7.png";
  const string NOVA = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pix_PISTA_SkateReelo_sem7.asset";
  static string Cam(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
  static Mesh SemSub(Mesh m, int tira) {
    var usados = new List<int>(); var mapa = new Dictionary<int, int>(); var subs = new List<int[]>();
    for (int s = 0; s < m.subMeshCount; s++) { if (s == tira) continue; var T = m.GetTriangles(s); var n = new int[T.Length];
      for (int i = 0; i < T.Length; i++) { if (!mapa.TryGetValue(T[i], out int q)) { q = usados.Count; mapa[T[i]] = q; usados.Add(T[i]); } n[i] = q; } subs.Add(n); }
    var r = new Mesh { name = NOME + "_sem7" }; if (usados.Count > 65535) r.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    T2[] Pega<T2>(T2[] a) => a != null && a.Length == m.vertexCount ? usados.Select(i => a[i]).ToArray() : null;
    r.vertices = Pega(m.vertices); var nn = Pega(m.normals); if (nn != null) r.normals = nn; var tg = Pega(m.tangents); if (tg != null) r.tangents = tg;
    var cc = Pega(m.colors); if (cc != null) r.colors = cc;
    for (int ch = 0; ch < 8; ch++) { var uv = new List<Vector2>(); m.GetUVs(ch, uv); if (uv.Count == m.vertexCount) r.SetUVs(ch, usados.Select(i => uv[i]).ToList()); }
    r.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) r.SetTriangles(subs[s], s);
    r.RecalculateBounds(); return r;
  }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); if (s.isDirty) return "ERRO: cena " + s.path + " com mudança sem salvar"; }
    var setup = EditorSceneManager.GetSceneManagerSetup();
    var sb = new StringBuilder();
    bool emDiaAntes = PipaVerse.EditorTools.Cidade.GeradorCidade.EmDia(out var porqueAntes);
    sb.AppendLine("antes: " + porqueAntes);
    Mesh nova = AssetDatabase.LoadAssetAtPath<Mesh>(NOVA);
    foreach (var caminho in new[] { "Assets/PipaVerse/Cenas/ReeloCity.unity", "Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity" }) {
      var cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
      var alvos = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name == NOME).ToList();
      sb.AppendLine($"{caminho}: {alvos.Count} objeto(s) {NOME}");
      int trocados = 0;
      foreach (var t in alvos) {
        var r = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
        if (!r || !m) { sb.AppendLine("  sem renderer/malha: " + Cam(t)); continue; }
        var mats = r.sharedMaterials; var M = r.localToWorldMatrix; var V = m.vertices;
        sb.AppendLine($"  {Cam(t)} malha={m.name}@{AssetDatabase.GetAssetPath(m)} sub={m.subMeshCount} v={m.vertexCount}");
        int tira = -1;
        for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); if (T.Length == 0) continue; var b = new Bounds(M.MultiplyPoint3x4(V[T[0]]), Vector3.zero); foreach (var i in T) b.Encapsulate(M.MultiplyPoint3x4(V[i]));
          string mn = s < mats.Length && mats[s] ? mats[s].name : "null"; if (mn == MAT) tira = s;
          sb.AppendLine($"    sub{s} {mn} tri={T.Length / 3} mundo min={b.min.ToString("F2")} max={b.max.ToString("F2")}"); }
        if (MODO != "aplicar") continue;
        if (m.name == NOME + "_sem7") { sb.AppendLine("    já sem o MAT_Pix_7"); continue; }
        if (tira < 0) { sb.AppendLine("    ERRO: sem submalha " + MAT); continue; }
        if (nova == null) { nova = SemSub(m, tira); AssetDatabase.CreateAsset(nova, NOVA); AssetDatabase.SaveAssets(); sb.AppendLine($"    malha nova {NOVA}: sub={nova.subMeshCount} v={nova.vertexCount} (antes v={m.vertexCount})"); }
        mf.sharedMesh = nova; r.sharedMaterials = mats.Where((x, i) => i != tira).ToArray();
        EditorUtility.SetDirty(mf); EditorUtility.SetDirty(r); PrefabUtility.RecordPrefabInstancePropertyModifications(mf); PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        trocados++;
      }
      if (MODO != "aplicar") continue;
      sb.AppendLine($"  trocados={trocados}");
      EditorSceneManager.MarkSceneDirty(cena);
      sb.AppendLine("  salvo=" + EditorSceneManager.SaveScene(cena));
    }
    if (MODO == "aplicar" && !emDiaAntes) sb.AppendLine("marca NÃO mexida: os setores já estavam desatualizados antes (outra mudança na fonte) -> registrar em regerar_pendente.txt");
    if (MODO == "aplicar" && emDiaAntes) {
      var marca = "Assets/PipaVerse/Gerado/Cidade/geracao.json"; var fi = new FileInfo(Path.GetFullPath("Assets/PipaVerse/Cenas/ReeloCity.unity"));
      var txt = File.ReadAllText(marca);
      txt = System.Text.RegularExpressions.Regex.Replace(txt, "\"fonteBytes\": \\d+", "\"fonteBytes\": " + fi.Length);
      txt = System.Text.RegularExpressions.Regex.Replace(txt, "\"fonteData\": \\d+", "\"fonteData\": " + fi.LastWriteTimeUtc.Ticks);
      File.WriteAllText(marca, txt); AssetDatabase.ImportAsset(marca);
      sb.AppendLine($"marca geracao.json: fonteBytes={fi.Length} fonteData={fi.LastWriteTimeUtc.Ticks} EmDia={PipaVerse.EditorTools.Cidade.GeradorCidade.EmDia(out var porque)} ({porque})");
    }
    try { if (setup != null && setup.Length > 0 && setup.Any(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup); } catch (System.Exception e) { sb.AppendLine("cenas de antes não voltaram: " + e.Message); }
    return sb.ToString();
  }
}

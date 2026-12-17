// O12L (15/11): com os prédios fora da rua, os 5 postes que o O12L mudou de lugar (0005, 0006, 0500, 0501, 0542) voltam ao lugar
// original e os vãos/ramais deles voltam à malha original do .glb (desfaz o override do prefab; se não for prefab, procura no .glb a
// malha de mesmo nome-base e mesmo número de vértices). Ficam: Ramal_RE_0419 (248) e Ramal_RE_0416 (93), tratados à parte.
// Apaga os .asset _o12l que deixaram de ser usados. Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static readonly Dictionary<string, Vector3> ORIG = new Dictionary<string, Vector3> {
    { "Poste_RE_0005", new Vector3(-205.00f, 0.15f, 215.23f) }, { "Poste_RE_0006", new Vector3(-205.00f, 0.15f, 249.22f) },
    { "Poste_RE_0500", new Vector3(215.61f, 0.15f, 421.45f) }, { "Poste_RE_0501", new Vector3(215.36f, 0.15f, 451.37f) }, { "Poste_RE_0542", new Vector3(469.70f, 0.15f, 440.52f) } };
  const string PF = "Assets/PipaVerse/Cenario/LowPoly_Predios/Fios/";
  static readonly HashSet<string> MEUS = new HashSet<string>("Fios_RE_0005_0006,Fios_RE_0005_0105,Fios_RE_0005_0105.007_1,Fios_RE_0005_0105.007_2,Fios_RE_0006_0007,Fios_RE_0006_0106,Fios_RE_0006_0106.007_1,Fios_RE_0453_0500,Fios_RE_0453_0500.001_1,Fios_RE_0453_0500.001_2,Fios_RE_0461_0542,Fios_RE_0461_0542.001_1,Fios_RE_0461_0542.001_2,Fios_RE_0499_0500,Fios_RE_0499_0500.005_1,Fios_RE_0500_0501,Fios_RE_0500_0501.003_1,Fios_RE_0500_0501.003_2,Fios_RE_0501_0502,Fios_RE_0501_0502.003_1,Fios_RE_0542_0543,Fios_RE_0542_0543.005_1,Fios_RE_0546_0542,Fios_RE_0546_0542.003_1,Fios_RE_0760_0501,Fios_RE_0760_0501_1,Ramal_RE_0422,Ramal_RE_0422.007_1,Ramal_RE_0424,Ramal_RE_0424.007_1,Ramal_RE_0432,Ramal_RE_0432.007_1,Ramal_RE_0512,Ramal_RE_0512.007_1,Ramal_RE_0514,Ramal_RE_0514.007_1".Split(','));   // malhas que o O12L refez em 15/11 (fios_postes_aplicar.txt)
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); var sb = new StringBuilder(); int np = 0, nf = 0, nerr = 0;
    foreach (var t in rede.GetComponentsInChildren<Transform>(true).Where(t => ORIG.ContainsKey(t.name))) {
      bool rev = false;
      if (PrefabUtility.IsPartOfPrefabInstance(t)) { var so = new SerializedObject(t); var pp = so.FindProperty("m_LocalPosition");
        if (pp != null && pp.prefabOverride) { PrefabUtility.RevertPropertyOverride(pp, InteractionMode.UserAction); rev = true; } }
      if (!rev || (t.position - ORIG[t.name]).magnitude > 0.05f) { Undo.RecordObject(t, "o12l"); t.position = ORIG[t.name]; }
      sb.Append($"{t.name} -> {t.position:F2} (override desfeito={rev})\n"); np++;
    }
    var glbs = new[] { "Assets/PipaVerse/Cenario/RedeEletrica/RE_Fiacao.glb", "Assets/PipaVerse/Cenario/RedeEletrica/RE_Ramais.glb" }
      .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>()).ToList();
    var usados = new HashSet<string>();
    foreach (var mf in rede.GetComponentsInChildren<MeshFilter>(true)) {
      var cam = mf.sharedMesh ? AssetDatabase.GetAssetPath(mf.sharedMesh) : ""; if (!cam.StartsWith(PF) || !MEUS.Contains(mf.name)) continue;
      if (mf.name.StartsWith("Ramal_RE_0419") || mf.name.StartsWith("Ramal_RE_0416")) { usados.Add(cam); continue; }
      bool ok = false;
      if (PrefabUtility.IsPartOfPrefabInstance(mf)) { var so = new SerializedObject(mf); var pm = so.FindProperty("m_Mesh");
        if (pm != null && pm.prefabOverride) { PrefabUtility.RevertPropertyOverride(pm, InteractionMode.UserAction); ok = mf.sharedMesh != null && !AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(PF); } }
      if (!ok) { var nv = mf.sharedMesh.vertexCount; var baseN = mf.name.Split('.')[0]; if (baseN.EndsWith("_1") || baseN.EndsWith("_2")) baseN = baseN.Substring(0, baseN.Length - 2);
        var cand = glbs.Where(m => m.name.StartsWith(baseN) && m.vertexCount == nv).ToList();
        if (cand.Count == 1) { Undo.RecordObject(mf, "o12l"); mf.sharedMesh = cand[0]; ok = true; } }
      if (ok) { nf++; sb.Append($"  {mf.name} -> {mf.sharedMesh.name} ({AssetDatabase.GetAssetPath(mf.sharedMesh)})\n"); }
      else { nerr++; usados.Add(cam); sb.Append($"  {mf.name}: NÃO ACHEI A ORIGINAL (fica a do O12L)\n"); }
    }
    int apag = 0;
    foreach (var g in AssetDatabase.FindAssets("t:Mesh", new[] { PF.TrimEnd('/') })) { var p = AssetDatabase.GUIDToAssetPath(g); var m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
      if (m != null && MEUS.Contains(System.IO.Path.GetFileNameWithoutExtension(p)) && !usados.Contains(p)) { if (AssetDatabase.DeleteAsset(p)) apag++; } }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    var r = $"postes {np}, malhas devolvidas {nf}, sem original {nerr}, .asset _o12l apagados {apag}\n" + sb;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/postes_voltar.txt", r); return r;
  }
}

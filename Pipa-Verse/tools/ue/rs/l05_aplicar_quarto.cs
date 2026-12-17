// 02/12/2026 (lote 01/12, item 05 — quarto único = "Quarto depois.mp4"). Aplicador ÚNICO da cena Quarto.unity (fora do Play, com a trava).
// 1) As peças do enredo da Cena 1 (caixa, papel de seda, fotos, pipinha e o Carretel_v3) passam da sala do adulto para a sala da
//    criança com as MESMAS coordenadas locais (as duas salas foram feitas no mesmo referencial do Blender: porta em x 0,06 z −0,775
//    nas duas; a caixa cai no chão livre entre a cama, o guarda-roupa e a porta). As malhas delas saem do Quarto_Adulto.glb para
//    assets próprios (Cenario/Prologo/Caixa_Prologo/*.asset) e os materiais *_compr delas mudam de pasta (mesmo guid), para o glb
//    do adulto poder ser APAGADO sem quebrar nada.
// 2) A `entrada` da sala da criança recebe o lugar/direção da entrada do adulto (a mesma vista aprovada da caixa com pitch −0,6).
// 3) A sala da criança fica ATIVA no arquivo; a sala do adulto é APAGADA inteira; a cena é salva.
// 4) Apaga os assets que eram só do adulto: Quarto_Adulto.glb, Comprimido/Quarto_Adulto (o que sobrou), PC_Tela_Menu_*.png.
// Reaplicável: se a sala do adulto já não existe, não faz nada.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.Text; using System.Text.RegularExpressions;
public static class Script {
  const string CENA = "Assets/PipaVerse/Cenas/Quarto.unity";
  const string GLB = "Assets/PipaVerse/Cenario/Prologo/Quarto_Adulto.glb";
  const string MAT_ADULTO = "Assets/PipaVerse/Cenario/Prologo/Comprimido/Quarto_Adulto";
  const string PASTA_MALHA = "Assets/PipaVerse/Cenario/Prologo/Caixa_Prologo";
  const string PASTA_MAT = "Assets/PipaVerse/Cenario/Prologo/Comprimido/Caixa_Prologo";
  static readonly Regex PECA = new Regex("^(Caixa_|Papel_Seda_|Foto_|Pipinha_)");
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "em Play/compilando: nada feito";
    var sb = new StringBuilder();
    var cena = SceneManager.GetSceneByPath(CENA); bool abriu = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Additive); abriu = true; }
    Transform inter = null;
    foreach (var r in cena.GetRootGameObjects()) if (r.name == "Interiores") inter = r.transform;
    var adulto = inter != null ? inter.Find("Interior_prologo_adulto") : null;
    var crianca = inter != null ? inter.Find("Interior_prologo_crianca") : null;
    if (crianca == null) { if (abriu) EditorSceneManager.CloseScene(cena, true); return "ERRO: sala da criança não existe"; }
    if (adulto == null) { if (abriu) EditorSceneManager.CloseScene(cena, true); return "já aplicado (sem sala do adulto)"; }
    var cenaA = adulto.Find("cena"); var cenaC = crianca.Find("cena");
    if (!AssetDatabase.IsValidFolder(PASTA_MALHA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/Prologo", "Caixa_Prologo");
    if (!AssetDatabase.IsValidFolder(PASTA_MAT)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/Prologo/Comprimido", "Caixa_Prologo");
    var malhas = new Dictionary<Mesh, Mesh>(); var mats = new Dictionary<Material, Material>();
    var pecas = new List<Transform>();
    foreach (Transform t in cenaA) if (PECA.IsMatch(t.name)) pecas.Add(t);
    var car = adulto.Find("Carretel_v3");
    int nMalha = 0, nMat = 0;
    foreach (var p in pecas) {
      foreach (var mf in p.GetComponentsInChildren<MeshFilter>(true)) mf.sharedMesh = MalhaPropria(mf.sharedMesh, malhas, ref nMalha);
      foreach (var mc in p.GetComponentsInChildren<MeshCollider>(true)) mc.sharedMesh = MalhaPropria(mc.sharedMesh, malhas, ref nMalha);
      foreach (var mr in p.GetComponentsInChildren<Renderer>(true)) {
        var ms = mr.sharedMaterials; bool mudou = false;
        for (int i = 0; i < ms.Length; i++) { var n = MatProprio(ms[i], mats, ref nMat); if (n != ms[i]) { ms[i] = n; mudou = true; } }
        if (mudou) mr.sharedMaterials = ms;
      }
      p.SetParent(cenaC, false);   // mesmas coordenadas locais (cena = identidade nas duas salas)
      sb.Append(p.name).Append(' ');
    }
    if (car != null) { car.SetParent(crianca, false); sb.Append("Carretel_v3 "); }
    // a entrada: o mesmo lugar/direção aprovados da entrada do adulto (a caixa à vista com pitch −0,6)
    var eA = adulto.Find("entrada"); var eC = crianca.Find("entrada");
    if (eA != null && eC != null) { eC.localPosition = eA.localPosition; eC.localRotation = eA.localRotation; }
    crianca.gameObject.SetActive(true);
    Object.DestroyImmediate(adulto.gameObject);
    EditorSceneManager.MarkSceneDirty(cena);
    bool salvou = EditorSceneManager.SaveScene(cena);
    if (abriu) EditorSceneManager.CloseScene(cena, true);
    // conferência: nenhuma peça que ficou na cena aponta para o glb do adulto nem para a pasta de materiais dele
    var dep = AssetDatabase.GetDependencies(CENA, false); int ruins = 0;
    foreach (var d in dep) if (d == GLB || d.StartsWith(MAT_ADULTO + "/")) { ruins++; sb.Append(" AINDA_USA:" + d); }
    if (!salvou || ruins > 0) return $"ERRO salvou={salvou} ruins={ruins} | {sb}";
    // APAGAR o que era só do quarto do adulto
    var apagados = new List<string>();
    foreach (var a in new[] { GLB, MAT_ADULTO, "Assets/PipaVerse/Texturas/Prologo/PC_Tela_Menu_cor.png", "Assets/PipaVerse/Texturas/Prologo/PC_Tela_Menu_emissiva.png" })
      if (AssetDatabase.LoadMainAssetAtPath(a) != null || AssetDatabase.IsValidFolder(a)) { if (AssetDatabase.DeleteAsset(a)) apagados.Add(a); }
    const string TP = "Assets/PipaVerse/Texturas/Prologo";
    if (AssetDatabase.IsValidFolder(TP) && AssetDatabase.FindAssets("", new[] { TP }).Length == 0 && AssetDatabase.DeleteAsset(TP)) apagados.Add(TP);
    AssetDatabase.SaveAssets();
    return $"ok malhas={nMalha} mats={nMat} pecas=[{sb}] apagados=[{string.Join(", ", apagados)}]";
  }
  static Mesh MalhaPropria(Mesh m, Dictionary<Mesh, Mesh> feitas, ref int n) {
    if (m == null || AssetDatabase.GetAssetPath(m) != GLB) return m;
    if (feitas.TryGetValue(m, out var c)) return c;
    c = Object.Instantiate(m); c.name = m.name;
    var caminho = AssetDatabase.GenerateUniqueAssetPath($"{PASTA_MALHA}/{Limpo(m.name)}.asset");
    AssetDatabase.CreateAsset(c, caminho); feitas[m] = c; n++; return c;
  }
  static Material MatProprio(Material m, Dictionary<Material, Material> feitos, ref int n) {
    if (m == null) return m;
    if (feitos.TryGetValue(m, out var c)) return c;
    var p = AssetDatabase.GetAssetPath(m);
    if (p.StartsWith(MAT_ADULTO + "/")) {   // material comprimido do adulto: muda de pasta (mesmo guid)
      var novo = $"{PASTA_MAT}/{System.IO.Path.GetFileName(p)}";
      var erro = AssetDatabase.MoveAsset(p, novo);
      c = erro == "" ? AssetDatabase.LoadAssetAtPath<Material>(novo) : m;
    } else if (p == GLB) {                  // material de dentro do glb: vira asset próprio
      c = new Material(m) { name = m.name };
      AssetDatabase.CreateAsset(c, AssetDatabase.GenerateUniqueAssetPath($"{PASTA_MAT}/{Limpo(m.name)}.mat"));
    } else c = m;
    if (c != m) n++;
    feitos[m] = c; return c;
  }
  static string Limpo(string s) { foreach (var ch in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_'); return s; }
}

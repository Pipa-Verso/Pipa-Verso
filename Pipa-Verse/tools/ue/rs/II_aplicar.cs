// 05/11/2026 agente II (objetos da cidade) — fora do Play. Pedido em tools/agentes_2026-11-05/II_objetos/II_arg.txt: "simular" ou "aplicar".
// A) Transforms intermediários vazios das casas com LOD ("Longe" / "LOD_meio": só Transform, posição/rotação/escala identidade,
//    dentro de um LODGroup): os filhos sobem para a casa (posição no mundo igual) e o vazio é apagado. Quando o "Longe" é a raiz
//    da instância do _LOD1.glb, ela é desempacotada antes (as malhas e materiais continuam os mesmos objetos).
// B) Plantas repetidas sem colisor (arbustos/vincas de PlantasPraca e as monsteras/estrelícias/dypsis das frentes de pedra):
//    viram matrizes num PlantasInstanciadas (mesmas malhas, materiais, níveis e alturas de troca do LODGroup de cada uma).
// Conferências: renderizadores de cada LODGroup e matrizes no mundo iguais antes/depois; nada é fundido; cada casa continua um objeto.
// Manifesto do que foi tirado em II_objetos/manifesto_*.txt (para desfazer).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Collections.Generic; using System.Text; using System.Globalization;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/II_objetos/";
  const string DADOS = "Assets/PipaVerse/Cenario/PlantasPraca/II_plantas_instancias.bytes";
  static readonly string[] PLANTAS_SOLTAS = { "Planta_monstera", "Planta_strelitzia", "Planta_dypsis" };
  static readonly CultureInfo ci = CultureInfo.InvariantCulture;

  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static string Contar(GameObject raiz) {
    var trs = raiz.GetComponentsInChildren<Transform>(true);
    int pis = trs.Count(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject));
    return $"GOs={trs.Length} MeshRenderers={raiz.GetComponentsInChildren<MeshRenderer>(true).Length} LODGroups={raiz.GetComponentsInChildren<LODGroup>(true).Length} raizesPrefab={pis} colisores={raiz.GetComponentsInChildren<Collider>(true).Length}";
  }
  static bool Identidade(Transform t) => t.localPosition.sqrMagnitude < 1e-10f && Quaternion.Angle(t.localRotation, Quaternion.identity) < 1e-3f && (t.localScale - Vector3.one).sqrMagnitude < 1e-10f;
  static bool Igual(Matrix4x4 a, Matrix4x4 b, float eps) { for (int i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > eps) return false; return true; }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (EditorApplication.isCompiling) return "ERRO: compilando";
    bool aplicar = System.IO.File.ReadAllText(DIR + "II_arg.txt").Trim() == "aplicar";
    var cena = SceneManager.GetSceneByName("ReeloCity"); if (!cena.IsValid() || !cena.isLoaded) return "ERRO: ReeloCity nao esta aberta";
    var raiz = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "ReeloCityBairros"); if (!raiz) return "ERRO: sem ReeloCityBairros";
    var sb = new StringBuilder(); var man = new StringBuilder();
    sb.AppendLine((aplicar ? "APLICAR" : "SIMULAR") + " antes: " + Contar(raiz));

    // ---------- A) intermediários vazios ----------
    var inter = new List<Transform>(); var pulos = new Dictionary<string, int>();
    void Pulo(string m) { pulos[m] = pulos.TryGetValue(m, out var v) ? v + 1 : 1; }
    foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
      if (t.name != "Longe" && t.name != "LOD_meio") continue;
      if (t.GetComponents<Component>().Length != 1) { Pulo("tem componente"); continue; }
      if (!Identidade(t)) { Pulo("nao identidade"); continue; }
      if (!t.parent || !t.parent.GetComponentInParent<LODGroup>(true)) { Pulo("sem LODGroup acima"); continue; }
      if (t.childCount == 0) { Pulo("sem filhos"); continue; }
      bool piRaiz = PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject);
      if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject) && !piRaiz) { Pulo("dentro de prefab (nao raiz)"); continue; }
      if (piRaiz && !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) { Pulo("prefab aninhado"); continue; }
      if (piRaiz && (PrefabUtility.GetAddedComponents(t.gameObject).Count > 0 || PrefabUtility.GetRemovedComponents(t.gameObject).Count > 0)) { Pulo("prefab com componentes mexidos"); continue; }
      if (!t.gameObject.activeSelf) { Pulo("desligado"); continue; }
      inter.Add(t);
    }
    // fotografia dos LODGroups e renderizadores afetados
    var grupos = new HashSet<LODGroup>(); foreach (var t in inter) grupos.Add(t.parent.GetComponentInParent<LODGroup>(true));
    var antesLod = new Dictionary<LODGroup, string>();
    string AssinaturaLod(LODGroup g) => string.Join("|", g.GetLODs().Select(l => l.screenRelativeTransitionHeight.ToString("R", ci) + ":" + string.Join(",", l.renderers.Select(r => r ? r.GetInstanceID().ToString() : "null"))));
    foreach (var g in grupos) antesLod[g] = AssinaturaLod(g);
    var antesM = new Dictionary<Renderer, Matrix4x4>();
    foreach (var t in inter) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) antesM[r] = r.transform.localToWorldMatrix;
    int nPi = inter.Count(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject));
    sb.AppendLine($"A) intermediarios vazios: {inter.Count} (raiz de _LOD1.glb: {nPi}; Longe: {inter.Count(t => t.name == "Longe")}; LOD_meio: {inter.Count(t => t.name == "LOD_meio")}) renderizadores debaixo: {antesM.Count} LODGroups: {grupos.Count} | pulados: " + string.Join(", ", pulos.Select(kv => kv.Key + "=" + kv.Value)));
    var porBairro = inter.GroupBy(t => string.Join("/", Caminho(t).Split('/').Take(3))).Select(g => g.Key + "=" + g.Count());
    sb.AppendLine("   por grupo: " + string.Join(", ", porBairro));

    // ---------- C) frentes de pedra: (b) Box -> BoxCollider no "Colisores"; (c) renderer do LOD0 no objeto do LODGroup ----------
    var frentes = raiz.transform.Find("Bairro_Vila/Vila_FrentesPedra");
    var boxes = new List<BoxCollider>(); var pulosC = new Dictionary<string, int>();
    void PuloC(string m) { pulosC[m] = pulosC.TryGetValue(m, out var v) ? v + 1 : 1; }
    var lod0 = new List<(LODGroup g, MeshRenderer r)>();
    if (frentes) {
      foreach (var t in frentes.GetComponentsInChildren<Transform>(true)) {
        if (t.name == "Box" && t.parent && t.parent.name == "Colisores") {
          var cs = t.GetComponents<Component>(); var bc = t.GetComponent<BoxCollider>();
          if (cs.Length != 2 || !bc || t.childCount > 0) { PuloC("box com outros componentes"); continue; }
          if (PrefabUtility.IsPartOfAnyPrefab(t.gameObject)) { PuloC("box em prefab"); continue; }
          if (Quaternion.Angle(t.localRotation, Quaternion.identity) > 1e-3f) { PuloC("box girado"); continue; }
          if (!t.gameObject.activeSelf || !bc.enabled) { PuloC("box desligado"); continue; }
          var p = t.parent; if (p.GetComponents<Component>().Any(c => !(c is Transform) && !(c is BoxCollider))) { PuloC("Colisores com outro componente"); continue; }
          if (t.gameObject.layer != p.gameObject.layer || t.tag != p.tag || GameObjectUtility.GetStaticEditorFlags(t.gameObject) != GameObjectUtility.GetStaticEditorFlags(p.gameObject)) { PuloC("box com camada/tag/static diferente"); continue; }
          boxes.Add(bc);
        }
        var g = t.GetComponent<LODGroup>();
        if (g && !PrefabUtility.IsPartOfAnyPrefab(t.gameObject) && !t.GetComponent<Renderer>() && !t.GetComponent<MeshFilter>()) {
          var lods = g.GetLODs(); if (lods.Length == 0 || lods[0].renderers.Length != 1) { PuloC("LOD0 com varios renderers"); continue; }
          var r = lods[0].renderers[0] as MeshRenderer; if (!r || r.transform.parent != t) { PuloC("LOD0 nao e filho direto"); continue; }
          var rt = r.transform; var mf = r.GetComponent<MeshFilter>();
          if (!mf || rt.childCount > 0 || r.GetComponents<Component>().Length != 3 || !Identidade(rt)) { PuloC("LOD0 nao identidade/outros componentes"); continue; }
          if (rt.gameObject.layer != t.gameObject.layer || rt.tag != t.tag || !rt.gameObject.activeSelf) { PuloC("LOD0 camada/tag/desligado"); continue; }
          if (lods.Skip(1).Any(l => l.renderers.Contains(r))) { PuloC("LOD0 repetido em outro nivel"); continue; }
          lod0.Add((g, r));
        }
      }
    }
    sb.AppendLine($"C) frentes: (b) Box alinhados a mover: {boxes.Count}; (c) LOD0 a subir para o LODGroup: {lod0.Count} | pulados: " + string.Join(", ", pulosC.Select(kv => kv.Key + "=" + kv.Value)));

    // ---------- B) plantas ----------
    var plantas = new List<GameObject>(); var pulosP = new Dictionary<string, int>();
    void PuloP(string m) { pulosP[m] = pulosP.TryGetValue(m, out var v) ? v + 1 : 1; }
    foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
      var go = t.gameObject; bool candidato = false;
      if (PrefabUtility.IsOutermostPrefabInstanceRoot(go)) {
        var src = PrefabUtility.GetCorrespondingObjectFromSource(go); var p = src ? AssetDatabase.GetAssetPath(src) : "";
        if (p.StartsWith("Assets/PipaVerse/Cenario/PlantasPraca/") && p.EndsWith(".prefab")) {
          candidato = true;
          if (PrefabUtility.GetAddedComponents(go).Count > 0 || PrefabUtility.GetAddedGameObjects(go).Count > 0 || PrefabUtility.GetRemovedComponents(go).Count > 0 || PrefabUtility.GetRemovedGameObjects(go).Count > 0) { PuloP("prefab com acrescimos/remocoes"); continue; }
          var mods = PrefabUtility.GetPropertyModifications(go) ?? new PropertyModification[0];
          if (mods.Any(m => !(m.propertyPath.StartsWith("m_Local") || m.propertyPath == "m_Name" || m.propertyPath == "m_StaticEditorFlags"))) { PuloP("prefab com outras alteracoes"); continue; }
        }
      } else if (System.Array.IndexOf(PLANTAS_SOLTAS, go.name) >= 0 && !PrefabUtility.IsPartOfAnyPrefab(go)) {
        candidato = true;
        var cs = go.GetComponents<Component>();
        if (t.childCount != 0 || cs.Length != 4 || !go.GetComponent<LODGroup>() || !go.GetComponent<MeshFilter>() || !go.GetComponent<MeshRenderer>()) { PuloP("solta com outros componentes"); continue; }
      }
      if (!candidato) continue;
      if (!go.activeInHierarchy) { PuloP("desligada"); continue; }
      if (go.GetComponentsInChildren<Collider>(true).Length > 0) { PuloP("tem colisor"); continue; }
      if (go.GetComponentsInChildren<MonoBehaviour>(true).Length > 0) { PuloP("tem script"); continue; }
      var lg = go.GetComponent<LODGroup>(); if (!lg || !lg.enabled) { PuloP("sem LODGroup"); continue; }
      var rs = go.GetComponentsInChildren<MeshRenderer>(true);
      if (rs.Any(r => !r.enabled || !r.gameObject.activeInHierarchy || !r.receiveShadows || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || r.gameObject.layer != go.layer)) { PuloP("renderizador diferente"); continue; }
      var noLod = new HashSet<Renderer>(lg.GetLODs().SelectMany(l => l.renderers).Where(r => r));
      if (rs.Any(r => !noLod.Contains(r))) { PuloP("renderizador fora do LOD"); continue; }
      plantas.Add(go);
    }
    // tipos por assinatura (malhas, materiais, sombra, matriz local, alturas, tamanho, referência)
    string Assin(GameObject go, out PipaVerse.PlantasInstanciadas.Tipo tipo) {
      var lg = go.GetComponent<LODGroup>(); var w2l = go.transform.worldToLocalMatrix; var s = new StringBuilder();
      var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
      tipo = new PipaVerse.PlantasInstanciadas.Tipo { Nome = src ? src.name : go.name, Tamanho = lg.size, Referencia = lg.localReferencePoint };
      s.Append(lg.GetLODs().Length + ";");
      var nv = new List<PipaVerse.PlantasInstanciadas.Nivel>();
      foreach (var l in lg.GetLODs()) {
        var partes = new List<PipaVerse.PlantasInstanciadas.Parte>(); s.Append("[");
        foreach (var r in l.renderers) {
          if (!r) continue; var mf = r.GetComponent<MeshFilter>(); var loc = w2l * r.transform.localToWorldMatrix;
          var pt = new PipaVerse.PlantasInstanciadas.Parte { Malha = mf ? mf.sharedMesh : null, Materiais = r.sharedMaterials, Sombra = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off, Local = Igual(loc, Matrix4x4.identity, 1e-4f) ? Matrix4x4.identity : loc };
          partes.Add(pt);
          s.Append("(" + (pt.Malha ? pt.Malha.GetInstanceID() : 0) + ":" + string.Join(",", pt.Materiais.Select(m => m ? m.GetInstanceID() : 0)) + ":" + pt.Sombra + ":" + (pt.Local == Matrix4x4.identity ? "I" : string.Join(",", Enumerable.Range(0, 16).Select(i => pt.Local[i].ToString("F4", ci)))) + ")");
        }
        s.Append("]"); nv.Add(new PipaVerse.PlantasInstanciadas.Nivel { Altura = l.screenRelativeTransitionHeight, Partes = partes.ToArray() });
      }
      tipo.Niveis = nv.ToArray(); return s.ToString();
    }
    var tipos = new List<PipaVerse.PlantasInstanciadas.Tipo>(); var idx = new Dictionary<string, int>(); var porTipo = new List<List<GameObject>>();
    foreach (var go in plantas) {
      var a = Assin(go, out var tp);
      if (!idx.TryGetValue(a, out int i)) { i = tipos.Count; idx[a] = i; tipos.Add(tp); porTipo.Add(new List<GameObject>()); }
      porTipo[i].Add(go);
    }
    int rendPl = plantas.Sum(g => g.GetComponentsInChildren<MeshRenderer>(true).Length), goPl = plantas.Sum(g => g.GetComponentsInChildren<Transform>(true).Length);
    sb.AppendLine($"B) plantas: {plantas.Count} ({goPl} GOs, {rendPl} MeshRenderers) em {tipos.Count} tipos: " + string.Join(", ", tipos.Select((t, i) => $"{t.Nome}={porTipo[i].Count} ({t.Niveis.Length} niveis)")) + " | puladas: " + string.Join(", ", pulosP.Select(kv => kv.Key + "=" + kv.Value)));
    sb.AppendLine("   por grupo: " + string.Join(", ", plantas.GroupBy(g => string.Join("/", Caminho(g.transform).Split('/').Take(3))).Select(g => g.Key + "=" + g.Count())));
    if (!aplicar) { System.IO.File.WriteAllText(DIR + "simular.txt", sb.ToString()); return sb.ToString(); }

    // ================= APLICAR =================
    // A
    man.AppendLine("# II 05/11/2026: intermediarios tirados (caminho do vazio; os filhos subiram para o pai)");
    int unp = 0, tir = 0;
    foreach (var t in inter) {
      man.AppendLine(Caminho(t) + (PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) ? " [raiz " + AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)) + "]" : ""));
      if (PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) { PrefabUtility.UnpackPrefabInstance(t.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); unp++; }
      var pai = t.parent; int sib = t.GetSiblingIndex();
      var filhos = new List<Transform>(); foreach (Transform c in t) filhos.Add(c);
      foreach (var c in filhos) { c.SetParent(pai, true); c.SetSiblingIndex(++sib); }
      Object.DestroyImmediate(t.gameObject); tir++;
    }
    int lodDif = grupos.Count(g => !g || AssinaturaLod(g) != antesLod[g]);
    int mDif = antesM.Count(kv => !kv.Key || !Igual(kv.Key.transform.localToWorldMatrix, kv.Value, 1e-4f));
    sb.AppendLine($"A) aplicado: {tir} vazios tirados ({unp} desempacotados) | LODGroups diferentes: {lodDif} | renderizadores fora do lugar/sumidos: {mDif}");
    if (lodDif > 0 || mDif > 0) { sb.AppendLine("ERRO: conferencia A falhou, cena NAO salva (feche sem salvar)"); System.IO.File.WriteAllText(DIR + "aplicar.txt", sb.ToString()); return sb.ToString(); }
    System.IO.File.WriteAllText(DIR + "manifesto_intermediarios.txt", man.ToString());

    // C (b): cada Box vira um BoxCollider no "Colisores" (mesmo lugar no mundo: centro = posição local + escala·centro; tamanho = |escala|·tamanho)
    var mc = new StringBuilder("# II 05/11/2026: Box tirados (caminho | centro e tamanho no mundo antes)\n");
    int bOk = 0, bErr = 0;
    foreach (var bc in boxes) {
      var t = bc.transform; var p = t.parent; var bAntes = bc.bounds;
      var s = t.localScale; var nv = p.gameObject.AddComponent<BoxCollider>();
      nv.center = t.localPosition + Vector3.Scale(s, bc.center);
      nv.size = new Vector3(Mathf.Abs(s.x * bc.size.x), Mathf.Abs(s.y * bc.size.y), Mathf.Abs(s.z * bc.size.z));
      nv.isTrigger = bc.isTrigger; nv.sharedMaterial = bc.sharedMaterial; nv.includeLayers = bc.includeLayers; nv.excludeLayers = bc.excludeLayers;
      nv.layerOverridePriority = bc.layerOverridePriority; nv.providesContacts = bc.providesContacts; nv.contactOffset = bc.contactOffset;
      Physics.SyncTransforms();
      var bDep = nv.bounds;
      if ((bDep.center - bAntes.center).magnitude > 0.002f || (bDep.size - bAntes.size).magnitude > 0.002f) { Object.DestroyImmediate(nv); bErr++; continue; }
      mc.AppendLine($"{Caminho(t)} | {bAntes.center.ToString("F4")} {bAntes.size.ToString("F4")}");
      Object.DestroyImmediate(t.gameObject); bOk++;
    }
    sb.AppendLine($"C) (b) aplicado: {bOk} Box viraram BoxCollider no Colisores; {bErr} recusados (caixa no mundo diferente, ficaram como estavam)");
    System.IO.File.WriteAllText(DIR + "manifesto_box.txt", mc.ToString());

    // C (c): o renderer do LOD0 (filho em identidade) sobe para o objeto do LODGroup; o LODGroup aponta para o novo
    var ml = new StringBuilder("# II 05/11/2026: LOD0 subidos para o objeto do LODGroup (caminho do filho apagado)\n");
    int lOk = 0, lErr = 0;
    foreach (var (g, r) in lod0) {
      var go = g.gameObject; var mfV = r.GetComponent<MeshFilter>();
      var bAntes = r.bounds; var mats = r.sharedMaterials; var malha = mfV.sharedMesh;
      var flagsV = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
      var mfN = go.AddComponent<MeshFilter>(); mfN.sharedMesh = malha;
      var rN = go.AddComponent<MeshRenderer>(); UnityEditorInternal.ComponentUtility.CopyComponent(r); UnityEditorInternal.ComponentUtility.PasteComponentValues(rN);
      var lods = g.GetLODs(); lods[0].renderers = new Renderer[] { rN }; g.SetLODs(lods);
      bool ok = rN.sharedMaterials.SequenceEqual(mats) && mfN.sharedMesh == malha && (rN.bounds.center - bAntes.center).magnitude < 0.002f && (rN.bounds.size - bAntes.size).magnitude < 0.002f && rN.shadowCastingMode == r.shadowCastingMode && rN.enabled == r.enabled;
      if (!ok) { lods[0].renderers = new Renderer[] { r }; g.SetLODs(lods); Object.DestroyImmediate(rN); Object.DestroyImmediate(mfN); lErr++; continue; }
      if (GameObjectUtility.GetStaticEditorFlags(go) != flagsV) GameObjectUtility.SetStaticEditorFlags(go, flagsV);
      ml.AppendLine(Caminho(r.transform));
      Object.DestroyImmediate(r.gameObject); lOk++;
    }
    int lodNulo = frentes ? frentes.GetComponentsInChildren<LODGroup>(true).Count(x => x.GetLODs().Any(l => l.renderers.Any(y => y == null))) : 0;
    sb.AppendLine($"C) (c) aplicado: {lOk} LOD0 subidos; {lErr} recusados; LODGroups das frentes com renderer nulo: {lodNulo}");
    System.IO.File.WriteAllText(DIR + "manifesto_lod0.txt", ml.ToString());
    if (lodNulo > 0) { sb.AppendLine("ERRO: LODGroup com renderer nulo, cena NAO salva"); System.IO.File.WriteAllText(DIR + "aplicar.txt", sb.ToString()); return sb.ToString(); }

    // B
    var bytes = new List<byte>(); var mp = new StringBuilder("# II 05/11/2026: plantas tiradas da cena e desenhadas por PlantasInstanciadas. tipo | caminho | prefab ou solta | pai | irmao | matriz no mundo (16, linha a linha)\n");
    for (int i = 0; i < tipos.Count; i++) {
      bytes.AddRange(System.BitConverter.GetBytes(porTipo[i].Count));
      foreach (var go in porTipo[i]) {
        var m = go.transform.localToWorldMatrix;
        for (int k = 0; k < 16; k++) bytes.AddRange(System.BitConverter.GetBytes(m[k / 4, k % 4]));
        var lgI = go.GetComponent<LODGroup>(); bytes.AddRange(System.BitConverter.GetBytes(lgI.size));
        bytes.AddRange(System.BitConverter.GetBytes(lgI.localReferencePoint.x)); bytes.AddRange(System.BitConverter.GetBytes(lgI.localReferencePoint.y)); bytes.AddRange(System.BitConverter.GetBytes(lgI.localReferencePoint.z));
        foreach (var l in lgI.GetLODs()) bytes.AddRange(System.BitConverter.GetBytes(l.screenRelativeTransitionHeight));
        var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
        mp.AppendLine($"{i} | {Caminho(go.transform)} | {(src ? AssetDatabase.GetAssetPath(src) : "solta")} | {Caminho(go.transform.parent)} | {go.transform.GetSiblingIndex()} | " + string.Join(" ", Enumerable.Range(0, 16).Select(k => m[k / 4, k % 4].ToString("R", ci))));
      }
    }
    System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + DADOS, bytes.ToArray());
    AssetDatabase.ImportAsset(DADOS, ImportAssetOptions.ForceSynchronousImport);
    var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(DADOS); if (!ta) return sb + "ERRO: dados nao importados";
    System.IO.File.WriteAllText(DIR + "manifesto_plantas.txt", mp.ToString());
    var velho = raiz.transform.Find("Plantas_Instanciadas"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var dono = new GameObject("Plantas_Instanciadas"); dono.transform.SetParent(raiz.transform, false);
    dono.transform.localPosition = Vector3.zero; dono.transform.localRotation = Quaternion.identity; dono.transform.localScale = Vector3.one;
    if (!Igual(dono.transform.localToWorldMatrix, Matrix4x4.identity, 1e-5f)) { dono.transform.SetParent(null, false); SceneManager.MoveGameObjectToScene(dono, cena); }
    dono.layer = 0;
    var comp = dono.AddComponent<PipaVerse.PlantasInstanciadas>(); comp.Tipos = tipos.ToArray(); comp.Dados = ta; comp.Carregar();
    int carregadas = comp.Carregadas;
    foreach (var go in plantas) Object.DestroyImmediate(go);
    sb.AppendLine($"B) aplicado: {plantas.Count} plantas tiradas, {carregadas} carregadas no PlantasInstanciadas ({bytes.Count} bytes em {DADOS})");
    if (carregadas != plantas.Count) { sb.AppendLine("ERRO: contagem B diferente, cena NAO salva (feche sem salvar)"); System.IO.File.WriteAllText(DIR + "aplicar.txt", sb.ToString()); return sb.ToString(); }

    sb.AppendLine("depois: " + Contar(raiz));
    EditorSceneManager.MarkSceneDirty(cena);
    sb.AppendLine(EditorSceneManager.SaveScene(cena) ? "CENA SALVA" : "ERRO ao salvar");
    System.IO.File.WriteAllText(DIR + "aplicar.txt", sb.ToString());
    return sb.ToString();
  }
}

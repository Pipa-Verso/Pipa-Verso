// O12G (13/11/2026, aprovado pelo Eduardo) — troca na cena aberta (ReeloCity, FORA do Play) cada prédio antigo de
// integracao_lp.json pelo low poly novo: o antigo SAI INTEIRO (raiz "Predio_<nome>" / "CasaNova_*": filhos, LOD1, colisores);
// o novo entra no mesmo pai, no centro das peças altas do antigo (sem placa/praça), no chão achado por raio, girado como o antigo,
// com LODGroup (LOD0 + LOD1), BoxCollider da caixa _COL (mansão: MeshCollider da malha _COL) e materiais LP_* compartilhados.
// ARG: "lista" (só calcula e mostra), "teste:a,b,c" (só esses), "todas". Não grava a cena (gravar = o12g_gravar.cs).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string P = "Assets/PipaVerse/Cenario/LowPoly_Predios";
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var j = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json"));
    bool so_lista = ARG == "lista"; HashSet<string> so = ARG.StartsWith("teste:") ? new HashSet<string>(ARG.Substring(6).Split(',')) : null;
    var mats = AssetDatabase.FindAssets("t:Material", new[] { P + "/Materiais" }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).ToDictionary(m => m.name, m => m);
    int mask = PipaVerse.Tri.MascaraCenario;
    var todosT = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var log = new List<string>(); var semChao = new List<string>(); var dentro = new List<string>(); int trocados = 0; long triAntes = 0, triDepois = 0;
    foreach (var p in j.Properties()) {
      if (p.Name.StartsWith("_")) continue; var nome = p.Name; if (so != null && !so.Contains(nome)) continue;
      var v = p.Value; bool casa = nome == "Praca_Casa2"; bool nosso = nome.StartsWith("Predio_") || nome.StartsWith("T31_") || nome == "Predio1";
      List<Transform> raizes = casa ? todosT.Where(t => t != null && t.name.StartsWith("CasaNova_") && t.name.Contains("_Praca_Casa2_") && !t.name.Contains("_LP")).ToList()
                         : nome == "Predio1" ? todosT.Where(t => t != null && t.name.StartsWith("CasaNova_") && t.name.EndsWith("_Predio1")).ToList()
                         : todosT.Where(t => t != null).Where(t => { var st = System.IO.Path.GetFileNameWithoutExtension(((string)v["original"]).Split(' ')[0]); return t.name == (st.StartsWith("Predio_") ? st : "Predio_" + st); }) .Where(t => t.parent != null && (t.parent.name == "PrediosNovos" || t.parent.name == "PrediosReais" || t.parent.name.StartsWith("Predios") || t.parent.name.StartsWith("T31"))).ToList();
      if (raizes.Count == 0) { log.Add($"{nome}: SEM instância na cena"); continue; }
      var glb0 = AssetDatabase.LoadMainAssetAtPath($"{P}/Glb/{(string)v["lod0"]}") as GameObject;
      var glb1 = AssetDatabase.LoadMainAssetAtPath($"{P}/Glb/{(string)v["lod1"]}") as GameObject;
      if (glb0 == null || glb1 == null) { log.Add($"{nome}: ERRO glb não carregou"); continue; }
      var peg = casa ? null : v["pegada_m"].ToObject<float[]>();
      foreach (var r in raizes) {
        // ---- antigo: peças de perto (sem LOD1), peças altas, giro ----
        // só o que APARECE: renderer ligado em objeto ativo (peças desligadas do .glb antigo — placa, praça, sobras — não contam)
        var rends = r.GetComponentsInChildren<MeshRenderer>(false).Where(x => x.enabled && !x.name.EndsWith("_LOD1") && !(x.transform.parent != null && x.transform.parent.name == "LOD1")).ToList();
        foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) triAntes += mf.sharedMesh.triangles.LongLength / 3;
        if (rends.Count == 0) { log.Add($"{nome}: sem renderer em {Caminho(r)}"); continue; }
        float minY = rends.Min(x => x.bounds.min.y);
        var altas = (casa || nosso) ? rends : rends.Where(x => x.bounds.size.y >= 5f || x.bounds.min.y - minY >= 2f).ToList();
        if (altas.Count == 0) altas = rends;
        var b = altas[0].bounds; foreach (var x in altas) b.Encapsulate(x.bounds);
        var pai = r.parent; int camada = rends[0].gameObject.layer; var flags = GameObjectUtility.GetStaticEditorFlags(rends[0].gameObject);
        float rotY = Mathf.Round(r.eulerAngles.y / 90f) * 90f;
        Vector3 pos; Quaternion rot;
        if (casa) { pos = r.position; rot = r.rotation; }
        else {
          // confere o giro pela caixa: largura W do novo tem de cair no eixo do mundo onde a caixa antiga tem esse tamanho
          bool w_em_x = Mathf.Abs(b.size.x - peg[0]) + Mathf.Abs(b.size.z - peg[1]) <= Mathf.Abs(b.size.x - peg[1]) + Mathf.Abs(b.size.z - peg[0]);
          bool gira90 = Mathf.Abs(Mathf.DeltaAngle(rotY, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(rotY, 270f)) < 1f;
          float ganho = Mathf.Abs((Mathf.Abs(b.size.x - peg[0]) + Mathf.Abs(b.size.z - peg[1])) - (Mathf.Abs(b.size.x - peg[1]) + Mathf.Abs(b.size.z - peg[0])));
          if (w_em_x == gira90 && ganho > 1.5f) rotY += 90f;      // giro da raiz não bate com a caixa (pegada quase quadrada: fica o giro da raiz)
          rot = Quaternion.Euler(0f, rotY, 0f);
          pos = new Vector3(b.center.x, minY, b.center.z); }
        // ---- chão por raio (com o antigo desligado), centro + 4 cantos ----
        bool estava = r.gameObject.activeSelf; r.gameObject.SetActive(false); Physics.SyncTransforms();
        var pts = new List<Vector3> { pos };
        if (!casa) foreach (var s in new[] { new Vector2(-.4f, -.4f), new Vector2(.4f, -.4f), new Vector2(.4f, .4f), new Vector2(-.4f, .4f) })
          pts.Add(pos + rot * new Vector3(s.x * peg[0], 0, s.y * peg[1]));
        var chao = new List<float>(); int falta = 0;
        foreach (var q in pts) { if (Physics.Raycast(new Vector3(q.x, pos.y + 120f, q.z), Vector3.down, out var h, 260f, mask, QueryTriggerInteraction.Ignore)) chao.Add(h.point.y); else falta++; }
        if (!casa) {
          if (chao.Count > 0) pos.y = chao.Min();
          if (falta > 0) semChao.Add($"{nome} @ ({pos.x:F1},{pos.z:F1}): {falta}/5 pontos sem chão por baixo; usado y={pos.y:F2}");
        }
        string desc = $"{nome}: {Caminho(r)} → pos ({pos.x:F2},{pos.y:F2},{pos.z:F2}) rotY {rot.eulerAngles.y:F0} | antigo caixa {b.size.x:F1}x{b.size.z:F1} raizY {r.eulerAngles.y:F0} | chão {(chao.Count > 0 ? chao.Min().ToString("F2") + ".." + chao.Max().ToString("F2") : "nenhum")}";
        if (!casa) {  // o que fica DENTRO da pegada nova (com o antigo desligado): outros objetos com colisor
          var meia = new Vector3(peg[0] / 2f - 0.2f, peg[2] / 2f - 0.4f, peg[1] / 2f - 0.2f);
          var den = Physics.OverlapBox(pos + Vector3.up * (peg[2] / 2f + 0.3f), meia, rot, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => h.bounds.max.y > pos.y + 1.2f).Select(h => h.transform.parent != null ? h.transform.parent.name + "/" + h.name : h.name).Distinct().Take(6).ToList();
          if (den.Count > 0) { desc += " | DENTRO: " + string.Join(" ; ", den); dentro.Add(nome + ": " + string.Join(" ; ", den)); } }
        if (so_lista) { r.gameObject.SetActive(estava); log.Add(desc); continue; }
        // ---- novo ----
        var raiz = new GameObject(casa ? r.name.Replace("Praca_Casa2", "Praca_Casa2_LP") : "LP_" + nome);
        raiz.transform.SetParent(pai, false); raiz.transform.SetPositionAndRotation(pos, rot); raiz.transform.localScale = Vector3.one;
        var l0 = (GameObject)Object.Instantiate(glb0, raiz.transform, false); l0.name = "LOD0";
        var l1 = (GameObject)Object.Instantiate(glb1, raiz.transform, false); l1.name = "LOD1";
        // colisor
        var col = l0.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith("_COL"));
        if (col != null) {
          var cm = col.GetComponent<MeshFilter>()?.sharedMesh;
          if (casa && cm != null) { var mc = col.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = cm; var cr = col.GetComponent<MeshRenderer>(); if (cr) Object.DestroyImmediate(cr); col.name = "Colisor"; }
          else if (cm != null) {
            var bc = raiz.AddComponent<BoxCollider>(); var lb = cm.bounds; // caixa em espaço do nó COL -> espaço da raiz
            var c0 = raiz.transform.InverseTransformPoint(col.TransformPoint(lb.center));
            var ex = raiz.transform.InverseTransformVector(col.TransformVector(lb.size)); bc.center = c0; bc.size = new Vector3(Mathf.Abs(ex.x), Mathf.Abs(ex.y), Mathf.Abs(ex.z));
            Object.DestroyImmediate(col.gameObject); }
        }
        // materiais compartilhados LP_* (prédios) / LOD1 da mansão com os materiais do LOD0
        var porNome0 = new Dictionary<string, Material>();
        foreach (var mr in l0.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in mr.sharedMaterials) if (m != null) porNome0[m.name] = m;
        foreach (var mr in l0.GetComponentsInChildren<MeshRenderer>(true).Concat(l1.GetComponentsInChildren<MeshRenderer>(true))) {
          var ms = mr.sharedMaterials;
          for (int i = 0; i < ms.Length; i++) { if (ms[i] == null) continue; var n = ms[i].name;
            if (mats.TryGetValue(n, out var nm)) ms[i] = nm; else if (casa && porNome0.TryGetValue(n, out var m0)) ms[i] = m0; }
          mr.sharedMaterials = ms; }
        // LOD
        var lg = raiz.AddComponent<LODGroup>();
        lg.SetLODs(new[] { new LOD(casa ? 0.25f : 0.30f, l0.GetComponentsInChildren<MeshRenderer>(true).ToArray()), new LOD(0.006f, l1.GetComponentsInChildren<MeshRenderer>(true).ToArray()) });
        lg.RecalculateBounds();
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = camada; GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags); }
        foreach (var mf in l0.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && mf.GetComponent<MeshRenderer>() != null) triDepois += mf.sharedMesh.triangles.LongLength / 3;
        foreach (var mf in l1.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) triDepois += mf.sharedMesh.triangles.LongLength / 3;
        // conferência de posição (mansão: caixa nova x antiga)
        if (casa) { var nb = l0.GetComponentsInChildren<MeshRenderer>(true).Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; }); desc += $" | mansão: centro novo-antigo {(nb.center - b.center).magnitude:F2} m, tam novo {nb.size} antigo {b.size}"; }
        Object.DestroyImmediate(r.gameObject);   // o antigo sai INTEIRO
        trocados++; log.Add(desc);
      } }
    if (!so_lista) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/troca_{(so_lista ? "lista" : so != null ? "teste" : "todas")}.txt", string.Join("\n", log) + "\n\nSEM CHÃO:\n" + string.Join("\n", semChao));
    return $"{(so_lista ? "LISTA" : "TROCADOS")} {trocados} | tri (soma das malhas) antes {triAntes} depois {triDepois} | sem chão {semChao.Count} | com algo dentro {dentro.Count}";
  }
}

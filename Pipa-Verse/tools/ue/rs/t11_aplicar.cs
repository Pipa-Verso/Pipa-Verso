// T11 (20/10/2026) — Laje Nova, rua curvada (Rua_do_Patio + Rampa_Direita): aplica agentes_20-10/T11/plano.json.
// Casas que invadem o corredor de 10 m (pista 7 + calçadas 1,5): "mover" = translada (dx,dz) sem girar; "remover" = apaga,
// e apaga junto o ramal elétrico que descia só para ela (RE_Ramais / Ramal_LN_*, ponta dentro da pegada da casa).
// Grava removidos.json (nome, caminho, prefab, pos, rot) para poder refazer. Fora do Play; backup da cena em T11/antes/.
// ARG: "ver" (só diz o que faria) | "aplicar"
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  static Bounds Caixa(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = "@ARG@" == "aplicar";
    var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T11/";
    var plano = JArray.Parse(System.IO.File.ReadAllText(D + "plano.json"));
    var cid = GameObject.Find("ReeloCityBairros"); var cena = cid.scene; var log = new List<string>();
    if (aplicar) {
      if (cena.isDirty) log.Add("AVISO: cena já estava suja ao entrar (mudança de outro agente não salva será gravada junto)");
      var bk = D + "antes/ReeloCity_antes_T11.unity"; if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk);
    }
    // ramais candidatos
    var ramais = new List<Transform>();
    var re = cid.transform.Find("RedeEletrica/RE_Ramais"); if (re) foreach (Transform t in re) ramais.Add(t);
    var ln = cid.transform.Find("Bairro_LajeNova"); if (ln) foreach (Transform t in ln) if (t.name.StartsWith("Ramal_LN")) ramais.Add(t);
    var removidos = new JArray();
    foreach (JObject e in plano) {
      var cam = (string)e["raiz"]; var go = GameObject.Find(cam);
      if (!go) { log.Add("não achei (já mexido por outro?): " + cam); continue; }
      var t = go.transform;
      if ((string)e["acao"] == "mover") {
        var d = new Vector3((float)e["dx"], 0, (float)e["dz"]);
        log.Add($"MOVER {t.name} {t.position} -> {t.position + d} (dist ao eixo {e["dist_antes"]} -> {e["dist_depois"]} m)");
        if (aplicar) { Undo.RecordObject(t, "T11"); t.position += d; EditorUtility.SetDirty(t); }
      } else {
        var b = Caixa(t); b.Expand(new Vector3(0.6f, 0.6f, 0.6f));
        var dele = new List<Transform>();
        foreach (var r in ramais) { if (!r) continue; bool toca = false;
          foreach (var mf in r.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh) continue; foreach (var v in mf.sharedMesh.vertices) { var w = mf.transform.TransformPoint(v); if (b.Contains(w)) { toca = true; break; } } if (toca) break; }
          if (toca) dele.Add(r); }
        var pf = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
        removidos.Add(new JObject { ["nome"] = t.name, ["caminho"] = cam, ["prefab"] = pf, ["pos"] = new JArray(t.position.x, t.position.y, t.position.z), ["rot"] = new JArray(t.eulerAngles.x, t.eulerAngles.y, t.eulerAngles.z), ["escala"] = new JArray(t.localScale.x, t.localScale.y, t.localScale.z), ["dist_antes"] = e["dist_antes"], ["ramais_removidos"] = new JArray(dele.Select(r => Cam(r))) });
        log.Add($"REMOVER {t.name} (dist {e["dist_antes"]} m) prefab={pf} ramais: {string.Join(",", dele.Select(r => r.name))}");
        if (aplicar) { foreach (var r in dele) Object.DestroyImmediate(r.gameObject); Object.DestroyImmediate(go); }
      }
    }
    if (aplicar) {
      System.IO.File.WriteAllText(D + "removidos.json", removidos.ToString());
      EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
      int n115 = System.IO.File.ReadLines(System.IO.Path.GetFullPath(cena.path)).Count(l => l.StartsWith("--- !u!115"));
      log.Add($"salva={ok} blocos !u!115={n115}");
    }
    System.IO.File.WriteAllText(D + (aplicar ? "aplicar_log.txt" : "ver_log.txt"), string.Join("\n", log));
    return string.Join(" | ", log);
  }
}

// T11 (20/10/2026) — aplica agentes_20-10/T11/plano_casas.json nas casas da Laje Nova (CasasNovas/LajeNova e LajeNova_mais), UMA chamada:
//  altura/mover: põe o pivô em pos (x,y,z) e o giro Y em rot (X/Z ficam como estão), DEPOIS de conferir no próprio Unity com OverlapBox
//               que a casa no lugar novo não entra em nenhum colisor (fora o terreno e ela mesma); se entrar, NÃO move e registra.
//  remover:     apaga a casa e o ramal elétrico que descia só para ela.
// Backup da cena em T11/antes/ (uma vez), salva a cena no fim, conta !u!115. Só fora do Play. ARG: ver | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  static bool Terreno(Collider c) { var n = Cam(c.transform); return n.Contains("Patamar") || n.Contains("Chao") || n.Contains("Asfalto") || n.Contains("Calcada") || n.Contains("MalhaViaria") || n.Contains("Floresta") || n.Contains("Agua"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = "aplicar" == "aplicar";
    var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T11/";
    var plano = JArray.Parse(System.IO.File.ReadAllText(D + "plano_casas.json"));
    var cid = GameObject.Find("ReeloCityBairros"); var cena = cid.scene; var log = new List<string>();
    if (aplicar) { if (cena.isDirty) log.Add("AVISO: cena já suja ao entrar");
      var bk = D + "antes/ReeloCity_antes_T11_casas.unity"; if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk); }
    var ramais = new List<Transform>();
    var re = cid.transform.Find("RedeEletrica/RE_Ramais"); if (re) foreach (Transform t in re) ramais.Add(t);
    var lnb = cid.transform.Find("Bairro_LajeNova"); if (lnb) foreach (Transform t in lnb) if (t.name.StartsWith("Ramal_LN")) ramais.Add(t);
    int nMov = 0, nRem = 0, nPul = 0, nFalta = 0; var removidos = new JArray();
    // 1º remove (libera espaço), depois move
    foreach (var fase in new[] { "remover", "mover" }) foreach (JObject e in plano) {
      var acao = (string)e["acao"]; if ((fase == "remover") != (acao == "remover")) continue;
      var go = GameObject.Find((string)e["raiz"]); if (!go) { log.Add("não achei (já mexida por outro): " + e["raiz"]); nFalta++; continue; }
      var t = go.transform;
      if (acao == "remover") {
        var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); b.Expand(1.2f);
        var dele = ramais.Where(r => r && r.GetComponentsInChildren<MeshFilter>().Any(mf => mf.sharedMesh && mf.sharedMesh.vertices.Any(v => b.Contains(mf.transform.TransformPoint(v))))).ToList();
        removidos.Add(new JObject { ["nome"] = t.name, ["caminho"] = Cam(t), ["prefab"] = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go), ["pos"] = new JArray(t.position.x, t.position.y, t.position.z), ["rot"] = new JArray(t.eulerAngles.x, t.eulerAngles.y, t.eulerAngles.z), ["ramais"] = new JArray(dele.Select(r => Cam(r))), ["motivo"] = string.Join("; ", e["problemas_antes"]) });
        log.Add($"REMOVER {t.name} | {string.Join("; ", e["problemas_antes"])} | ramais: {string.Join(",", dele.Select(r => r.name))}");
        if (aplicar) { foreach (var r in dele) { ramais.Remove(r); Object.DestroyImmediate(r.gameObject); } Object.DestroyImmediate(go); Physics.SyncTransforms(); }
        nRem++; continue;
      }
      var pos = new Vector3((float)e["pos"][0], (float)e["pos"][1], (float)e["pos"][2]); var eul = t.eulerAngles; var rot = Quaternion.Euler(eul.x, (float)e["rot"], eul.z);
      // caixa local das malhas (no espaço do pivô)
      var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity;
      foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh) continue; var bb = mf.sharedMesh.bounds;
        for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? bb.min.x : bb.max.x, (i & 2) == 0 ? bb.min.y : bb.max.y, (i & 4) == 0 ? bb.min.z : bb.max.z); var l = t.InverseTransformPoint(mf.transform.TransformPoint(c)); mn = Vector3.Min(mn, l); mx = Vector3.Max(mx, l); } }
      var centroL = (mn + mx) / 2; var meia = (mx - mn) / 2; meia.x -= 0.12f; meia.z -= 0.12f; centroL.y = mn.y + 0.3f + (mx.y - mn.y - 0.3f) / 2; meia.y = (mx.y - mn.y - 0.3f) / 2;
      var centroW = pos + rot * Vector3.Scale(centroL, t.lossyScale);
      var bate = Physics.OverlapBox(centroW, Vector3.Scale(meia, t.lossyScale), rot, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(t) && !Terreno(c)).Select(c => Cam(c.transform).Replace("ReeloCityBairros/", "")).Distinct().ToList();
      // chão sob o pé no lugar novo (4 cantos + centro)
      float pe = pos.y + mn.y * t.lossyScale.y; var yy = new List<float>();
      foreach (var f in new[] { new Vector2(0, 0), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) }) {
        var lp = new Vector3((mn.x + mx.x) / 2 + f.x * (meia.x - 0.1f), 0, (mn.z + mx.z) / 2 + f.y * (meia.z - 0.1f)); var w = pos + rot * lp;
        foreach (var h in Physics.RaycastAll(new Vector3(w.x, pe + 3f, w.z), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (Terreno(h.collider)) { yy.Add(h.point.y); break; } }
      string chao = yy.Count == 5 ? $"chão {yy.Min():F2}..{yy.Max():F2} pé {pe:F2}" : $"chão só em {yy.Count}/5 pontos";
      bool ok = bate.Count == 0 && yy.Count == 5 && yy.Max() - yy.Min() <= 0.35f && Mathf.Abs(yy.Average() - pe) <= 0.3f;
      log.Add($"{(ok ? acao.ToUpper() : "PULEI")} {t.name}: {t.position} rot {t.eulerAngles.y:F0} -> {pos} rot {(float)e["rot"]:F0} (Δ {e["desloc_m"]} m, giro {e["giro"]}) {chao} {(bate.Count > 0 ? "BATE: " + string.Join(",", bate.Take(4)) : "")} | {string.Join("; ", e["problemas_antes"])}");
      if (!ok) { nPul++; continue; }
      if (aplicar) { Undo.RecordObject(t, "T11"); t.SetPositionAndRotation(pos, rot); EditorUtility.SetDirty(t); Physics.SyncTransforms(); }
      nMov++;
    }
    if (aplicar) {
      System.IO.File.WriteAllText(D + "removidos_casas.json", removidos.ToString());
      EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
      int n115 = System.IO.File.ReadLines(System.IO.Path.GetFullPath(cena.path)).Count(l => l.StartsWith("--- !u!115"));
      log.Add($"SALVO={salvo} !u!115={n115}");
    }
    System.IO.File.WriteAllText(D + (aplicar ? "casas_aplicar_log.txt" : "casas_ver_log.txt"), string.Join("\n", log));
    return $"{(aplicar ? "aplicado" : "simulado")}: movidas {nMov}, removidas {nRem}, puladas {nPul}, não achadas {nFalta}";
  }
}

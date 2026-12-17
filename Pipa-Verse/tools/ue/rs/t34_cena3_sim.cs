// t34 CENA 3 (rodada 3, 13/11) — fora do Play, com a trava. Fecha o que a prova2 (fase C, 00:26) achou no G1 da Laje Nova:
// 283.488 tufos — 0 voando, 0 sem chão, 0 enterrados, e 41 tufos plantados em piso que NÃO é terra (colisores LN_R1_Q-2_6, LN_R1_Q1_6,
// LN_R1_Q-1_6, sem renderer de terra; 4 grupos na borda norte, y 12,24, z 437–438). Grama não nasce em piso: esses tufos são APAGADOS
// (lei: "tirar" = apagar). Mesma regra de chão da prova2 / t34_cena (terra = ChaoTerraGrama, "terra", "grama", LN_piso).
// Também apaga qualquer tufo que esteja voando (> 2 cm acima do chão) ou sem chão a ±60 cm (hoje 0; fica como trava).
// ARG: simular | aplicar. Abre a ReeloCity aditiva se preciso e fecha o que abriu. Backup do .bytes em t34_solo/rodada3/antes/.
// Saída t34_solo/rodada3/cena3_<ARG>.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "simular";
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string BYTES = "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/G1_Vegetacao_LajeNova.bytes";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t34_solo/rodada3/";
  static Material MatDoHit(RaycastHit h) {
    var r = h.collider.GetComponent<Renderer>(); if (!r) return null; var mats = r.sharedMaterials; if (mats.Length == 0) return null;
    var mc = h.collider as MeshCollider;
    if (mats.Length > 1 && mc && mc.sharedMesh && mc.sharedMesh.isReadable && h.triangleIndex >= 0) { var m = mc.sharedMesh; int idx = h.triangleIndex * 3;
      for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (idx >= d.indexStart && idx < d.indexStart + d.indexCount) return mats[Mathf.Min(s, mats.Length - 1)]; } }
    return mats[0];
  }
  static string Classe(RaycastHit h, out string nome) {
    var m = MatDoHit(h); nome = (m ? m.name : "-") + "@" + h.collider.name; string n = nome.ToLowerInvariant(); string sh = m && m.shader ? m.shader.name : "";
    if (n.Contains("asfalto")) return "asfalto";
    if (sh.Contains("ChaoTerraGrama") || n.Contains("terra") || n.Contains("grama") || (n.Contains("ln_piso") && !n.Contains("escuro"))) return "chao";
    return "outro";
  }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    Directory.CreateDirectory(PASTA + "antes");
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(CENA); bool abri = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Additive); abri = true; }
    var log = new StringBuilder();
    try {
      Physics.SyncTransforms();
      var raiz = Path.GetFullPath(Application.dataPath + "/..") + "/";
      var b = File.ReadAllBytes(raiz + BYTES); int n = System.BitConverter.ToInt32(b, 0);
      var ms = new MemoryStream(); var bw = new BinaryWriter(ms); bw.Write(0); int ficam = 0;
      int piso = 0, voando = 0, semChao = 0; var porPiso = new Dictionary<string, int>(); var onde = new List<string>();
      for (int i = 0; i < n; i++) { int o = 4 + i * 21; var p = new Vector3(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4), System.BitConverter.ToSingle(b, o + 8));
        RaycastHit best = default; float bd = 99; bool achou = false;
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.6f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore)) { if (h.collider.attachedRigidbody) continue; float dd = Mathf.Abs(p.y - h.point.y); if (dd < bd) { bd = dd; best = h; achou = true; } }
        bool apaga = false;
        if (!achou) { semChao++; apaga = true; }
        else { float d = p.y - best.point.y; var cl = Classe(best, out var nm);
          if (d > 0.02f) { voando++; apaga = true; }
          else if (d >= -0.10f && cl != "chao") { piso++; apaga = true; porPiso[nm] = porPiso.TryGetValue(nm, out var c) ? c + 1 : 1; if (onde.Count < 60) onde.Add($"({p.x:F1}; {p.y:F2}; {p.z:F1})"); } }
        if (apaga) continue;
        bw.Write(b, o, 21); ficam++; }
      bw.Seek(0, SeekOrigin.Begin); bw.Write(ficam); bw.Flush();
      log.AppendLine($"{ARG}: tufos {n} -> ficam {ficam}; apagados: sobre piso que não é terra {piso}, voando {voando}, sem chão {semChao}");
      log.AppendLine("   pisos: " + string.Join(", ", porPiso.OrderByDescending(k => k.Value).Select(k => k.Key + "=" + k.Value)));
      log.AppendLine("   onde: " + string.Join(" ", onde));
      int tot = piso + voando + semChao;
      if (ARG == "aplicar") {
        if (tot > 200) { log.AppendLine("NÃO APLICADO: mais de 200 tufos a apagar (esperado 41) — conferir antes"); }
        else {
          if (!File.Exists(PASTA + "antes/G1_Vegetacao_LajeNova.bytes")) File.Copy(raiz + BYTES, PASTA + "antes/G1_Vegetacao_LajeNova.bytes");
          File.WriteAllBytes(raiz + BYTES, ms.ToArray());
          AssetDatabase.ImportAsset(BYTES, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
          var vc = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)).FirstOrDefault(m => m && m.GetType().Name == "VegetacaoChao");
          if (vc) vc.GetType().GetMethod("Carregar")?.Invoke(vc, null);
          log.AppendLine($"APLICADO: .bytes regravado ({ficam} tufos), reimportado; backup em {PASTA}antes/ (a cena não muda)");
        }
      }
    } catch (System.Exception e) { log.AppendLine("EXCEÇÃO " + e); }
    finally { if (abri) EditorSceneManager.CloseScene(cena, true); }
    File.WriteAllText(PASTA + "cena3_" + ARG + ".txt", log.ToString());
    return log.ToString().Replace("\n", " | ");
  }
}

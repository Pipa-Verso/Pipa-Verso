using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 v3, SÓ LEITURA: os 12 elevadores das torres: da calçada (ponto "entrada") até a frente do elevador e de volta, com a cápsula do jogador.
public static class Script {
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  public static string Run() { var r = Elevadores(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/v3/elevadores_final.txt", r); return r.Replace(System.Environment.NewLine, " | "); }
  static string Elevadores() {
    var sb = new StringBuilder();
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetTypes().FirstOrDefault(t => t.Name == "ElevadorTorre")).FirstOrDefault(t => t != null);
    if (tipo == null) return "sem tipo";
    var go = new GameObject("t14_cc_elev"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    foreach (var o in Object.FindObjectsByType(tipo, FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var mb = (MonoBehaviour)o;
      string torre = (string)tipo.GetField("torre").GetValue(mb);
      var entrada = (Vector3)tipo.GetField("entrada").GetValue(mb);
      var ter = tipo.GetField("terreo").GetValue(mb); var tt = ter.GetType();
      var c = (Vector3)tt.GetField("centro").GetValue(ter); var fr = (Vector3)tt.GetField("frente").GetValue(ter); fr.y = 0; fr.Normalize();
      var desl = new List<Collider>();
      foreach (var fv in (System.Array)tipo.GetField("vidro").GetValue(mb)) { var tf = (Transform)fv.GetType().GetField("folha").GetValue(fv); if (tf) desl.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var nm in new[] { "portaEsq", "portaDir" }) { var tf = (Transform)tt.GetField(nm).GetValue(ter); if (tf) desl.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var x in desl) x.enabled = false;
      Physics.SyncTransforms();
      var alvo = c + fr * 1.0f; Vector3 ini = entrada;
      if (Physics.Raycast(entrada + Vector3.up * 1.5f, Vector3.down, out var hc, 4f, MASK, QueryTriggerInteraction.Ignore)) ini = hc.point + Vector3.up * 0.03f;
      go.transform.position = ini; Physics.SyncTransforms();
      float melhor = 99; int s;
      for (s = 0; s < 600; s++) { var d = alvo - go.transform.position; d.y = 0; float dist = d.magnitude; melhor = Mathf.Min(melhor, dist); if (dist < 0.35f) break; cc.Move(d.normalized * Mathf.Min(0.12f, dist) + Vector3.down * 0.35f); }
      // volta: de dentro da recepção até a calçada
      float volta = 99; for (s = 0; s < 600; s++) { var d = ini - go.transform.position; d.y = 0; float dist = d.magnitude; volta = Mathf.Min(volta, dist); if (dist < 0.35f) break; cc.Move(d.normalized * Mathf.Min(0.12f, dist) + Vector3.down * 0.35f); }
      sb.AppendLine($"{torre}: chegou={(melhor < 0.35f)} falta={melhor:F2} voltou={(volta < 0.35f)}");
      foreach (var x in desl) x.enabled = true;
    }
    Object.DestroyImmediate(go); Physics.SyncTransforms();
    return sb.ToString();
  }

}

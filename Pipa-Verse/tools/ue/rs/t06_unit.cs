using System; using System.Linq; using System.Text; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
// T06 (21/10): conferência numérica do ImpulsoRealista do jogo (cena de pré-visualização, nada na ReeloCity).
// 1) Aplicar com uma parte CINEMÁTICA: o momento entregue às partes que se movem tem de ser exatamente J e o Δv devolvido = J/M(móveis).
// 2) Teto do arremesso: distância que o centro de massa pode andar = ∫ TetoArremesso dt (carro parado) contra v²/(2a) e Searle.
public static class Script {
  static Type T(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).FirstOrDefault(t => t != null);
  public static string Run() {
    var sb = new StringBuilder(); var ir = T("PipaVerse.GTA4.ImpulsoRealista");
    var cena = EditorSceneManager.NewPreviewScene();
    try {
      var rbs = new Rigidbody[3]; float[] m = { 10f, 20f, 30f };
      for (int i = 0; i < 3; i++) { var go = new GameObject("p" + i); SceneManager.MoveGameObjectToScene(go, cena); go.transform.position = new Vector3(0, i * 0.5f, 0); rbs[i] = go.AddComponent<Rigidbody>(); rbs[i].mass = m[i]; rbs[i].useGravity = false; }
      rbs[1].isKinematic = true;
      var J = new Vector3(30f, 0, 0);
      float dv = (float)ir.GetMethod("Aplicar").Invoke(null, new object[] { rbs, J, Vector3.up, 10f, 2, 0.3f, -1f, -1f });
      var p = Vector3.zero; foreach (var b in rbs) if (!b.isKinematic) p += b.linearVelocity * b.mass;
      sb.Append($"1) Aplicar J=30 N·s, partes 10 kg + 20 kg (CINEMÁTICA) + 30 kg: momento entregue às móveis = {p.x:F3} N·s (tem de ser 30,000) · Δv devolvido = {dv:F3} m/s (J/40 kg = 0,750) · parte cinemática ficou parada: {rbs[1].linearVelocity.magnitude:F3} m/s\n");
      float a = (float)ir.GetField("DesacelArremesso").GetValue(null);
      foreach (var kmh in new[] { 20f, 30f, 50f }) {
        float v0 = kmh / 3.6f, s = 0f; for (float t = 0; t < 10f; t += 0.02f) s += (float)ir.GetMethod("TetoArremesso").Invoke(null, new object[] { v0, t, 0f }) * 0.02f;
        float searle = v0 * v0 * 1.49f / (2f * 0.7f * 9.81f), decisao = 3.3f * (v0 / (20f / 3.6f)) * (v0 / (20f / 3.6f));
        sb.Append($"2) {kmh} km/h: o teto deixa o centro de massa andar no máximo {s:F2} m depois do choque (v²/2a = {v0 * v0 / (2f * a):F2} m, a = {a} m/s²) · Searle μ0,7 até {searle:F2} m · teto da decisão {decisao:F2} m\n");
      }
    } finally { EditorSceneManager.ClosePreviewScene(cena); }
    var txt = sb.ToString();
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T06_npcs_lancados/unit_impulso.txt", txt);
    return txt;
  }
}

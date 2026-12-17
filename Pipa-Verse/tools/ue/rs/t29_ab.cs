using UnityEngine; using System.Linq; using System.Reflection; using PipaVerse; using PipaVerse.GTA4;
public static class Script { public static string Run() {
  var j = Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).FirstOrDefault(c => c.gameObject.layer == Tri.CamadaJogador);
  if (j == null) return "sem jogador";
  var cam = Camera.main.transform.position;
  var m = Object.FindObjectsByType<Motorista>(FindObjectsSortMode.None).Where(x => x.GetComponent<BoxCollider>() && x.name.Contains("Sedan")).OrderBy(x => (x.pos - cam).sqrMagnitude).FirstOrDefault();
  if (m == null) return "sem carro";
  var bc = m.GetComponent<BoxCollider>(); var t = m.transform; var meia = bc.size * 0.5f;
  var toca = typeof(Motorista).GetMethod("TocaGente", BindingFlags.Instance | BindingFlags.NonPublic);
  var ec = new Vector3[40]; var er = new float[40];
  string s = m.name + " largura/2=" + meia.x.ToString("0.00") + "\n";
  var guardaPos = j.transform.position; var guardaRot = j.transform.rotation;
  foreach (float off in new[] { 0.30f, 0.25f, 0.20f, 0.15f, 0.10f, 0.05f, 0.0f, -0.05f, -0.10f }) {
    // pessoa na frente do para-choque (0,2 m), com o centro a meia.x + off do eixo do carro (off = folga do CENTRO até a lateral)
    var l = new Vector3(meia.x + off, 0f, meia.z + 0.2f + 0.32f);
    var p = t.TransformPoint(new Vector3(l.x, 0f, bc.center.z + l.z)); p.y = t.position.y;
    j.enabled = false; j.transform.SetPositionAndRotation(p, Quaternion.LookRotation(m.frenteV)); j.enabled = true;
    Physics.SyncTransforms();
    var passo = m.frenteV.normalized * 0.6f;
    var args = new object[] { passo, null, null };
    bool novo = (bool)toca.Invoke(m, args);
    // corpo real: menor folga lateral de uma esfera do corpo até a lateral do carro
    int ne = ContatoCorpo.Esferas(j.gameObject, ec, er); float lat = 9f;
    for (int i = 0; i < ne; i++) { var q = t.InverseTransformPoint(ec[i]) - bc.center; lat = Mathf.Min(lat, Mathf.Abs(q.x) - meia.x - er[i]); }
    bool velho = off < 0.32f;   // cápsula de 0,32 m: entra na faixa do carro se o centro está a menos de 0,32 m da lateral
    s += "centro a " + off.ToString("+0.00;-0.00") + " m da lateral | corpo real a " + lat.ToString("+0.00;-0.00") + " m | cápsula antiga tocava=" + velho + " | agora toca=" + novo + "\n";
  }
  j.enabled = false; j.transform.SetPositionAndRotation(guardaPos, guardaRot); j.enabled = true;
  return s; } }

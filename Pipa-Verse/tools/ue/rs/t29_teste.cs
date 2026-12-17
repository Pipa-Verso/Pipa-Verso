using UnityEngine; using System.Linq; using PipaVerse; using PipaVerse.GTA4;
public static class Script {
  static CharacterController Jog() => Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).FirstOrDefault(c => c.gameObject.layer == Tri.CamadaJogador);
  public static string Run() {
    string arg = "@ARG@"; var j = Jog(); if (j == null) return "sem jogador";
    var corpo = CorpoAtivo.De(j.gameObject, false);
    string est = corpo != null ? corpo.Estado.ToString() + " apoio=" + (Time.time - corpo.UltimoApoio).ToString("0.0") + "s atrás" : "sem corpo";
    if (arg.StartsWith("parar")) { PipaVerse.Jogo.DirTeste = null; return "parado"; }
    if (arg.StartsWith("ler")) {
      var R = typeof(RegistroAtropelamento);
      string s = "t=" + Time.time.ToString("0.0") + " jog=" + j.transform.position.ToString("0.00") + " estado=" + est + " | atrop: pessoa=" + (RegistroAtropelamento.Pessoa ? RegistroAtropelamento.Pessoa.name : "-") + " carro=" + (RegistroAtropelamento.Carro ? RegistroAtropelamento.Carro.name : "-") + " v=" + RegistroAtropelamento.VelocidadeCarro.ToString("0.0") + " folga=" + RegistroAtropelamento.FolgaNoPasso.ToString("0.000") + " tContato=" + RegistroAtropelamento.PassoContato.ToString("0.0") + " tApoio=" + RegistroAtropelamento.TempoApoio.ToString("0.0") + " ttc=" + RegistroAtropelamento.TtcApoio.ToString("0.00");
      // folga lateral real de cada carro a menos de 8 m
      foreach (var m in Object.FindObjectsByType<Motorista>(FindObjectsSortMode.None)) {
        var bc = m.GetComponent<BoxCollider>(); if (bc == null) continue;
        var l = m.transform.InverseTransformPoint(j.transform.position); var meia = bc.size * 0.5f; var c = bc.center;
        float dx = Mathf.Abs(l.x - c.x) - meia.x - j.radius, dz = Mathf.Abs(l.z - c.z) - meia.z - j.radius;
        if (Mathf.Abs(l.x) < 8f && Mathf.Abs(l.z) < 8f) s += "\n  " + m.name + " v=" + m.v.ToString("0.0") + " lateral_livre=" + dx.ToString("0.00") + " frente_livre=" + dz.ToString("0.00");
      }
      return s;
    }
    // por GAP: coloca o jogador ao lado da trajetória de um carro em movimento, GAP m livre entre a lataria e a cápsula
    float gap = float.Parse(arg.Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture);
    var cam = Camera.main.transform.position;
    var alvo = Object.FindObjectsByType<Motorista>(FindObjectsSortMode.None).Where(m => m.v > 6f && m.GetComponent<BoxCollider>() && (arg.Contains("grande") ? (m.name.Contains("Onibus") || m.name.Contains("Caminhao")) : true)).OrderBy(m => (m.pos - cam).sqrMagnitude).FirstOrDefault();
    if (alvo == null) return "sem carro andando";
    var b = alvo.GetComponent<BoxCollider>();
    var p = alvo.pos + alvo.frenteV.normalized * (arg.Contains("longe") ? 25f : alvo.v * 2.5f) + alvo.direitaV.normalized * (b.size.x * 0.5f + j.radius + gap);
    if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
    j.enabled = false; j.transform.position = p; j.transform.rotation = Quaternion.LookRotation(alvo.frenteV); j.enabled = true;
    if (arg.StartsWith("anda")) PipaVerse.Jogo.DirTeste = -alvo.frenteV.normalized; else PipaVerse.Jogo.DirTeste = null;
    return "pus o jogador ao lado de " + alvo.name + " v=" + alvo.v.ToString("0.0") + " gap=" + gap + " em " + p.ToString("0.00") + " estado=" + est;
  } }

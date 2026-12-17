// 16/10/2026: ganchos do teste da vida do jogador (Play) — vida.sh <comando>
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var tj = typeof(PipaVerse.Jogo);
  var est = (PipaVerse.Demo.EstadoDemo)tj.GetField("estado", F).GetValue(j);
  var h = (PipaVerse.Historia.MotorHistoria)tj.GetField("historia", F).GetValue(j);
  var jog = (PipaVerse.Jogador)tj.GetField("jogador", F).GetValue(j);
  string cmd = "@ARG@"; string arg = cmd.Contains(":") ? cmd.Substring(cmd.IndexOf(':') + 1) : "";
  string E() => $"vida={j.Vida:0} morrendo={j.Morrendo} pos={jog.transform.position} missao={est.campanha.missao} passo={est.campanha.passo} inicio={est.campanha.inicioMissao} temMissao={h.TemMissao}";
  if (cmd.StartsWith("dano:")) { j.Machucar(float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture), "teste"); return E(); }
  if (cmd.StartsWith("ir:")) { var a = arg.Split(';'); jog.Teleportar(new Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]))); return E(); }
  switch (cmd)
  {
    case "estado": return E();
    case "golpe": j.LevouGolpe(); return E();
    case "apanhar": jog.GetComponent<PipaVerse.Golpes>().Apanhar(jog.transform.position + jog.transform.forward); return E();
    case "missao":
      h.CarregarDeTexto("{\"id\":\"teste_vida\",\"ordem\":1,\"titulo\":\"Teste\",\"missoes\":[{\"id\":\"tv1\",\"titulo\":\"Teste da vida\",\"passos\":[{\"tipo\":\"objetivo\",\"texto\":\"Teste: vá ao ponto\"},{\"tipo\":\"ir\",\"ponto\":[0,0,0],\"raio\":2}]}]}");
      h.Continuar(); return E();
    case "montar":
      var bk = GameObject.Find("BMX_Vermelha_oficina") ?? GameObject.Find("BMX_Lilas_campinho");
      jog.Teleportar(bk.transform.position - bk.transform.right * 0.6f);
      var pd = jog.GetComponent<PipaVerse.Pedalar>(); bool m = pd.AlternarMontar(true);
      var rig = tj.GetField("rig", F).GetValue(j); var dd = bk.transform.forward; rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(dd.x, -dd.z));
      return "montou=" + m + " " + E();
    case "pipa":
      jog.GetComponent<PipaVerse.Pedalar>().Desmontar();
      var pp = (PipaVerse.Pipa)tj.GetField("pipa", F).GetValue(j); pp.Lancar(jog.PosicaoMao()); tj.GetField("empinando", F).SetValue(j, true);
      return "pipa no ar " + E();
    case "queda":
      var c = PipaVerse.GTA4.CorpoAtivo.De(jog.gameObject, true); bool ok = c.Montar() && c.CairDaBicicleta(jog.transform.forward * 8f); return "queda=" + ok + " " + E();
  }
  return "?";
} }

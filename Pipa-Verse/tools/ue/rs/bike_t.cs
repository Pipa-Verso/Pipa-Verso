// 16/10/2026: ganchos do teste da bicicletaria e da bike do jogador (Play) — bike.sh <comando>
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var tj = typeof(PipaVerse.Jogo);
  var est = (PipaVerse.Demo.EstadoDemo)tj.GetField("estado", F).GetValue(j);
  var inv = (PipaVerse.Demo.Inventario)tj.GetField("inventario", F).GetValue(j);
  var bike = (PipaVerse.Bicicleta)tj.GetField("minhaBike", F).GetValue(j);
  var ti = typeof(PipaVerse.Demo.Inventario);
  string cmd = "@ARG@"; string arg = cmd.Contains(":") ? cmd.Substring(cmd.IndexOf(':') + 1) : "";
  if (cmd.StartsWith("sel:"))
  {
    var itens = (System.Collections.IList)ti.GetMethod("Itens", F).Invoke(inv, null);
    foreach (PipaVerse.Demo.Catalogo.Item it in itens)
      if (it.id.StartsWith(arg)) { ti.GetMethod("Selecionar", F).Invoke(inv, new object[] { it }); return "sel " + it.id + " | " + Texto(inv, "estadoSel") + " | botão: " + Texto(inv, "acaoTexto") + " / " + Texto(inv, "acao2Texto"); }
    return "não achou " + arg;
  }
  switch (cmd)
  {
    case "onde":
      if (bike == null) return "SEM BIKE DO JOGADOR";
      var sala = GameObject.Find("Interiores")?.transform.Find("Interior_casa");
      var gps = tj.GetField("gps", F).GetValue(j); var pois = (System.Collections.IList)gps.GetType().GetField("pois", F).GetValue(gps);
      string mk = ""; foreach (var p in pois) { var id = (string)p.GetType().GetField("id").GetValue(p); if (id.StartsWith("minha")) mk += id + "@" + (Vector3)p.GetType().GetField("pos").GetValue(p) + " "; }
      return $"{bike.name} pos={bike.transform.position} local_casa={(sala ? sala.InverseTransformPoint(bike.transform.position).ToString() : "-")} onde={est.bike.onde} montada={bike.Montada} marcadores: {mk} coins={est.reeloCoins} rubis={est.reeloRubis}";
    case "abrir":
      inv.Abrir("bicicletaria"); return "aberto: " + Texto(inv, "titulo") + " | " + Texto(inv, "mensagem") + " | cartões=" + ((System.Collections.IList)ti.GetMethod("Itens", F).Invoke(inv, null)).Count;
    case "clicar": ti.GetMethod("Acao", F).Invoke(inv, null); return "msg: " + Texto(inv, "mensagem") + " | " + Texto(inv, "estadoSel") + " | coins=" + est.reeloCoins + " rubis=" + est.reeloRubis;
    case "clicar2": ti.GetMethod("Acao2", F).Invoke(inv, null); return "msg: " + Texto(inv, "mensagem") + " | botão: " + Texto(inv, "acaoTexto");
    case "fechar": inv.Fechar(); return "fechado";
    case "estado": return $"colecao={string.Join(",", est.bike.colecao)} vagas={string.Join(",", est.bike.equipadas)} quadro={est.bike.corQuadro} pneu={est.bike.corPneu} onde={est.bike.onde}";
    case "cor":
      if (bike == null) return "sem bike"; var bl = new MaterialPropertyBlock(); string s = "";
      foreach (var r in bike.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { if (ms[i] == null || (ms[i].name != "BMX_Blue" && ms[i].name != "BMX_Tire")) continue; r.GetPropertyBlock(bl, i); s += r.name + "/" + ms[i].name + "=" + bl.GetColor("_BaseColor") + (bl.GetTexture("_BaseMap") ? "+tex" : "") + "; "; } }
      return s;
    case "largar":
      bike.Estacionar(new Vector3(-20f, 0.2f, 30f), 0f); est.bike.onde = "rua"; return "largada em " + bike.transform.position;
    case "retirar": var a = new object[] { null }; bool ok = (bool)tj.GetMethod("RetirarBike").Invoke(j, a); return ok + " " + a[0] + " pos=" + bike.transform.position + " onde=" + est.bike.onde;
    case "olhar":
      var rig = tj.GetField("rig", F).GetValue(j); var jog = (Component)tj.GetField("jogador", F).GetValue(j);
      jog.GetType().GetMethod("Teleportar").Invoke(jog, new object[] { bike.transform.position + new Vector3(2.2f, 0.1f, 1.2f) });
      var dd = bike.transform.position - (bike.transform.position + new Vector3(2.2f, 0f, 1.2f));
      rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(dd.x, -dd.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.15f); rig.GetType().GetField("distancia").SetValue(rig, 3.2f);
      return "jogador perto da bike";
  }
  return "?";
}
  static string Texto(object o, string campo) { var f = o.GetType().GetField(campo, BindingFlags.Instance | BindingFlags.NonPublic); var t = f?.GetValue(o) as UnityEngine.UI.Text; return t != null ? t.text : "-"; }
}

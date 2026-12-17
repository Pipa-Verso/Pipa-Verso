// 12/11/2026 (t31): preparo do teste das manobras BMX no Play (estado só em memória; o save é copiado/devolvido fora).
// ARG: "bike x;z;yawGraus" — põe a BMX livre mais perto estacionada no chão real em (x,z) virada para yaw e o jogador ao lado
//      "equip id,id,id,id" — vagas J I K L da bike (coleção ganha os ids) · "estado" — mostra montado, v, manobra, vagas, posição
//      "chao x;z;dx;dz;n" — altura do chão real em n pontos a partir de (x,z) a cada (dx,dz) (rua livre e plana?)
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var ped = j.GetComponent<PipaVerse.Pedalar>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var est = jogo != null ? G(jogo, "estado") as PipaVerse.Demo.EstadoDemo : null;
    if (ARG.StartsWith("bike ")) {
      var a = ARG.Substring(5).Split(';'); float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci), yg = float.Parse(a[2], ci);
      if (ped.Ativo) ped.Desmontar();
      var bike = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(b => !b.Montada).OrderBy(b => (b.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (bike == null) return "sem BMX";
      float y = PipaVerse.Bicicleta.ChaoY(new Vector3(x, 50f, z), out float yc) ? yc : 0f;
      float yaw = yg * Mathf.Deg2Rad; bike.Estacionar(new Vector3(x, y + 0.05f, z), yaw);
      var fr = PipaVerse.Tri.Frente(yaw); var dir = PipaVerse.Tri.Rot(yaw) * Vector3.right;
      j.Teleportar(bike.transform.position - dir * 0.6f + Vector3.up * 0.05f); j.facing = yaw;
      return $"bike {bike.name} em {bike.transform.position:F2} yaw {yg}; jogador {j.transform.position:F2}";
    }
    if (ARG.StartsWith("equip ")) {
      if (est == null) return "sem estado";
      var ids = ARG.Substring(6).Split(','); est.bike.colecao ??= new System.Collections.Generic.List<string>();
      for (int i = 0; i < 4; i++) { string id = i < ids.Length ? ids[i] : ""; while (est.bike.equipadas.Count <= i) est.bike.equipadas.Add(""); est.bike.equipadas[i] = id; if (id != "" && !est.bike.colecao.Contains(id)) est.bike.colecao.Add(id); }
      return "vagas " + string.Join(",", est.bike.equipadas);
    }
    if (ARG.StartsWith("chao ")) {
      var a = ARG.Substring(5).Split(';'); float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci), dx = float.Parse(a[2], ci), dz = float.Parse(a[3], ci); int n = int.Parse(a[4]);
      var sb = new System.Text.StringBuilder();
      for (int i = 0; i < n; i++) { var p = new Vector3(x + dx * i, 60f, z + dz * i); sb.Append(PipaVerse.Bicicleta.ChaoY(p, out float yy) ? yy.ToString("F2", ci) : "x").Append(' '); }
      return sb.ToString();
    }
    return $"montado={ped.Ativo} anim={ped.Animando} v={(float)G(ped, "v"):F2} yaw={(float)G(ped, "yaw") * Mathf.Rad2Deg:F1} man={ped.ManobraAtual} motivo={ped.MotivoManobra} pos={j.transform.position:F2} vagas={(est != null ? string.Join(",", est.bike.equipadas) : "?")} timeScale={Time.timeScale}";
  }
}

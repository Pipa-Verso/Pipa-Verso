// 25/11/2026 (P04 final5): sonda do sentado — por que a elevação não move a pelve (Mãe 2 +100 cm sem subir). Moço com o cachorro (Praça do Vento) = parte do nome.
// Lista TODO PesNoChaoNpc ligado ao personagem (no objeto, nos filhos, no avatar visível) com os campos que decidem a altura.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text;
public static class Script { const string ARG = "Moço com o cachorro (Praça do Vento)";
  static string F(object o, string n) { if (o == null) return "-"; var t = o.GetType(); const BindingFlags B = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    var f = t.GetField(n, B); if (f != null) { var v = f.GetValue(o); return v is Transform tr ? (tr ? tr.name + "@y" + tr.position.y.ToString("F3") : "null") : v is float x ? x.ToString("F3") : (v?.ToString() ?? "null"); }
    var p = t.GetProperty(n, B); if (p != null) { var v = p.GetValue(o); return v is float x ? x.ToString("F3") : (v?.ToString() ?? "null"); } return "?"; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var sb = new StringBuilder();
    foreach (var pers in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x != null && x.name.Contains(ARG)).Take(3)) {
      sb.Append($"[{pers.name}] anim={pers.Animacao} raiz_y={pers.transform.position.y:F3}; ");
      var mor = pers.GetComponentInParent<PipaVerse.Morador>(); if (mor == null) mor = pers.GetComponent<PipaVerse.Morador>();
      sb.Append($"Morador={(mor ? mor.name : "-")} seatPhase={F(mor, "seatPhase")} seatOffset={F(mor, "seatOffset")} elevSuave={F(mor, "elevSuave")} subida={F(mor, "subidaConferida")} pesMor={F(mor, "pes")}; ");
      var av = pers.GetComponentInParent<PipaVerse.Avatares.AvatarJogador>(); if (av == null) av = pers.GetComponent<PipaVerse.Avatares.AvatarJogador>();
      var lista = pers.transform.root.GetComponentsInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true).ToList();
      if (av != null && av.Raiz != null) lista.AddRange(av.Raiz.GetComponentsInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true));
      if (mor != null) lista.AddRange(mor.GetComponents<PipaVerse.Avatares.PesNoChaoNpc>());
      foreach (var pes in lista.Distinct())
        sb.Append($"PES@{pes.gameObject.name} en={pes.enabled} ativo={pes.isActiveAndEnabled} anim={F(pes, "anim")} quadril={F(pes, "quadril")} motor={F(pes, "quadrilMotor")} elev={F(pes, "elevacao")} elevAplic={F(pes, "ElevacaoAplicada")} susp={F(pes, "suspenso")} malha={F(pes, "alturaPelaMalha")} primeiro={F(pes, "primeiro")} usadoEm={F(pes, "usadoEm")} ajuste={F(pes, "ajuste")} deixado={F(pes, "quadrilDeixado")}; ");
      sb.Append(" || ");
    }
    var s = sb.ToString(); System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/sonda_final5.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n");
    return s.Length > 1500 ? s.Substring(0, 1500) : s;
  }
}

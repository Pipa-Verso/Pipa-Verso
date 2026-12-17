// 25/11/2026 (P04_V4): SENTADOS POR COMANDO na praça (não esperar a rotina). Manda os moradores 11, 01 e o Malandro e mais um morador por TIPO
// de banco livre no raio de 60 m do jogador sentarem (mesmo caminho do t29_banco5.Mandar: lugar na AgendaNpc, atividade Sentar, fase Indo,
// IrPara a chegada; o fim da atividade vai para daqui a 5 min). Devolve "nome1|nome2|..." (para as fotos) e grava medidas/sentar.txt.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script_p04_sentar {
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static System.Type tAg = typeof(PipaVerse.AgendaNpc);
  static FieldInfo fFase = tAg.GetField("fase", BF), fAtv = tAg.GetField("atv", BF), fTFim = tAg.GetField("tFim", BF), fTFase = tAg.GetField("tFase", BF), fLugar = tAg.GetField("lugar", BF);
  static string Tipo(string nome) { var t = nome.TrimEnd('0','1','2','3','4','5','6','7','8','9'); return t.TrimEnd('_'); }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var lc = PipaVerse.LugaresCidade.Instancia; if (lc == null || !lc.Pronto) return "LugaresCidade não pronto";
    var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
    var livres = lc.lugares.Where(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco && l.ocupado == 0 && (l.pos - pj).sqrMagnitude < 60f * 60f)
                           .OrderBy(l => (l.pos - pj).sqrMagnitude).ToList();
    var sb = new System.Text.StringBuilder($"{System.DateTime.Now:HH:mm:ss} SENTAR por comando: {livres.Count} lugares livres a 60 m; tipos {string.Join(",", livres.Select(l => Tipo(l.nome)).Distinct())}\n");
    var ags = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList();
    var escolhidos = new List<PipaVerse.AgendaNpc>();
    foreach (var nome in new[] { "Morador da cidade 11", "Morador da cidade 01", "Malandro da praça" }) {
      var ag = ags.FirstOrDefault(a => a.name.Replace("(Clone)", "").Trim() == nome);
      if (ag == null) { sb.AppendLine($"  {nome}: NÃO ACHADO"); continue; }
      if (!ag.gameObject.activeSelf) ag.gameObject.SetActive(true); ag.enabled = true;
      var oc = ag.GetComponent<PipaVerse.GTA4.OcupanteCenario>(); if (oc != null) { try { oc.Encerrar(true); } catch { } Object.Destroy(oc); }
      escolhidos.Add(ag);
    }
    // mais um morador ativo (o mais perto, fora dos escolhidos) por tipo de banco que ainda não tem ninguém
    var tiposSemNinguem = livres.Select(l => Tipo(l.nome)).Distinct().ToList();
    var outros = ags.Where(a => a.isActiveAndEnabled && !escolhidos.Contains(a) && a.GetComponent<PipaVerse.GTA4.OcupanteCenario>() == null)
                    .OrderBy(a => (a.transform.position - pj).sqrMagnitude).ToList();
    int extra = Mathf.Max(0, tiposSemNinguem.Count - escolhidos.Count);
    escolhidos.AddRange(outros.Take(extra));
    var nomes = new List<string>(); var usados = new HashSet<string>();
    int i = 0;
    foreach (var ag in escolhidos) {
      // um lugar de tipo ainda não usado, se houver; senão o mais perto livre
      var l = livres.FirstOrDefault(x => x.ocupado == 0 && !usados.Contains(Tipo(x.nome))) ?? livres.FirstOrDefault(x => x.ocupado == 0);
      if (l == null) { sb.AppendLine($"  {ag.name}: sem lugar livre"); continue; }
      usados.Add(Tipo(l.nome));
      var nav = ag.GetComponent<PipaVerse.NavegacaoNpc>(); var m = ag.GetComponent<PipaVerse.Morador>();
      if (nav == null || m == null) { sb.AppendLine($"  {ag.name}: sem NavegacaoNpc/Morador"); continue; }
      var perto = l.chegada + l.olhar * 2.5f + Vector3.Cross(Vector3.up, l.olhar) * ((i++ % 2 == 0) ? -1f : 1f);
      if (UnityEngine.AI.NavMesh.SamplePosition(perto, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas)) perto = h.position;
      nav.Suspender(true); m.Reposicionar(perto, PipaVerse.Tri.YawDe(-l.olhar)); nav.Suspender(false);
      var fl = (PipaVerse.LugaresCidade.Lugar)fLugar.GetValue(ag); if (fl != null) fl.ocupado = Mathf.Max(0, fl.ocupado - 1);
      fLugar.SetValue(ag, l); l.ocupado++;
      fAtv.SetValue(ag, System.Enum.Parse(fAtv.FieldType, "Sentar")); fFase.SetValue(ag, System.Enum.Parse(fFase.FieldType, "Indo")); fTFase.SetValue(ag, 0f);
      if (fTFim != null && fTFim.FieldType == typeof(float)) fTFim.SetValue(ag, Time.time + 300f);
      nav.IrPara(l.chegada);
      nomes.Add(ag.name.Replace("(Clone)", "").Trim());
      sb.AppendLine($"  {ag.name} -> {l.nome} ({Tipo(l.nome)}) assento {l.pos:F3} altura {l.alturaAssento:F3} encosto {(float.IsNaN(l.encosto) ? "sem" : (l.encosto * 100f).ToString("0.0") + " cm")} chegada {l.chegada:F2}");
    }
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/sentar.txt", sb.ToString());
    return string.Join("|", nomes);
  }
}

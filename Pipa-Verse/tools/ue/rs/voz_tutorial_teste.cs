// 15/10/2026: confere as falas gravadas do Digo no tutorial — cada fala acha o áudio dela e avançar (E) troca o áudio na hora.
using System.Reflection; using System.Collections.Generic; using UnityEngine; using PipaVerse.Demo;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var sb = new System.Text.StringBuilder();
  var m = Object.FindFirstObjectByType<Missao>(); var dlg = Object.FindFirstObjectByType<Dialogo>();
  if (m == null || m.digoP == null || dlg == null) return "sem missão/Digo/diálogo";
  var voz = VozDigo.Em(m.digoP.gameObject);
  var fonte = m.digoP.GetComponentInChildren<AudioSource>();
  // 1) todos os 24 áudios carregam
  int ok = 0; var falta = new List<string>();
  foreach (var id in new[] { "m1_1","m1_2","m1_3","m2_1","m2_2","m2_3","m3_1","m3_2","m3_3","m4_1","m4_2","m4_3","m5_1","m5_2","tut_1","tut_2","tut_3","tut_4","morador_1","fim_1","fim_2","fim_3","aviso_vem","aviso_praca" })
    if (Resources.Load<AudioClip>("VozDigo/falas/" + id) != null) ok++; else falta.Add(id);
  sb.Append($"audios={ok}/24 {string.Join(",", falta)} | ");
  // 2) cada fala do Digo no Missao.cs acha um código
  var src = System.IO.File.ReadAllText("Assets/PipaVerse/Scripts/Demo/Missao.cs");
  var semAudio = new List<string>(); int comAudio = 0;
  foreach (System.Text.RegularExpressions.Match x in System.Text.RegularExpressions.Regex.Matches(src, "Dialogo\\.F\\(\"Digo\", \\$?\"([^\"]+)\"\\)")) {
    var t = x.Groups[1].Value.Replace("{VozDigo.TextoSaudacao[qual]} ", "E aí, cagonete! ");
    if (VozDigo.IdDaFala(t) != null) comAudio++; else semAudio.Add(t.Substring(0, Mathf.Min(30, t.Length)));
  }
  sb.Append($"falas com audio={comAudio} sem audio={semAudio.Count} [{string.Join(" / ", semAudio)}] | ");
  // 3) diálogo: abre, avança com E (2 toques: 1º completa o texto, 2º passa) e confere a troca no mesmo quadro
  var avancar = typeof(Dialogo).GetMethod("Avancar", BindingFlags.NonPublic | BindingFlags.Instance);
  dlg.Falar(null,
    Dialogo.F("Digo", "Chegou antes de mim, hein! Curtiu a estátua? Um dia vai ter uma tua aqui também."),
    Dialogo.F("Digo", "Agora é o seguinte: tem uma pipa presa lá no alto do Centro, em cima do prédio mais alto."),
    Dialogo.F("Digo", "Fala sem gravação nenhuma para testar."));
  string a = fonte.clip != null ? fonte.clip.name : "-"; bool ta = fonte.isPlaying;
  avancar.Invoke(dlg, null); string b1 = fonte.clip != null ? fonte.clip.name : "-";
  avancar.Invoke(dlg, null); string b = fonte.clip != null ? fonte.clip.name : "-"; bool tb = fonte.isPlaying;
  avancar.Invoke(dlg, null); avancar.Invoke(dlg, null); bool tc = fonte.isPlaying;
  avancar.Invoke(dlg, null); avancar.Invoke(dlg, null); bool td = fonte.isPlaying; bool aberto = dlg.Ativo;
  sb.Append($"abriu={a}({ta}) 1ºE(completa texto)={b1} 2ºE={b}({tb}) fala sem gravação tocando={tc} fechou tocando={td} diálogo aberto={aberto}");
  return sb.ToString(); } }

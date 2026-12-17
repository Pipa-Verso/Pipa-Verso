using UnityEngine; using System.Linq; using System.Text;
// Em Play (15/10): cada morador com ficha fala uma fala de conversa; confere se tocou o áudio certo, o tom e a voz dos gemidos
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var vs = Object.FindObjectsByType<PipaVerse.VidaNpc>(FindObjectsSortMode.None).Where(v => v.ficha != null).ToArray();
    int com = 0, sem = 0; var semNomes = new System.Collections.Generic.List<string>();
    foreach (var v in vs) {
        var l = v.ficha.falas.conversa; if (l == null || l.Length == 0) l = v.ficha.falas.cumprimento;
        if (l == null || l.Length == 0) continue;
        float d = PipaVerse.Audio.VozNpc.Tocar(v.ficha.slug, l[0], v.transform);
        if (d > 0f) com++; else { sem++; semNomes.Add(v.ficha.apelido); }
    }
    sb.AppendLine($"moradores {vs.Length}: com áudio {com}, sem {sem} {string.Join(", ", semNomes.Take(10))}");
    foreach (var nome in new[] { "Seu Carlos", "Dona Lúcia", "Bia", "Pedrinho", "Rosângela" }) {
        var v = vs.FirstOrDefault(x => x.ficha.apelido == nome); if (v == null) { sb.AppendLine(nome + ": não está na cena"); continue; }
        var s = v.transform.Find("VozNpc")?.GetComponent<AudioSource>();
        sb.AppendLine($"{nome}: {(s ? s.clip.name + " tocando=" + s.isPlaying + " tom " + s.pitch.ToString("F2") + " " + s.clip.length.ToString("F1") + " s" : "sem fonte")} | tipo {PipaVerse.Audio.VozNpc.Tipo(v.ficha.slug)} feminina {PipaVerse.Audio.VozNpc.Feminina(v.ficha.slug)}");
    }
    // a fala pelo caminho normal (balão + voz)
    var c = vs.FirstOrDefault(x => x.ficha.apelido == "Seu Carlos") ?? vs.FirstOrDefault();
    if (c != null) sb.AppendLine($"Falar() de {c.ficha.apelido}: {c.Falar(c.ficha.falas.cumprimento[0], true)}");
    return sb.ToString();
} }

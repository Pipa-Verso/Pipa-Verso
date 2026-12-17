using UnityEngine; using System.Linq;
// Em Play (13/10): dispara golpe no ar + acerto com gemido no jogador + susto num morador e lista o que entrou nas fontes soltas
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var s = GameObject.Find("SonsCidade");
    if (j == null || s == null) return "sem jogador/SonsCidade";
    for (int i = 0; i < 4; i++) PipaVerse.Audio.SonsCidade.GolpeNoAr(j.Posicao, false, 0.2f);
    PipaVerse.Audio.SonsCidade.Acerto(j.Posicao, false, j.gameObject);
    var v = Object.FindObjectsByType<PipaVerse.VidaNpc>(FindObjectsSortMode.None).FirstOrDefault(x => x.ficha != null && x.ficha.apelido.Contains("Dona"))
         ?? Object.FindFirstObjectByType<PipaVerse.VidaNpc>();
    if (v != null) PipaVerse.Audio.SonsCidade.Acerto(v.transform.position, true, v.gameObject);
    return string.Join("\n", s.GetComponentsInChildren<AudioSource>().Where(a => a.name.StartsWith("solto") && a.clip).Select(a => a.clip.name)) + "\nmorador: " + (v ? v.ficha?.apelido : "-");
} }

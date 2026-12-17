// 09/10: o que o Digo está falando agora (clipe tocando + texto da caixa). Arquivo voz_avancar.txt com "1" = avança o diálogo antes de ler.
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var d = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    var pedido = System.IO.Path.GetFullPath("../tools/ue/rs/voz_avancar.txt");
    if (d != null && System.IO.File.Exists(pedido)) { System.IO.File.Delete(pedido); d.GetType().GetMethod("Avancar", F).Invoke(d, null); d.GetType().GetMethod("Avancar", F).Invoke(d, null); }
    var v = Object.FindFirstObjectByType<PipaVerse.Demo.VozDigo>();
    string audio = "sem VozDigo";
    if (v != null) { var s = (AudioSource)v.GetType().GetField("fonte", F).GetValue(v); var p = (AudioClip)v.GetType().GetField("pendente", F).GetValue(v);
        audio = $"{(s.clip != null ? s.clip.name : "-")} tocando={s.isPlaying} t={s.time:F1}/{(s.clip != null ? s.clip.length : 0):F1} pendente={(p != null ? p.name : "-")}"; }
    string texto = d == null ? "sem Dialogo" : $"ativo={d.Ativo} \"{d.GetType().GetField("textoCompleto", F).GetValue(d)}\"";
    return $"t={Time.time:F1} | voz: {audio} | caixa: {texto} | ouvinte={(Object.FindAnyObjectByType<AudioListener>() != null)}";
} }

using UnityEngine; using System.Reflection;
// Repete a chegada de bike: apaga a anterior, volta a missão a EsperaDigoArena, pula a fala aberta.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var tm = typeof(PipaVerse.Demo.Missao);
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F);
    for (int i = 0; i < 12 && m.dialogo.Ativo; i++) av.Invoke(m.dialogo, null);
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.DigoNaBike>(FindObjectsSortMode.None)) Object.Destroy(d.gameObject);
    var b = GameObject.Find("BMX_do_Digo"); if (b) Object.Destroy(b);
    tm.GetField("digoNaBike", F).SetValue(m, null);
    m.digoP.gameObject.SetActive(false);
    var e = GameObject.Find("Estatua_Digo"); var f = e.transform.forward; f.y = 0;
    m.jogador.Teleportar(m.pontoEstatua + f.normalized * 3f + Vector3.up * 0.3f);
    m.fase = PipaVerse.Demo.Missao.Fase.EsperaDigoArena; tm.GetField("t", F).SetValue(m, 3.5f);
    var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j); rig.GetType().GetField("distancia").SetValue(rig, 2.2f);
    return "repetindo";
} }

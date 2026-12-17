using UnityEngine; using System.Linq; using System.Text; using System.Collections;
// Em Play (13/10): perto dos carros (motores), andando (passos), soco (golpe no ar). Saída: tools/ue/sons_teste.txt
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var s = GameObject.Find("SonsCidade");
    var sb = new StringBuilder(); string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/sons_teste.txt";
    var vistos = new System.Collections.Generic.HashSet<string>();
    IEnumerator Ouvir(float t) { for (float k = 0; k < t; k += Time.deltaTime) { foreach (var a in s.GetComponentsInChildren<AudioSource>()) if (a.isPlaying && a.clip && a.name.StartsWith("solto")) vistos.Add(a.clip.name); yield return null; } }
    IEnumerator Rot() {
        var m = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None).Where(x => x.v > 3f).OrderBy(x => x.transform.position.sqrMagnitude).FirstOrDefault();
        if (m != null) { j.Teleportar(m.transform.position + m.direitaV * 7f + Vector3.up * 0.5f); }
        yield return new WaitForSeconds(2f);
        sb.AppendLine("motores: " + string.Join(" | ", s.GetComponentsInChildren<AudioSource>().Where(a => a.isPlaying && a.clip && a.clip.name.StartsWith("Vehicle")).Select(a => $"{a.clip.name} tom {a.pitch:F2} a {Vector3.Distance(a.transform.position, Camera.main.transform.position):F0} m")));
        vistos.Clear();
        PipaVerse.Jogo.DirTeste = j.transform.forward; yield return Ouvir(3f); PipaVerse.Jogo.DirTeste = null;
        sb.AppendLine("andando 3 s: " + string.Join(", ", vistos));
        vistos.Clear();
        PipaVerse.Jogo.SocoTeste = true; yield return Ouvir(2f);
        sb.AppendLine("soco: " + string.Join(", ", vistos));
        System.IO.File.WriteAllText(F, sb.ToString() + "FIM");
    }
    if (System.IO.File.Exists(F)) System.IO.File.Delete(F);
    j.StartCoroutine(Rot()); return "ok";
} }

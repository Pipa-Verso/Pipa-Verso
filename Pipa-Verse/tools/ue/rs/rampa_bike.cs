using UnityEngine; using System.Reflection;
// Põe a BMX vermelha e o jogador 8 m antes da rampa (arquivo rampa_qual.txt: sul|leste), monta e pedala (FrenteTeste).
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var qual = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/rampa_qual.txt").Trim();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var tj = typeof(PipaVerse.Jogo);
    var jog = (PipaVerse.Jogador)tj.GetField("jogador", F).GetValue(j); var pd = (PipaVerse.Pedalar)tj.GetField("pedalar", F).GetValue(j);
    PipaVerse.Pedalar.FrenteTeste = null; if (pd.Ativo) pd.Desmontar();
    Vector3 p, fr; if (qual == "sul") { p = new Vector3(-60f, 0.05f, 163.5f); fr = Vector3.forward; } else { p = new Vector3(171.5f, 0.05f, 231f); fr = Vector3.left; }
    var b = GameObject.Find("BMX_Vermelha_oficina").GetComponent<PipaVerse.Bicicleta>();
    b.Estacionar(p, PipaVerse.Tri.YawDe(fr));
    jog.Teleportar(p - Vector3.Cross(Vector3.up, fr) * 0.7f + Vector3.up * 0.1f);
    bool ok = pd.AlternarMontar(true);
    return $"{qual}: montou={ok}";
} }

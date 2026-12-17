// solta a pipa, espera 5 s e recolhe segurando a linha comprida por 10 s (para fotografar o recolher)
var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var T = typeof(PipaVerse.Jogo); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var pipa = (PipaVerse.Pipa)T.GetField("pipa", BF).GetValue(jogo);
System.Collections.IEnumerator Rec()
{
    pipa.Lancar(j.PosicaoMao()); T.GetField("empinando", BF).SetValue(jogo, true);
    yield return new UnityEngine.WaitForSeconds(5f);
    pipa.Recolher();
    float t0 = UnityEngine.Time.time;
    while (UnityEngine.Time.time - t0 < 10f) { pipa.lineLength = UnityEngine.Mathf.Max(pipa.lineLength, 12f); yield return null; }
}
j.StartCoroutine(Rec());
return "ok";

var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var T = typeof(PipaVerse.Jogo); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var pipa = (PipaVerse.Pipa)T.GetField("pipa", BF).GetValue(jogo);
var car = UnityEngine.Object.FindFirstObjectByType<PipaVerse.CarretelNaMao>();
var metodo = typeof(PipaVerse.CarretelNaMao).GetMethod("OmbrosDoBlender", BF);
var an = j.personagem.Animator;
var sb = new System.Text.StringBuilder();
System.Collections.IEnumerator Rec()
{
    pipa.Lancar(j.PosicaoMao()); T.GetField("empinando", BF).SetValue(jogo, true);
    yield return new UnityEngine.WaitForSeconds(5f);
    pipa.Recolher();
    float t0 = UnityEngine.Time.time;
    while (UnityEngine.Time.time - t0 < 1.2f) { pipa.lineLength = UnityEngine.Mathf.Max(pipa.lineLength, 12f); yield return null; }
    yield return new UnityEngine.WaitForEndOfFrame();
    var R = UnityEngine.Quaternion.Inverse(j.PoseRot); var O = j.PoseOrigem;
    System.Func<UnityEngine.HumanBodyBones, string> P = h => (R * (an.GetBoneTransform(h).position - O)).ToString("F3");
    sb.AppendLine("recolhendo=" + typeof(PipaVerse.CarretelNaMao).GetField("recolhendo", BF).GetValue(car) + " peso=" + j.PosePeso);
    sb.AppendLine("antes clav " + P(UnityEngine.HumanBodyBones.LeftShoulder) + " braco " + P(UnityEngine.HumanBodyBones.LeftUpperArm) + " mao " + P(UnityEngine.HumanBodyBones.LeftHand));
    metodo.Invoke(car, null);
    sb.AppendLine("depois clav " + P(UnityEngine.HumanBodyBones.LeftShoulder) + " braco " + P(UnityEngine.HumanBodyBones.LeftUpperArm) + " mao " + P(UnityEngine.HumanBodyBones.LeftHand));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_ombro.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "ok";

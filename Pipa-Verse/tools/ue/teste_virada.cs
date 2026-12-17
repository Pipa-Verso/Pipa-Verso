var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
PipaVerse.EscadaDef e = null; foreach (var x in PipaVerse.Escadas.Todas) if (x.id == 1461) e = x;
var cc = j.GetComponent<UnityEngine.CharacterController>(); cc.enabled = false;
j.transform.position = e.Ponto(e.sIni - 0.7f, 0f, e.baseY + 0.05f); cc.enabled = true;
var T = typeof(PipaVerse.Jogador); var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
System.Func<string, object> F = n => T.GetField(n, BF)?.GetValue(j);
var sb = new System.Text.StringBuilder(); float t0 = UnityEngine.Time.time; bool inverteu = false;
PipaVerse.Jogo.CorrerTeste = false; PipaVerse.Jogo.DirTeste = e.Dir;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () => {
    float t = UnityEngine.Time.time - t0;
    if (!inverteu && t > 3.0f) { PipaVerse.Jogo.DirTeste = -e.Dir; inverteu = true; sb.AppendLine("---- INVERTEU ----"); }
    sb.AppendLine(string.Format("{0:F3} pos={1} clipe={2} q={3:F1} c2={4} q2={5:F1} m={6:F2} trans={7} vir={8} viraT={9} pend={10} sent={11} spd={12}",
        t, j.Posicao.ToString("F2"), j.PoseClipe, j.PoseQuadro, j.PoseClipe2, j.PoseQuadro2, j.PoseMistura, j.PoseTransicao, F("virando"), F("viraT"), F("viraPendente"), F("sentidoEscada"), F("speed")));
    if (t > 7.0f) { PipaVerse.Jogo.DirTeste = null; UnityEditor.EditorApplication.update -= cb;
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_virada.txt", sb.ToString()); }
};
UnityEditor.EditorApplication.update += cb;
return "teste iniciado em " + j.Posicao;

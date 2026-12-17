var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var T = typeof(PipaVerse.Jogador); var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
System.Func<string, object> F = n => T.GetField(n, BF)?.GetValue(j);
var sb = new System.Text.StringBuilder(); float t0 = UnityEngine.Time.realtimeSinceStartup;
var cam = UnityEngine.Camera.main;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () => {
    float t = UnityEngine.Time.realtimeSinceStartup - t0;
    var es = F("escada") as PipaVerse.EscadaDef;
    sb.AppendLine(string.Format("{0:F2} esc={1} clipe={2} q={3:F1} c2={4} m={5:F2} tr={6} sent={7} ang={8:F0} lat={9} parado={10:F2} spd={11:F2} facing={12:F0} cam={13:F0} giro={14:F0} calc={15} anim={16}",
        t, es != null ? es.id : 0, j.PoseClipe, j.PoseQuadro, j.PoseClipe2, j.PoseMistura, j.PoseTransicao, F("sentidoEscada"), F("anguloEscada"), F("lateralNaEscada"), F("escadaParadoT"),
        F("speed"), ((float)F("facing")) * UnityEngine.Mathf.Rad2Deg, cam ? cam.transform.eulerAngles.y : -1, j.PoseGiro.eulerAngles.y, j.EscadaCalculada, j.personagem ? j.personagem.Animacao : "-"));
    if (t > 20f) { UnityEditor.EditorApplication.update -= cb; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_jogo.txt", sb.ToString()); }
};
UnityEditor.EditorApplication.update += cb;
return "gravando 20 s";

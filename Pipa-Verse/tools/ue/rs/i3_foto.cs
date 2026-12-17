// 11/11/2026 (agente item 3): em Play, fotos do Digo da cena com a câmera do jogo (1ª pessoa, ConferirOlhar; sem câmera extra):
// perto (< 5 m: acenar/falar, mãos) e longe (idle_peso, pés). Medidas dos pés/mãos em cada foto. Pasta = argumento fixo abaixo.
using UnityEngine; using System.Collections; using System.Reflection; using System.Text;
public static class Script {
    public static string Pasta = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/digo-maos-2026-11-11/";
    public static string Prefixo = "antes_";
    public static string Run() {
        if (!Application.isPlaying) return "fora do Play";
        Application.runInBackground = true;
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
        var dv = Object.FindFirstObjectByType<PipaVerse.Avatares.DigoNovoVisual>(); if (dv == null || dv.Visual == null) return "Digo sem visual";
        System.IO.Directory.CreateDirectory(Pasta);
        const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var T = typeof(PipaVerse.Jogo);
        var por = T.GetMethod("ConferirPor", B); var olhar = T.GetMethod("ConferirOlhar", B); var fim = T.GetMethod("ConferirFim", B);
        var sb = new StringBuilder();
        var an = dv.Visual.GetComponent<Animator>();
        var p = dv.GetComponent<PipaVerse.Personagem>();
        Transform O(HumanBodyBones b) => an.GetBoneTransform(b);
        string Med() {
            var fl = O(HumanBodyBones.LeftFoot).position; var fr = O(HumanBodyBones.RightFoot).position;
            var tl = O(HumanBodyBones.LeftToes).position; var tr = O(HumanBodyBones.RightToes).position;
            var ul = O(HumanBodyBones.LeftUpperLeg).position; var ur = O(HumanBodyBones.RightUpperLeg).position;
            float H(Vector3 d) { d.y = 0; return d.magnitude; }
            return $"clipe={p?.Animacao} tornozelos {H(fl - fr):F3} m, pontas {H(tl - tr):F3} m, coxas {H(ul - ur):F3} m";
        }
        IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(Pasta + Prefixo + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
        IEnumerator Rot() {
            sb.AppendLine($"tela {Screen.width}x{Screen.height}");
            var d0 = dv.transform;
            // ângulos: frente do Digo e lado (90°)
            string[] nomes = { "frente", "lado" }; float[] ang = { 0f, 90f };
            float[] dist = { 2.6f, 6.0f }; string[] fase = { "perto", "parado" };
            for (int f = 0; f < 2; f++)
                for (int a = 0; a < 2; a++) {
                    var dir = Quaternion.Euler(0, ang[a], 0) * d0.forward; dir.y = 0; dir.Normalize();
                    var alvo = d0.position + dir * dist[f];
                    por.Invoke(jogo, new object[] { new Vector3(alvo.x, float.NaN, alvo.z) });
                    float espera = f == 0 ? (a == 0 ? 3.2f : 1.5f) : (a == 0 ? 3.0f : 1.5f);
                    for (float k = 0; k < espera; k += Time.deltaTime) { olhar.Invoke(jogo, new object[] { d0.position + Vector3.up * (f == 0 ? 1.0f : 0.8f), false, 0f }); yield return null; }
                    yield return Foto($"{fase[f]}_{nomes[a]}");
                    sb.AppendLine($"{fase[f]}_{nomes[a]}: {Med()}");
                    System.IO.File.WriteAllText(Pasta + Prefixo + "medidas.txt", sb.ToString());
                }
            fim.Invoke(jogo, null);
            sb.AppendLine("FIM"); System.IO.File.WriteAllText(Pasta + Prefixo + "medidas.txt", sb.ToString());
        }
        jogo.StartCoroutine(Rot());
        return "fotos iniciadas";
    }
}

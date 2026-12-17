// 11/11/2026 (agente item 3): fotos do Digo da cena pela câmera do jogo em modo retrato (CameraRig.retrato; sem câmera extra):
// corpo inteiro de frente e de lado, zoom nas mãos e nos pés, parado (idle_peso) e falando (mãos abertas, como no print dele).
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
        var rig = (PipaVerse.CameraRig)T.GetField("rig", B).GetValue(jogo);
        var por = T.GetMethod("ConferirPor", B);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
        var sb = new StringBuilder();
        var an = dv.Visual.GetComponent<Animator>();
        var p = dv.GetComponent<PipaVerse.Personagem>();
        Transform O(HumanBodyBones b) => an.GetBoneTransform(b);
        float H(Vector3 d) { d.y = 0; return d.magnitude; }
        string Med() {
            var fl = O(HumanBodyBones.LeftFoot).position; var fr = O(HumanBodyBones.RightFoot).position;
            var tl = O(HumanBodyBones.LeftToes).position; var tr = O(HumanBodyBones.RightToes).position;
            var ul = O(HumanBodyBones.LeftUpperLeg).position; var ur = O(HumanBodyBones.RightUpperLeg).position;
            return $"clipe={p?.Animacao} tornozelos {H(fl - fr):F3} m, pontas {H(tl - tr):F3} m, coxas {H(ul - ur):F3} m";
        }
        IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(Pasta + Prefixo + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
        IEnumerator Rot() {
            var d0 = dv.transform;
            // jogador 4 m atrás do Digo, na altura dele (sem cair em telhado), fora do quadro
            var pj = d0.position - d0.forward * 4f;
            por.Invoke(jogo, new object[] { new Vector3(pj.x, d0.position.y, pj.z) });
            string[] clipes = { "idle_peso", "falar" };
            foreach (var clip in clipes) {
                if (p != null && p.Tem(clip)) p.Tocar(clip, 0.1f);
                for (float k = 0; k < 1.5f; k += Time.deltaTime) { if (p.Animacao != clip) p.Tocar(clip, 0.1f); yield return null; }
                (string n, System.Func<Vector3> alvo, System.Func<Vector3> frente, float dist)[] tomadas = {
                    ("corpo_frente", () => d0.position + Vector3.up * 0.85f, () => d0.forward, 2.6f),
                    ("corpo_lado", () => d0.position + Vector3.up * 0.85f, () => d0.right, 2.6f),
                    ("maos_frente", () => (O(HumanBodyBones.LeftHand).position + O(HumanBodyBones.RightHand).position) * 0.5f, () => d0.forward, 1.0f),
                    ("mao_dir_lado", () => O(HumanBodyBones.RightHand).position, () => -d0.right, 0.6f),
                    ("pes_frente", () => (O(HumanBodyBones.LeftFoot).position + O(HumanBodyBones.RightFoot).position) * 0.5f + Vector3.up * 0.05f, () => d0.forward, 0.9f),
                    ("pes_lado", () => (O(HumanBodyBones.LeftFoot).position + O(HumanBodyBones.RightFoot).position) * 0.5f + Vector3.up * 0.05f, () => d0.right, 0.9f),
                };
                foreach (var t in tomadas) {
                    for (float k = 0; k < 0.35f; k += Time.deltaTime) {
                        if (p.Animacao != clip) p.Tocar(clip, 0.1f);
                        rig.retrato = (t.alvo(), t.frente(), t.dist); if (hud) hud.EsconderInicio = true; yield return null;
                    }
                    yield return Foto($"{clip}_{t.n}");
                }
                sb.AppendLine($"{clip}: {Med()}");
                System.IO.File.WriteAllText(Pasta + Prefixo + "medidas2.txt", sb.ToString());
            }
            rig.retrato = null;
            sb.AppendLine("FIM"); System.IO.File.WriteAllText(Pasta + Prefixo + "medidas2.txt", sb.ToString());
        }
        jogo.StartCoroutine(Rot());
        return "fotos iniciadas";
    }
}

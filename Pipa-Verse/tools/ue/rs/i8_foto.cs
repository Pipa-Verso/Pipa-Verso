// 11/11/2026 (item 8): em Play, fotos com a câmera do jogo (1ª pessoa, ConferirOlhar; sem câmera extra) de pedestres na travessia
// (esperando na beira / atravessando) e andando na calçada. Procura até 90 s; grava em production/qa/evidence/npcs-vida-2026-11-11/
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text;
public static class Script {
    public static string Pasta = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/npcs-vida-2026-11-11/";
    public static string Prefixo = "depois_";
    public static string Run() {
        if (!Application.isPlaying) return "fora do Play";
        Application.runInBackground = true;
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
        System.IO.Directory.CreateDirectory(Pasta);
        const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var T = typeof(PipaVerse.Jogo);
        var por = T.GetMethod("ConferirPor", B); var olhar = T.GetMethod("ConferirOlhar", B); var fim = T.GetMethod("ConferirFim", B);
        var sb = new StringBuilder();
        IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(Pasta + Prefixo + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
        IEnumerator Rot() {
            var usados = new HashSet<int>(); int nTrav = 0, nCalc = 0; float t0 = Time.time;
            while ((nTrav < 4 || nCalc < 2) && Time.time - t0 < 90f) {
                PipaVerse.NavegacaoNpc alvo = null; var pj = PipaVerse.Jogador.Atual.Posicao; float melhor = 160f; bool trav = false;
                foreach (var nv in Object.FindObjectsByType<PipaVerse.NavegacaoNpc>(FindObjectsSortMode.None)) {
                    if (usados.Contains(nv.GetInstanceID())) continue;
                    var av = nv.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || av.Raiz == null) continue;
                    bool t = nv.NaTravessia; bool calc = !t && nv.Velocidade.magnitude > 0.5f && !PipaVerse.NavegacaoNpc.NaPista(nv.transform.position);
                    if (!(t && nTrav < 4) && !(calc && nCalc < 2 && nTrav >= 2)) continue;
                    float d = Vector3.Distance(nv.transform.position, pj); if (d < melhor) { melhor = d; alvo = nv; trav = t; }
                }
                if (alvo == null) { yield return new WaitForSeconds(0.5f); continue; }
                usados.Add(alvo.GetInstanceID());
                var q = alvo.transform.position; var f = alvo.transform.forward; f.y = 0; f.Normalize();
                var lado = Vector3.Cross(Vector3.up, f);
                // ponto de vista: no chão (NavMesh) na altura da pessoa, a 6–8 m, com a linha de visão livre
                Vector3? ponto = null;
                foreach (var cand in new[] { q - f * 7f + lado * 3f, q - f * 7f - lado * 3f, q + lado * 7f, q - lado * 7f, q - f * 8f, q + f * 7f + lado * 3f })
                {
                    if (!UnityEngine.AI.NavMesh.SamplePosition(cand, out var hn, 2f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(hn.position.y - q.y) > 0.6f) continue;
                    if (Physics.Linecast(hn.position + Vector3.up * 1.6f, q + Vector3.up * 1.2f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                    ponto = hn.position; break;
                }
                if (ponto == null) continue;
                por.Invoke(jogo, new object[] { ponto.Value });
                string sit = "";
                for (float k = 0; k < 1.6f; k += Time.deltaTime) { if (alvo == null) break; olhar.Invoke(jogo, new object[] { alvo.transform.position + Vector3.up * 1.0f, false, 0f }); yield return null; }
                if (alvo == null) continue;
                var p2 = alvo.transform.position;
                sit = $"{alvo.name} @{p2:F1} naTravessia={alvo.NaTravessia} naPista={PipaVerse.NavegacaoNpc.NaPista(p2)} vel={alvo.Velocidade.magnitude:F2}";
                string nome = trav ? $"travessia_{nTrav + 1}" : $"calcada_{nCalc + 1}";
                yield return Foto(nome);
                if (trav) nTrav++; else nCalc++;
                sb.AppendLine($"{nome}: {sit}");
                System.IO.File.WriteAllText(Pasta + Prefixo + "fotos.txt", sb.ToString());
            }
            fim.Invoke(jogo, null);
            sb.AppendLine("FIM"); System.IO.File.WriteAllText(Pasta + Prefixo + "fotos.txt", sb.ToString());
        }
        jogo.StartCoroutine(Rot());
        return "fotos iniciadas";
    }
}

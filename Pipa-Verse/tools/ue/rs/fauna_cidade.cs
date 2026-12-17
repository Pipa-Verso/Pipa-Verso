// [06/10/2026] Fauna da Reelo City com o #NVJOB Simple Boids (NVBoids), pedido do Eduardo: pássaros em toda a cidade (mais nas matas),
// insetos (borboletas do pacote) nas matas, peixes no lago (cardume 1,75 m abaixo d'agua, inclinacao maxima 12 graus). Cria a raiz "FaunaCidade" na cena ReeloCity (recria se já existir) e salva.
// Prefabs com shader URP: Assets/PipaVerse/Fauna/Prefabs (fauna_preparar.cs). Tamanhos reais (o NVBoids sobrescreve a escala de cada bicho).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
    const string FA = "Assets/PipaVerse/Fauna/Prefabs/";
    static int mask = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12) | (1 << 2) | (1 << 4));
    static float? Chao(float x, float z) => Physics.Raycast(new Vector3(x, 400, z), Vector3.down, out var h, 800, mask, QueryTriggerInteraction.Ignore) ? h.point.y : (float?)null;
    static GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(FA + n + ".prefab");

    static void Bando(Transform pai, string nome, Vector3 pos, GameObject pref, int flocks, int frFlock, float frFlockY, int n, float vel, int frBirds, float frBirdsY,
                      float soaring, float onda, Vector2 escala, bool clamp, Vector2 comportamento, float clampAng = 25f)
    {
        var go = new GameObject(nome); go.transform.SetParent(pai, false); go.transform.position = pos;
        var b = go.AddComponent<NVBoids>();
        b.birdPref = pref; b.flockNum = flocks; b.fragmentedFlock = frFlock; b.fragmentedFlockYLimit = frFlockY; b.birdsNum = n; b.birdSpeed = vel;
        b.fragmentedBirds = frBirds; b.fragmentedBirdsYLimit = frBirdsY; b.soaring = soaring; b.verticalWawe = onda; b.scaleRandom = escala;
        b.rotationClamp = clamp; b.rotationClampValue = clampAng; b.behavioralCh = comportamento; b.migrationFrequency = 0.1f; b.posChangeFrequency = 0.5f; b.smoothChFrequency = 3f;
        b.danger = false; b.debug = false;
    }

    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (!cena.path.EndsWith("ReeloCity.unity")) return "ERRO: cena " + cena.path;
        foreach (var r in cena.GetRootGameObjects()) if (r.name == "FaunaCidade") Object.DestroyImmediate(r);
        Physics.SyncTransforms();
        var raiz = new GameObject("FaunaCidade"); var gP = new GameObject("Passaros").transform; var gI = new GameObject("Insetos").transform; var gF = new GameObject("Peixes").transform;
        gP.SetParent(raiz.transform); gI.SetParent(raiz.transform); gF.SetParent(raiz.transform);
        var pB = P("Bird Pref B"); var pW = P("Bird Pref W"); var pBorb = P("Butterfly");
        var peixes = new[] { P("Fish 0 Pref"), P("Fish 1 Pref"), P("Fish 2 Pref"), P("Fish 2a Pref") };
        if (pB == null || pBorb == null || peixes.Any(x => x == null)) return "ERRO: prefabs da fauna nao achados (rodar fauna_preparar.cs)";
        var rnd = new System.Random(7); float R(float a, float b2) => a + (float)rnd.NextDouble() * (b2 - a);
        var sb = new System.Text.StringBuilder();

        // ---- árvores da floresta (instâncias da FlorestaReelo): posições para matas
        var bytes = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/PipaVerse/Cenario/ReeloCity/Floresta/arvores.bytes").bytes; int p = 0; var arv = new List<Vector3>();
        for (int q = 0; q < 2; q++) { int n = System.BitConverter.ToInt32(bytes, p); p += 4; for (int i = 0; i < n; i++) { arv.Add(new Vector3(System.BitConverter.ToSingle(bytes, p + 12), System.BitConverter.ToSingle(bytes, p + 28), System.BitConverter.ToSingle(bytes, p + 44))); p += 64; } }
        // centro aproximado da cidade (bairros) para preferir matas perto de onde o jogador anda
        var centros = new[] { new Vector3(0, 0, 0), new Vector3(-10, 0, 290), new Vector3(371, 0, 49), new Vector3(340, 0, 343), new Vector3(736, 0, 439), new Vector3(736, 0, 151) };
        float DistCidade(Vector3 v) => centros.Min(c => new Vector2(v.x - c.x, v.z - c.z).magnitude);
        List<Vector3> Espalhar(IEnumerable<Vector3> cand, int qtd, float minDist) {
            var sel = new List<Vector3>();
            foreach (var c in cand) { if (sel.All(s => new Vector2(s.x - c.x, s.z - c.z).magnitude >= minDist)) sel.Add(c); if (sel.Count >= qtd) break; }
            return sel;
        }
        var arvEmb = arv.OrderBy(_ => rnd.Next()).ToList();

        // ---- INSETOS: borboletas perto do chão, nas matas mais próximas da cidade (até 220 m de um bairro) + bosque do Parque
        var mataPerto = Espalhar(arvEmb.Where(v => DistCidade(v) < 220f), 26, 45f);
        var bosque = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Arvore_bosque") || t.name.StartsWith("Arbusto_bosque")).Select(t => t.position);
        mataPerto.AddRange(Espalhar(bosque.OrderBy(_ => rnd.Next()), 5, 25f));
        int nI = 0;
        foreach (var a in mataPerto) {
            var c = a + new Vector3(R(-4, 4), 0, R(-4, 4)); float? y = Chao(c.x, c.z); if (y == null) continue;
            Bando(gI, "Borboletas_" + nI, new Vector3(c.x, y.Value + 1.3f, c.z), pBorb, 2, 5, 0.3f, rnd.Next(6, 11), 0.22f, 3, 0.35f, 2.2f, 0.5f, new Vector2(0.035f, 0.045f), false, new Vector2(2, 5));
            nI++;
        }
        sb.Append($"insetos: {nI} bandos; ");

        // ---- PÁSSAROS: mais nas matas (bandos maiores, 18-35 m acima do chão) + sobre cada bairro (30-45 m)
        var mataLonge = Espalhar(arvEmb.Where(v => DistCidade(v) < 420f), 16, 110f);
        int nP = 0;
        foreach (var a in mataLonge) {
            float? y = Chao(a.x, a.z); if (y == null) continue;
            Bando(gP, "Passaros_mata_" + nP, new Vector3(a.x, y.Value + R(18, 35), a.z), rnd.NextDouble() < 0.5 ? pB : pW, 3, 45, 0.25f, rnd.Next(14, 26), 1.3f, 12, 0.4f, 0.6f, 4f, new Vector2(0.15f, 0.23f), true, new Vector2(4, 8));
            nP++;
        }
        int nPc = 0;
        foreach (var c in centros) {
            float? y = Chao(c.x, c.z); float baseY = y ?? 0f;
            Bando(gP, "Passaros_bairro_" + nPc, new Vector3(c.x, baseY + R(30, 45), c.z), rnd.NextDouble() < 0.5 ? pB : pW, 3, 60, 0.2f, rnd.Next(8, 15), 1.3f, 14, 0.4f, 0.6f, 4f, new Vector2(0.15f, 0.23f), true, new Vector2(4, 8));
            nPc++;
        }
        sb.Append($"passaros: {nP} bandos nas matas + {nPc} sobre os bairros; ");

        // ---- PEIXES: pontos do lago com fundo >= 2,3 m abaixo d'água num raio de 14 m (nunca saem da água)
        float agua = -0.42f; var lagoC = new Vector3(-112f, 0, -232f); var cand = new List<Vector3>();
        for (int i = 0; i < 400; i++) {
            var c = lagoC + new Vector3(R(-80, 80), 0, R(-55, 55)); float? f = Chao(c.x, c.z); if (f == null || agua - f.Value < 2.9f) continue;
            bool ok = true;
            for (int k = 0; k < 8 && ok; k++) { float ang = k * Mathf.PI / 4; float? f2 = Chao(c.x + Mathf.Cos(ang) * 14, c.z + Mathf.Sin(ang) * 14); if (f2 == null || agua - f2.Value < 2.6f) ok = false; }
            if (ok) cand.Add(c);
        }
        var pontosPeixe = Espalhar(cand, 8, 13f); int nF = 0;
        foreach (var c in pontosPeixe) {
            Bando(gF, "Peixes_" + nF, new Vector3(c.x, agua - 1.75f, c.z), peixes[nF % peixes.Length], 2, 10, 0.03f, rnd.Next(10, 17), 0.15f, 4, 0.06f, 1.6f, 0.1f, new Vector2(0.17f, 0.28f), true, new Vector2(2, 6), 12f);
            nF++;
        }
        sb.Append($"peixes: {nF} cardumes (candidatos {cand.Count}); ");
        var agMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Agua/AguaLago.mat");   // água um pouco mais clara para ver os peixes
        if (agMat != null) { agMat.SetFloat("_ProfOpaca", 1.6f); agMat.SetFloat("_ProfCor", 1.9f); EditorUtility.SetDirty(agMat); AssetDatabase.SaveAssets(); }
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        return sb + "cena salva";
    }
}

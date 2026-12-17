using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
// Interiores das lojas = as lojas de verdade do mapa, atrás das vitrines (07/10). Cria Interiores/Interior_{pipas,roupas,barbearia}
// com o marcador "no_mapa", os pontos que o jogo usa (entrada, porta, balcao, vendedor, cena, assento), colisores, sonda de reflexo e
// as peças funcionais COPIADAS das salas antigas (cadeira aprovada do barbeiro, provador com cortina, roupas Genies).
// As salas antigas vão para "Interiores_Antigos" (desligado). Idempotente: refaz as novas a cada execução.
public static class Script {
    static StringBuilder sb = new StringBuilder();
    static Transform Ponto(Transform sala, string n, Vector3 pos, Vector3 fwd) {
        var g = new GameObject(n).transform; g.SetParent(sala, false); g.position = pos; g.rotation = Quaternion.LookRotation(fwd, Vector3.up); return g;
    }
    static void Caixa(Transform pai, string n, float x0, float x1, float y0, float y1, float z0, float z1) {
        var g = new GameObject(n); g.transform.SetParent(pai, false);
        var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); bc.size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
    }
    static void Sonda(Transform sala, Vector3 c, Vector3 tam) {
        var g = new GameObject("reflexo"); g.transform.SetParent(sala, false); g.transform.position = c;
        var p = g.AddComponent<ReflectionProbe>(); p.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        p.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting; p.boxProjection = true; p.size = tam; p.resolution = 128;
    }
    // copia um objeto da sala antiga levando-o por uma transformação rígida (origem antiga -> origem nova, giro em y)
    static GameObject Levar(Transform antigo, Transform sala, Vector3 o0, Vector3 o1, Quaternion giro) {
        var c = Object.Instantiate(antigo.gameObject, sala); c.name = antigo.name; c.SetActive(true);
        c.transform.position = o1 + giro * (antigo.position - o0); c.transform.rotation = giro * antigo.rotation; c.transform.localScale = antigo.lossyScale;
        return c;
    }
    static void Salao(Transform sala, float x0, float x1, float z0, float z1, float h, IEnumerable<(float, float)> frenteCheia) {
        var col = new GameObject("colisao").transform; col.SetParent(sala, false);
        Caixa(col, "chao", x0, x1, -0.3f, 0f, z0, z1 + 0.1f);
        Caixa(col, "fundo", x0 - 0.2f, x1 + 0.2f, 0f, h + 0.1f, z0 - 0.2f, z0);
        Caixa(col, "lado_x0", x0 - 0.2f, x0, 0f, h + 0.1f, z0, z1);
        Caixa(col, "lado_x1", x1, x1 + 0.2f, 0f, h + 0.1f, z0, z1);
        Caixa(col, "teto", x0 - 0.2f, x1 + 0.2f, h, h + 0.2f, z0 - 0.2f, z1);
        int i = 0; foreach (var (a, b) in frenteCheia) Caixa(col, "frente_" + i++, a, b, 0f, h, z1 - 0.03f, z1);
    }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        sb.Clear();
        var todos = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && t.parent == null).ToList();
        var interiores = todos.First(t => t.name == "Interiores");
        var antigos = todos.FirstOrDefault(t => t.name == "Interiores_Antigos");
        if (antigos == null) { antigos = new GameObject("Interiores_Antigos").transform; }
        foreach (Transform s in interiores.Cast<Transform>().ToList()) {
            if (s.Find("no_mapa") != null) Object.DestroyImmediate(s.gameObject);
            else { s.SetParent(antigos, true); s.gameObject.SetActive(false); }
        }
        antigos.gameObject.SetActive(false);
        Transform Antiga(string id) => antigos.Cast<Transform>().First(t => t.name == "Interior_" + id);
        Transform Nova(string id) { var s = new GameObject("Interior_" + id).transform; s.SetParent(interiores, false); new GameObject("no_mapa").transform.SetParent(s, false); return s; }

        // ---------------- Reelo Pipas (x 20,2..29,8; fundo 51,2; frente 54,97; pé-direito 3,0)
        {
            var s = Nova("pipas");
            Ponto(s, "entrada", new Vector3(26.0f, 0.05f, 54.25f), Vector3.back);
            Ponto(s, "porta", new Vector3(26.0f, 0f, 54.7f), Vector3.forward);
            Ponto(s, "balcao", new Vector3(21.7f, 0f, 52.65f), Vector3.back);
            Ponto(s, "vendedor", new Vector3(23.15f, 0f, 51.75f), Vector3.forward);
            Ponto(s, "cena", new Vector3(28.6f, 0f, 53.2f), Vector3.left);          // em pé com a pipa, de costas para o painel de pipas
            Salao(s, 20.2f, 29.8f, 51.2f, 54.97f, 3.0f, new[] { (20.2f, 22.2f) });
            var m = s.Find("colisao");
            Caixa(m, "balcao_caixa", 20.75f, 22.7f, 0f, 1.05f, 51.42f, 52.08f); Caixa(m, "ilha", 25.3f, 26.7f, 0f, 0.8f, 52.55f, 53.35f);
            Caixa(m, "estante", 20.2f, 20.6f, 0f, 2.1f, 52.35f, 54.5f);
            Sonda(s, new Vector3(25f, 1.5f, 53.1f), new Vector3(9.6f, 3f, 3.8f));
            s.gameObject.SetActive(false); sb.AppendLine("pipas: sala nova pronta");
        }
        // ---------------- Reelo Wear (x 9,2..18,8; fundo 51,2; pé-direito 2,6)
        {
            var s = Nova("roupas"); var a = Antiga("roupas");
            Ponto(s, "entrada", new Vector3(15.0f, 0.05f, 54.25f), Vector3.back);
            Ponto(s, "porta", new Vector3(15.0f, 0f, 54.7f), Vector3.forward);
            Ponto(s, "balcao", new Vector3(17.65f, 0f, 52.7f), Vector3.back);
            Ponto(s, "vendedor", new Vector3(16.35f, 0f, 51.75f), Vector3.forward);
            // provador funcional (cortina) e seu ponto "cena": giro de 180° do canto de trás-direita antigo para o novo
            var o0 = a.position + new Vector3(4.0f, 0f, 5.0f); var o1 = new Vector3(9.2f, 0f, 51.2f); var giro = Quaternion.Euler(0f, 180f, 0f);
            Levar(a.Find("provador"), s, o0, o1, giro); Levar(a.Find("cena"), s, o0, o1, giro);
            // roupas Genies nas araras laterais (de frente para o meio da loja, inclinadas 25° para a entrada), gancho na barra (1,76 m)
            var roupas = a.Cast<Transform>().Where(t => t.name.StartsWith("roupa_")).ToList();
            for (int i = 0; i < roupas.Count; i++) {
                bool esq = i % 2 == 0; int q = i / 2;
                var c = Object.Instantiate(roupas[i].gameObject, s); c.name = roupas[i].name; c.SetActive(true);
                c.transform.localScale = roupas[i].lossyScale;
                var f = new Vector3(esq ? -0.906f : 0.906f, 0f, 0.423f);
                c.transform.rotation = Quaternion.LookRotation(f, Vector3.up);
                c.transform.position = new Vector3(esq ? 18.48f : 9.52f, 1.0f, 52.0f + q * 0.52f);
                var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    c.transform.position += new Vector3(0f, 1.80f - b.max.y, 0f); }
            }
            // pinos do mural de bonés (6×3) e balcão: pontos para os acessórios Genies (bonés e mochilas)
            int k = 0;
            foreach (var z in new[] { 1.0f, 1.38f, 1.76f }) for (int c = 0; c < 6; c++) Ponto(s, "expor_bone_" + k++, new Vector3(13.5f + c * 0.42f, z - 0.17f, 51.34f), Vector3.forward);
            Ponto(s, "expor_bag_0", new Vector3(17.15f, 1.05f, 51.75f), Vector3.forward); Ponto(s, "expor_bag_1", new Vector3(18.15f, 1.05f, 51.75f), Vector3.forward);
            Salao(s, 9.2f, 18.8f, 51.2f, 54.97f, 2.6f, new[] { (9.2f, 11.2f) });
            var m = s.Find("colisao");
            Caixa(m, "balcao_caixa", 16.7f, 18.65f, 0f, 1.05f, 51.42f, 52.08f);
            Caixa(m, "mesa_0", 12.27f, 13.83f, 0f, 0.8f, 52.77f, 53.63f); Caixa(m, "mesa_1", 16.17f, 17.73f, 0f, 0.8f, 52.77f, 53.63f);
            Caixa(m, "prateleira_esq", 18.42f, 18.8f, 0f, 0.6f, 51.75f, 54.35f); Caixa(m, "prateleira_dir", 9.2f, 9.58f, 0f, 0.6f, 51.75f, 54.35f);
            Sonda(s, new Vector3(14f, 1.3f, 53.1f), new Vector3(9.6f, 2.6f, 3.8f));
            s.gameObject.SetActive(false); sb.AppendLine($"roupas: sala nova pronta, {roupas.Count} roupas Genies, provador funcional");
        }
        // ---------------- Barbearia da Quebrada (x 35,75..41,55; fundo 51,3; frente 54,6; pé-direito 2,75)
        {
            var s = Nova("barbearia"); var a = Antiga("barbearia");
            Ponto(s, "entrada", new Vector3(39.78f, 0.05f, 54.1f), Vector3.back);
            Ponto(s, "porta", new Vector3(39.78f, 0f, 54.45f), Vector3.forward);
            // cadeira APROVADA do corte + "cena"/"assento"/"balcao"/"vendedor" levados juntos (mesmo referencial da animação e da capa)
            var cenaVelha = a.Find("cena"); var o0 = cenaVelha.position; var o1 = new Vector3(38.95f, 0f, 52.45f);
            var giro = Quaternion.FromToRotation(new Vector3(cenaVelha.forward.x, 0, cenaVelha.forward.z).normalized, Vector3.forward);
            foreach (var n in new[] { "cadeira_barbeiro", "cena", "assento", "balcao", "vendedor" }) Levar(a.Find(n), s, o0, o1, giro);
            Salao(s, 35.75f, 41.55f, 51.3f, 54.6f, 2.75f, new[] { (35.75f, 39.27f), (40.28f, 41.55f) });
            var m = s.Find("colisao");
            Caixa(m, "sobre_porta", 39.27f, 40.28f, 2.14f, 2.75f, 54.57f, 54.6f);
            Caixa(m, "bancadas", 36.02f, 39.48f, 0f, 0.85f, 51.3f, 51.78f);
            Caixa(m, "cadeira_0", 36.2f, 36.9f, 0f, 1.2f, 52.18f, 52.82f); Caixa(m, "cadeira_1", 37.4f, 38.1f, 0f, 1.2f, 52.18f, 52.82f);
            Caixa(m, "expositor", 39.6f, 41.38f, 0f, 0.94f, 51.3f, 51.72f); Caixa(m, "sofa", 40.95f, 41.55f, 0f, 0.92f, 52.5f, 54.22f);
            Caixa(m, "mesinha", 40.15f, 40.75f, 0f, 0.47f, 53.05f, 53.65f);
            Sonda(s, new Vector3(38.65f, 1.4f, 52.95f), new Vector3(5.8f, 2.75f, 3.3f));
            s.gameObject.SetActive(false); sb.AppendLine("barbearia: sala nova pronta, cadeira aprovada em (38,95; 52,45) virada para a rua");
        }
        var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        sb.AppendLine("cena salva");
        return sb.ToString();
    }
}

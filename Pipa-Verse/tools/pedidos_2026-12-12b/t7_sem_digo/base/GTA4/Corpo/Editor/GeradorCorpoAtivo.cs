using System.IO;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.GTA4.Editor
{
    // EXE-16/18: ferramentas do corpo ativo. Os avatares Genies são montados em Play (AvatarProprio), então o ragdoll é gerado
    // em tempo de jogo pelo CorpoAtivo.Montar(); aqui só: asset de parâmetros, camada, componente nos prefabs, conferência da lei
    // (tabela E juntas montadas em Play) e os botões de teste da queda na rua em Play.
    public static class GeradorCorpoAtivo
    {
        const string PASTA = "Assets/PipaVerse/Dados/GTA4";
        const int CAMADA = 13;
        const string M = "Pipa Verse/GTA4/Corpo Ativo/";

        [MenuItem(M + "Criar ParametrosQueda.asset")]
        static void CriarParametros()
        {
            Directory.CreateDirectory(PASTA);
            var caminho = PASTA + "/ParametrosQueda.asset";
            var a = AssetDatabase.LoadAssetAtPath<ParametrosQueda>(caminho);
            if (a == null) { a = ScriptableObject.CreateInstance<ParametrosQueda>(); AssetDatabase.CreateAsset(a, caminho); AssetDatabase.SaveAssets(); }
            Selection.activeObject = a;
            Debug.Log("CorpoAtivo: " + caminho);
        }

        [MenuItem(M + "Criar camada 13 'CorpoAtivo'")]
        static void CriarCamada()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var camadas = tm.FindProperty("layers");
            var c = camadas.GetArrayElementAtIndex(CAMADA);
            if (!string.IsNullOrEmpty(c.stringValue) && c.stringValue != "CorpoAtivo") { Debug.LogError($"CorpoAtivo: camada {CAMADA} já é '{c.stringValue}' — escolha outra e mude 'camadaCorpo' no componente"); return; }
            c.stringValue = "CorpoAtivo"; tm.ApplyModifiedProperties();
            // matriz: o corpo físico não colide com cápsulas de personagem, pipa, panorama e malha só-câmera
            foreach (int cam in new[] { Tri.CamadaMoradores, Tri.CamadaJogador, Tri.CamadaPipa, Tri.CamadaPanorama, Tri.CamadaSoCamera })
                Physics.IgnoreLayerCollision(CAMADA, cam, true);
            Physics.IgnoreLayerCollision(CAMADA, CAMADA, false);   // corpo × corpo e corpo × capô temporário do carro
            Debug.Log("CorpoAtivo: camada 13 criada e matriz de colisão ajustada");
        }

        [MenuItem(M + "Adicionar CorpoAtivo na seleção")]
        static void Adicionar()
        {
            int n = 0;
            foreach (var go in Selection.gameObjects)
            {
                if (go.GetComponent<CorpoAtivo>() != null) continue;
                Undo.AddComponent<CorpoAtivo>(go); n++;
                EditorUtility.SetDirty(go);
            }
            Debug.Log($"CorpoAtivo: adicionado em {n} objeto(s)");
        }

        // LEI DE BIOMECÂNICA: confere a tabela contra os valores da lei (CLAUDE.md / biomecanica.py)
        [MenuItem(M + "Conferir limites anatômicos")]
        public static bool Conferir()
        {
            bool ok = LimitesAnatomicos.ConferirLei(out var rel);
            if (Application.isPlaying) foreach (var c in CorpoAtivo.Ativos) if (c != null && c.Montado) rel += $"\n{c.name}: {c.ConferirJuntasMontadas()}";
            if (ok) Debug.Log(rel); else Debug.LogError(rel);
            return ok;
        }

        [MenuItem(M + "Relatório das juntas e da queda (Play)")]
        static void Relatorio()
        {
            int n = 0;
            foreach (var c in CorpoAtivo.Ativos) if (c != null && c.Montado) { Debug.Log(c.RelatorioJuntas()); n++; }
            if (n == 0) Debug.Log("CorpoAtivo: nenhum corpo ativo montado ainda (derrube alguém primeiro)");
        }

        static GameObject MaisPerto()
        {
            var cam = Camera.main != null ? Camera.main.transform : SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera.transform : null;
            if (cam == null) return null;
            GameObject melhor = null; float dm = float.MaxValue;
            foreach (var m in Object.FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                float d = (m.transform.position - cam.position).sqrMagnitude;
                if (d < dm && d > 4f) { dm = d; melhor = m.gameObject; }
            }
            return melhor;
        }

        static GameObject Jogador() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); return j != null ? j.gameObject : null; }
        static void Avisar(bool ok, string o) { if (!ok) Debug.LogWarning($"CorpoAtivo: '{o}' não virou físico (longe da câmera, teto de corpos cheio ou sem esqueleto humanoide)"); }

        [MenuItem(M + "Teste (Play)/Morador: derrubar (nocaute)")]
        static void TesteDerrubar() { var go = MaisPerto(); var c = CorpoAtivo.De(go); if (c != null) { c.Derrubar(); Selection.activeGameObject = go; } else Debug.LogWarning("CorpoAtivo: nenhum morador humanoide perto"); }

        [MenuItem(M + "Teste (Play)/Morador: empurrão pelo barramento (Empurrado)")]
        static void TesteEmpurrao() { var go = MaisPerto(); if (go == null) return; EventosUrbanos.Anunciar(TipoEvento.Empurrado, go.transform.position - go.transform.forward, null, go); Selection.activeGameObject = go; }

        [MenuItem(M + "Teste (Play)/Morador: gancho no rosto (MELEE_KNOCK_DOWN)")]
        static void TesteGancho()
        {
            var go = MaisPerto(); if (go == null) return;
            var anim = go.GetComponentInChildren<Animator>(); var cab = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : go.transform;
            Avisar(GatilhosCorpo.Golpe(go, "pose_kb_gancho", cab.position, -go.transform.forward + Vector3.up * 0.3f, "cabeca"), go.name);
            Selection.activeGameObject = go;
        }

        [MenuItem(M + "Teste (Play)/Morador: jab (MELEE, só encolhe)")]
        static void TesteJab()
        {
            var go = MaisPerto(); if (go == null) return;
            var anim = go.GetComponentInChildren<Animator>(); var cab = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : go.transform;
            Avisar(GatilhosCorpo.Golpe(go, "pose_kb_jab", cab.position, -go.transform.forward, "cabeca"), go.name);
            Selection.activeGameObject = go;
        }

        [MenuItem(M + "Teste (Play)/Morador: atropelamento de frente 40 km/h")]
        static void TesteAtropeloFrente() { var go = MaisPerto(); var c = CorpoAtivo.De(go); if (c != null) { Avisar(c.Atropelar(-go.transform.forward * 11.1f, go.transform.position + Vector3.up * 0.5f), go.name); Selection.activeGameObject = go; } }

        [MenuItem(M + "Teste (Play)/Morador: atropelamento de lado 20 km/h")]
        static void TesteAtropeloLado() { var go = MaisPerto(); var c = CorpoAtivo.De(go); if (c != null) { Avisar(c.Atropelar(go.transform.right * 5.6f, go.transform.position + Vector3.up * 0.5f), go.name); Selection.activeGameObject = go; } }

        [MenuItem(M + "Teste (Play)/Morador: tropeço correndo (5 m/s)")]
        static void TesteTropeco() { var go = MaisPerto(); var c = CorpoAtivo.De(go); if (c != null) { Avisar(c.Tropecar(go.transform.forward, 5f), go.name); Selection.activeGameObject = go; } }

        [MenuItem(M + "Teste (Play)/Morador: explosão a 3 m")]
        static void TesteExplosao() { var go = MaisPerto(); if (go == null) return; EventosUrbanos.Anunciar(TipoEvento.Explosao, go.transform.position + go.transform.forward * 3f, null, go); }

        [MenuItem(M + "Teste (Play)/Jogador: soco forte (gancho)")]
        static void TesteJogadorSoco()
        {
            var go = Jogador(); if (go == null) return;
            var anim = go.GetComponentInChildren<Animator>(); var cab = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : go.transform;
            Avisar(GatilhosCorpo.Golpe(go, "pose_kb_gancho", cab.position, -go.transform.forward + Vector3.up * 0.3f, "cabeca"), go.name);
        }

        [MenuItem(M + "Teste (Play)/Jogador: atropelamento de frente 40 km/h")]
        static void TesteJogadorAtropelo() { var go = Jogador(); var c = CorpoAtivo.De(go); if (c != null) Avisar(c.Atropelar(-go.transform.forward * 11.1f, go.transform.position + Vector3.up * 0.5f), go.name); }

        [MenuItem(M + "Teste (Play)/Jogador: queda da bicicleta a 8 m/s")]
        static void TesteJogadorBike() { var go = Jogador(); if (go == null) return; var q = go.GetComponent<QuedaBicicleta>() ?? go.AddComponent<QuedaBicicleta>(); Avisar(q.CairAgora(go.transform.forward * 8f), go.name); }

        [MenuItem(M + "Teste (Play)/Jogador: queda alta (soltar 7 m acima)")]
        static void TesteQueda()
        {
            var go = Jogador(); var c = CorpoAtivo.De(go); if (c == null || !c.Montar()) return;
            if (!c.IniciarQuedaAlta()) return;
            foreach (var col in c.Colisores()) { var rb = col.attachedRigidbody; if (rb != null) rb.position += Vector3.up * 7f; }
        }

        // 15/10 (conserto do atropelamento): teste numérico — grava Logs/teste_atropelamento_*.txt (contato × impulso no mesmo passo,
        // ms de CPU por quadro, pior ângulo por junta física/visível, escala de osso)
        [MenuItem(M + "Teste medido: atropelamento 40 km/h")]
        static void TesteMedidoAtropelamento()
        {
            var go = Jogador(); if (go == null) { Debug.LogWarning("Teste medido: jogador não encontrado"); return; }
            TesteAtropelamentoMedido.Iniciar(go, 40f / 3.6f);
            Debug.Log("Teste medido: o carro de teste sai a 9 m do jogador quando o esqueleto físico estiver pré-montado; o resultado vai para <projeto>/Logs/teste_atropelamento_*.txt");
        }

        [MenuItem(M + "Teste medido: atropelamento 40 km/h", true)]
        [MenuItem(M + "Teste (Play)/Morador: derrubar (nocaute)", true)]
        [MenuItem(M + "Teste (Play)/Morador: empurrão pelo barramento (Empurrado)", true)]
        [MenuItem(M + "Teste (Play)/Morador: gancho no rosto (MELEE_KNOCK_DOWN)", true)]
        [MenuItem(M + "Teste (Play)/Morador: jab (MELEE, só encolhe)", true)]
        [MenuItem(M + "Teste (Play)/Morador: atropelamento de frente 40 km/h", true)]
        [MenuItem(M + "Teste (Play)/Morador: atropelamento de lado 20 km/h", true)]
        [MenuItem(M + "Teste (Play)/Morador: tropeço correndo (5 m/s)", true)]
        [MenuItem(M + "Teste (Play)/Morador: explosão a 3 m", true)]
        [MenuItem(M + "Teste (Play)/Jogador: soco forte (gancho)", true)]
        [MenuItem(M + "Teste (Play)/Jogador: atropelamento de frente 40 km/h", true)]
        [MenuItem(M + "Teste (Play)/Jogador: queda da bicicleta a 8 m/s", true)]
        [MenuItem(M + "Teste (Play)/Jogador: queda alta (soltar 7 m acima)", true)]
        static bool SoEmPlay() => Application.isPlaying;
    }
}

# Teste final, correções:
# (1) ChuvaNoNpc: o guarda-chuva aparecia na mão com o braço caído (pose de chuva não estava aplicada). Causa: um gesto
#     (GestosNpc.Tocar) pegava a fonte do PoseCalculadaGenies; quando o gesto acabava, a fonte ficava sendo o gesto (sem pose)
#     e o ChuvaNoNpc achava que ainda era ele (souFonte = true) — nunca retomava. Agora confere a fonte DE VERDADE a cada
#     quadro (campo 'jogador' do PoseCalculadaGenies, por reflexão — sem mexer no arquivo comum) e retoma; e o guarda-chuva
#     só aparece com a pose de chuva realmente aplicada (senão ficava pendurado na mão).
# (2) AbrigosChuva: vaga de abrigo nunca no asfalto (o teste achou 1 vaga ocupada na rua).
import os
os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera12/Scripts/GTA4/Chuva")

def edit(p, pares):
    s = open(p, encoding='utf-8').read()
    for a, b in pares:
        assert a in s, (p, a[:80])
        s = s.replace(a, b, 1)
    open(p, 'w', encoding='utf-8', newline='').write(s)

edit('ChuvaNoNpc.cs', [
("""        PoseCalculadaGenies poseNpc; bool souFonte;""",
"""        PoseCalculadaGenies poseNpc; bool souFonte;
        // 19/10/2026 (teste final): a fonte de verdade do PoseCalculadaGenies (um gesto pode ter pegado a vez e largado)
        static readonly System.Reflection.FieldInfo fiFonte = typeof(PoseCalculadaGenies).GetField("jogador", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        bool FonteMinha => poseNpc != null && poseNpc.enabled && (fiFonte == null || ReferenceEquals(fiFonte.GetValue(poseNpc), this));"""),
("""            if (gestos != null && gestos.Atual != GestosNpc.Gesto.Nenhum && ComPose(atual)) { gestos.Parar(); souFonte = false; }""",
"""            if (gestos != null && gestos.Atual != GestosNpc.Gesto.Nenhum && ComPose(atual)) { gestos.Parar(); souFonte = false; }
            if (souFonte && !FonteMinha) souFonte = false;                     // outro (gesto) pegou e largou a fonte: retoma abaixo"""),
("""            bool mostrar = atual == Modo.GuardaChuva && peso > 0.05f && CorpoVisivel() && encAndar != null && encParado != null;""",
"""            // só com a pose de chuva aplicada de verdade (senão o guarda-chuva fica pendurado na mão de braço caído)
            bool mostrar = atual == Modo.GuardaChuva && peso > 0.05f && PoseAtiva && FonteMinha && CorpoVisivel() && encAndar != null && encParado != null;"""),
])

edit('AbrigosChuva.cs', [
("""            if (!NavMesh.SamplePosition(h.point, out var n, 0.6f, NavMesh.AllAreas)) return false;
            p = n.position; return true;""",
"""            if (!NavMesh.SamplePosition(h.point, out var n, 0.6f, NavMesh.AllAreas)) return false;
            // 19/10/2026 (teste final): abrigo nunca no meio da rua — o chão tem de ser calçada/piso, não asfalto
            if (Physics.Raycast(n.position + Vector3.up * 0.5f, Vector3.down, out var hc, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                var r = hc.collider.GetComponent<Renderer>();
                if (r != null) foreach (var m in r.sharedMaterials) if (m != null && (m.name.IndexOf("asfalt", System.StringComparison.OrdinalIgnoreCase) >= 0 || m.name.StartsWith("Faixa", System.StringComparison.OrdinalIgnoreCase))) return false;
            }
            p = n.position; return true;"""),
])
print('ok')

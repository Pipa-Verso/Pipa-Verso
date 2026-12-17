# t29 rodada 2: gera tools/ue/rs/t29_prova2.cs a partir do t29_prova.cs (trocas exatas; falha se algum trecho não bater).
# Na Fase B a prova começou com o jogador dentro do LAGO (-112,-1,4,-252,9; herança do t04/t11) e com o diálogo do Digo aberto:
# "o planador não começou em 4 s" e nada foi medido. Mudanças: fecha o diálogo; 11 h; leva o jogador a chão seco e aberto
# (praça dos empinadores 385,8; 65,3, NavMesh; sem teto até 40 m) e confirma que não está nadando; só então sobe 28 m;
# espera até 6 s o planador; no fim devolve o jogador ao ponto seco (não ao lago). Log: fotos/prova2_log.txt; fotos prova2_*.png.
import io, sys
RS = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
s = io.open(RS + "t29_prova.cs", encoding="utf-8").read()
def rep(a, b, n=1):
    global s
    if s.count(a) != n: print("FALHA", s.count(a), a[:80]); sys.exit(1)
    s = s.replace(a, b)
rep('// t29 (12/11/2026) — PROVA', '// t29_prova2 (12/11 Fase B, rodada 2): chão seco/aberto, 11 h, diálogo fechado. Log fotos/prova2_log.txt.\n// t29 (12/11/2026) — PROVA')
rep('File.AppendAllText(D + "prova_log.txt"', 'File.AppendAllText(D + "prova2_log.txt"')
rep('return "prova t29 começou (~40 s); ver " + D + "prova_log.txt";', 'return "prova t29 (rodada 2) começou (~45 s); ver " + D + "prova2_log.txt";')
rep('    var pos0 = j.Posicao;\n',
    '    var dlg = G(J, "dialogo") as PipaVerse.Demo.Dialogo; bool tinhaDlg = dlg != null && dlg.Ativo; if (tinhaDlg) dlg.Cancelar();\n'
    '    if (dlg != null && dlg.Ativo) { Log("diálogo continua aberto: rode db_modo_livre.cs e fechar_dialogo.cs antes — FIM"); yield break; }\n'
    '    PipaVerse.CicloDiaNoite.DefinirHora(11f);\n'
    '    Vector3 seco = new Vector3(385.8f, 3.2f, 65.3f);\n'
    '    if (UnityEngine.AI.NavMesh.SamplePosition(seco, out var nh, 10f, UnityEngine.AI.NavMesh.AllAreas)) seco = nh.position;\n'
    '    bool teto = Physics.Raycast(seco + Vector3.up * 2.2f, Vector3.up, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);\n'
    '    j.Teleportar(seco + Vector3.up * 0.05f); yield return new WaitForSeconds(1.5f);\n'
    '    Log($"rodada 2: diálogo aberto no início={tinhaDlg} (fechado); ponto seco {j.Posicao:F1} nadando={j.Nadando} chão={j.grounded} teto até 40 m={teto}");\n'
    '    if (j.Nadando || teto) { Log("PROVA INVÁLIDA: ponto na água ou com teto — FIM"); yield break; }\n'
    '    var pos0 = j.Posicao;\n')
rep('while (!pl.Ativo && Time.time - t0 < 4f) yield return null;', 'while (!pl.Ativo && Time.time - t0 < 6f) yield return null;')
rep('o planador não começou em 4 s', 'o planador não começou em 6 s')
for a in ['"depois_1_pegando_sem_rabiola.png"', '"depois_2_planando_sem_rabiola.png"', '"depois_3_planando_sem_rabiola.png"', '"depois_4_pipa_normal_com_rabiola.png"']:
    rep(a, '"prova2_' + a[1:])
io.open(RS + "t29_prova2.cs", "w", encoding="utf-8").write(s)
print("OK t29_prova2.cs")

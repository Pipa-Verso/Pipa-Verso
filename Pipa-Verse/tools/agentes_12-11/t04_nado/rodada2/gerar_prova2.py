# t04 rodada 2: gera tools/ue/rs/t04_prova2.cs a partir do t04_prova.cs (trocas exatas; falha se algum trecho não bater).
import io, sys
RS = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
s = io.open(RS + "t04_prova.cs", encoding="utf-8").read()
BS = "\\"
def rep(a, b):
    global s
    if s.count(a) != 1: print("FALHA", s.count(a), a[:80]); sys.exit(1)
    s = s.replace(a, b)
rep('// t04 (12/11/2026, Eduardo: "Para nadar, está muito lento") — PROVA',
    '// t04_prova2 (12/11 Fase B, rodada 2): igual ao t04_prova, mais: (1) fecha o diálogo aberto (na Fase B a câmera ficou presa no\n'
    '// diálogo do Digo "Esse é o Marreco" e as fotos não mostraram o nado); (2) mede também VEL_JOGO = média de Jogador.speed (m/s em\n'
    '// tempo de JOGO: o Jogo roda no máx. 3 passos de 1/60 s por quadro, Jogo.cs:16, então com o editor a ~14 fps o mundo anda a ~0,7x\n'
    '// do relógio) e o fps; (3) fotos em fotos/t04_r2_*.png; (4) no fim devolve o jogador à posição inicial. Saída: prova2.txt.\n'
    '// t04 (12/11/2026, Eduardo: "Para nadar, está muito lento") — PROVA')
rep('PASTA + "prova.txt", "rodando...' + BS + 'n");', 'PASTA + "prova2.txt", "rodando...' + BS + 'n");')
rep('PASTA + "prova.txt", log.ToString());', 'PASTA + "prova2.txt", log.ToString());')
rep('ler tools/agentes_12-11/t04_nado/prova.txt', 'ler tools/agentes_12-11/t04_nado/prova2.txt')
rep('  passos.Clear(); log.Clear(); ip = -1;\n',
    '  passos.Clear(); log.Clear(); ip = -1; pos0 = J.transform.position;\n'
    '  var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var fd = typeof(PipaVerse.Jogo).GetField("dialogo", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);\n'
    '  var dlg = fd != null ? fd.GetValue(jg) as PipaVerse.Demo.Dialogo : null; bool tinha = dlg != null && dlg.Ativo; if (tinha) dlg.Cancelar();\n'
    '  if (dlg != null && dlg.Ativo) return "ERRO: diálogo continua aberto (rode db_modo_livre.cs e fechar_dialogo.cs antes)";\n'
    '  diag = $"diálogo aberto no início={tinha} (fechado); EmCena={PipaVerse.Historia.MotorHistoria.EmCena}";\n')
rep('  Add("FIM", 0.1f, () => { PipaVerse.Jogo.DirTeste = null; Valores("depois"); L("FIM"); });',
    '  Add("FIM", 0.1f, () => { PipaVerse.Jogo.DirTeste = null; Valores("depois"); J.Teleportar(pos0); L(diag); L("FIM (jogador devolvido)"); });')
rep(' static Vector3 dir; static float agua;', ' static Vector3 dir, pos0; static float agua; static string diag = "";')
rep('static float dist, tempo, somaMao, nMao, pico, tAnt;', 'static float dist, tempo, somaMao, nMao, pico, tAnt, somaVJ, nVJ, tReal0; static int fr0;')
rep('static void Zerar() { dist = tempo = somaMao = nMao = pico = 0f;',
    'static void Zerar() { dist = tempo = somaMao = nMao = pico = somaVJ = nVJ = 0f; tReal0 = Time.realtimeSinceStartup; fr0 = Time.frameCount;')
rep('  pAnt = pos; hLAnt = hl.position;',
    '  var mgA = j.GetComponent<PipaVerse.Mergulho>(); if (mgA == null || !mgA.Submerso) { somaVJ += j.speed; nVJ++; }\n  pAnt = pos; hLAnt = hl.position;')
rep('ScreenCapture.CaptureScreenshot(PASTA + "fotos/t04_" + rot + ".png");', 'ScreenCapture.CaptureScreenshot(PASTA + "fotos/t04_r2_" + rot + ".png");')
rep('$"MAO_NA_PUXADA=',
    '$"VEL_JOGO(Jogador.speed, só superfície)={(nVJ > 0 ? somaVJ / nVJ : float.NaN):F2} m/s fps={(Time.frameCount - fr0) / Mathf.Max(0.01f, Time.realtimeSinceStartup - tReal0):F0} " +\n    $"MAO_NA_PUXADA=')
rep('foto=fotos/t04_{rot}.png', 'foto=fotos/t04_r2_{rot}.png')
io.open(RS + "t04_prova2.cs", "w", encoding="utf-8").write(s)
print("OK t04_prova2.cs")

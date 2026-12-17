# t30 rodada 2: gera tools/ue/rs/t30_prova2.cs a partir do t30_prova.cs (trocas exatas; falha se algum trecho não bater).
# Na Fase B o diálogo do Digo ("Esse é o Marreco") estava aberto: o nome novo some em conversa (LayoutHud.cs:154, como pedido no
# desenho), então todas as medidas saíram com "alfa 0,00" e as fotos não mostram o nome. Mudanças: fecha o diálogo no início e
# antes de cada medida; só mede com o nome visível (alfa >= 0,9; espera até 4 s); anota o alfa no resumo; saída prova2_resumo.txt,
# medida2_*.txt e fotos/t30_r2_*.png.
import io, sys
RS = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
s = io.open(RS + "t30_prova.cs", encoding="utf-8").read()
def rep(a, b, n=1):
    global s
    if s.count(a) != n: print("FALHA", s.count(a), a[:80]); sys.exit(1)
    s = s.replace(a, b)
rep('// 12/11/2026 t30 — PROVA', '// t30_prova2 (12/11 Fase B, rodada 2): fecha o diálogo e só mede com o nome visível (alfa >= 0,9). Saída prova2_resumo.txt.\n// 12/11/2026 t30 — PROVA')
rep('PASTA + "prova_resumo.txt"', 'PASTA + "prova2_resumo.txt"', 3)
rep('PASTA + "medida_" + foto', 'PASTA + "medida2_" + foto')
rep('foto = $"t30_depois_{p.w}x{p.h}_{p.zona}";', 'foto = $"t30_r2_{p.w}x{p.h}_{p.zona}";')
rep('    i = 0; fase = -1; resumo = new System.Text.StringBuilder(); t0 = EditorApplication.timeSinceStartup;\n',
    '    i = 0; fase = -1; resumo = new System.Text.StringBuilder(); t0 = EditorApplication.timeSinceStartup;\n'
    '    resumo.AppendLine("rodada 2: diálogo aberto no início=" + FecharDialogo());\n')
rep('    if (fase == 2 && dt > 1.6) {\n',
    '    if (fase == 2 && PipaVerse.Demo.Dialogo.EmConversa) FecharDialogo();\n'
    '    if (fase == 2 && dt > 1.6 && (Alfa() >= 0.9f || dt > 4.0)) {\n'
    '      resumo.AppendLine($"  alfa do nome na medida = {Alfa():F2} (EmConversa={PipaVerse.Demo.Dialogo.EmConversa})" + (Alfa() < 0.9f ? " → MEDIDA INVÁLIDA (nome invisível)" : ""));\n')
rep('  static Rect R(RectTransform rt)',
    '  static bool FecharDialogo() {\n'
    '    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg == null) return false;\n'
    '    var d = typeof(PipaVerse.Jogo).GetField("dialogo", F)?.GetValue(jg) as PipaVerse.Demo.Dialogo;\n'
    '    bool a = d != null && d.Ativo; if (a) d.Cancelar(); return a; }\n'
    '  static float Alfa() {\n'
    '    var tipo = System.Type.GetType("PipaVerse.GTA4.NomeAreaHud, Assembly-CSharp"); var m = tipo?.GetMethod("Medir", F);\n'
    '    var txt = m != null ? (string)m.Invoke(null, null) : ""; var mm = System.Text.RegularExpressions.Regex.Match(txt, @"alfa ([0-9]+[,.][0-9]+)");\n'
    '    return mm.Success ? float.Parse(mm.Groups[1].Value.Replace(",", "."), System.Globalization.CultureInfo.InvariantCulture) : -1f; }\n'
    '  static Rect R(RectTransform rt)')
io.open(RS + "t30_prova2.cs", "w", encoding="utf-8").write(s)
print("OK t30_prova2.cs")

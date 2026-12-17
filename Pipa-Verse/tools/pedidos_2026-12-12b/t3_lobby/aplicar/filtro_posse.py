"""T3 (12/12/2026): filtro de posse no CriacaoGenies — edição mínima, aplicada NO ARQUIVO DO DISCO (depois da T5, com a trava
tools/pedidos_2026-12-12b/travas/CriacaoGenies.cs). Uso: python filtro_posse.py <CriacaoGenies.cs>. Não mexe em mais nada."""
import sys
p = sys.argv[1]
b = open(p, 'rb').read()
crlf = b'\r\n' in b
s = b.decode('utf-8').replace('\r\n', '\n')
if 'filtroPosse' in s:
    print('ja aplicado'); sys.exit(0)
velho = ("        IEnumerable<EntradaCatalogo> PecasDaGrade(CatalogoAvatar cat, string categoria) =>\n"
         "            cat == null ? Enumerable.Empty<EntradaCatalogo>() : cat.Lista(TipoPeca.Roupa, categoria).Where(NaAbaPublico);\n")
novo = ("        IEnumerable<EntradaCatalogo> PecasDaGrade(CatalogoAvatar cat, string categoria) =>\n"
        "            cat == null ? Enumerable.Empty<EntradaCatalogo>() : cat.Lista(TipoPeca.Roupa, categoria).Where(NaAbaPublico)\n"
        "                .Where(e => filtroPosse == null || filtroPosse(e));   // 12/12/2026 (T3): no lobby, só grátis + bag + o que já veste\n"
        "\n"
        "        /// <summary>12/12/2026 (T3, lobby online): peças que o jogador pode vestir (null = todas, como antes).</summary>\n"
        "        public System.Func<EntradaCatalogo, bool> filtroPosse;\n")
if s.count(velho) != 1:
    print('PecasDaGrade mudou: conferir a mao'); sys.exit(1)
s = s.replace(velho, novo)
if crlf: s = s.replace('\n', '\r\n')
open(p, 'wb').write(s.encode('utf-8'))
print('aplicado')

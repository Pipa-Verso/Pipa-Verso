"""06/12/2026 (Eduardo: analisar todos os logs da compilação para achar anomalias). Agrupa as mensagens do log do Unity por TIPO
(números, nomes entre aspas e caminhos viram marcadores), descarta linhas de pilha e de progresso, e lista cada tipo com a contagem
e um exemplo. Uso: python resumir_log.py <log> <saida.txt>"""
import re, sys, collections
src, out = sys.argv[1], sys.argv[2]
PILHA = re.compile(r'^(UnityEngine\.|UnityEditor\.|System\.|PipaVerse\.|\(Filename|  at |\[\d+/\d+|#\d+ |0x[0-9A-F]+ |\s*$|Unloading|Loaded scene|Opening scene|Start importing|Asset Pipeline Refresh|Refreshing native|Shader warmup|Done \(|Mono:|Begin MonoManager|- Finished|- Completed|Reloading assemblies|Total: |Native extension|\s*Pass .* finished in|\s*Serialized binary data for shader|\s*Compiling shader)')
CHAVE = re.compile(r'(warning|error|exception|failed|falh|não |nao |missing|invalid|cannot|could not|not found|degenerate|null|leak|obsolete|deprecated|too many|exceed|skipp|duplicate|conflict|timeout|crash|assert)', re.I)
def norm(l):
    l = re.sub(r'"[^"]*"', '"…"', l); l = re.sub(r"'[^']*'", "'…'", l)
    l = re.sub(r'(?:[A-Za-z]:)?(?:[/\][\w.\-]+){2,}', '<caminho>', l); l = re.sub(r'Assets/[^\s,;:)]*', '<asset>', l)
    l = re.sub(r'\b[0-9a-f]{16,}\b', '<hash>', l); l = re.sub(r'-?\d+([.,]\d+)?', 'N', l)
    return l.strip()[:220]
c = collections.Counter(); ex = {}
for linha in open(src, encoding='utf-8', errors='ignore'):
    linha = linha.rstrip('\n')
    if PILHA.match(linha) or not CHAVE.search(linha): continue
    k = norm(linha); c[k] += 1; ex.setdefault(k, linha[:400])
with open(out, 'w', encoding='utf-8') as f:
    f.write(f'{src}\n{sum(c.values())} linhas suspeitas em {len(c)} tipos\n\n')
    for k, n in c.most_common():
        f.write(f'{n:7d} | {k}\n        ex: {ex[k]}\n')
print(f'{sum(c.values())} linhas em {len(c)} tipos -> {out}')

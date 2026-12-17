# Mapa de dependências: símbolos definidos nos arquivos que vão sair e quem de fora os usa (só leitura).
import os, re, sys
S = sys.argv[1]
SAI = [l.strip() for l in open(sys.argv[2], encoding='utf-8') if l.strip() and not l.startswith('#')]
todos = []
for r, d, fs in os.walk(S):
    for f in fs:
        if f.endswith('.cs'): todos.append(os.path.relpath(os.path.join(r, f), S).replace('\\', '/'))
sai = set(SAI)
def strip(t):
    t = re.sub(r'/\*.*?\*/', '', t, flags=re.S)
    t = re.sub(r'//[^\n]*', '', t)
    return t
decl = re.compile(r'^\s*(?:(?:public|private|protected|internal|static|readonly|const|override|virtual|async|partial|sealed|abstract|new|event)\s+)*[\w<>\[\],.? ]+?\s+(\w+)\s*(?:\(|=|;|\{|=>)', re.M)
cls = re.compile(r'\b(?:class|struct|enum|interface)\s+(\w+)')
texto = {f: strip(open(os.path.join(S, f), encoding='utf-8-sig', errors='ignore').read()) for f in todos}
simb = {}
for f in SAI:
    if f not in texto: print('NAO EXISTE', f); continue
    t = texto[f]
    ns = set(cls.findall(t))
    for m in decl.finditer(t):
        n = m.group(1)
        if n in ('if','for','while','return','new','var','foreach','switch','using','catch','get','set','else','base','this','yield','await','lock') : continue
        ns.add(n)
    for n in ns:
        if len(n) < 4: continue
        simb.setdefault(n, set()).add(f)
# símbolos também definidos fora (homônimos) são ignorados
fora = [f for f in todos if f not in sai]
defs_fora = set()
for f in fora:
    t = texto[f]
    defs_fora |= set(cls.findall(t)); defs_fora |= set(m.group(1) for m in decl.finditer(t))
res = {}
for n, origem in simb.items():
    if n in defs_fora: continue
    rx = re.compile(r'\b' + re.escape(n) + r'\b')
    for f in fora:
        for i, l in enumerate(texto[f].split('\n')):
            if rx.search(l): res.setdefault(f, []).append((n, ','.join(sorted(origem)), i + 1))
for f in sorted(res):
    print('==', f)
    vistos = {}
    for n, o, i in res[f]: vistos.setdefault((n, o), []).append(i)
    for (n, o), ls in sorted(vistos.items()): print(f'   {n}  [{o}]  linhas~{ls[:6]}')

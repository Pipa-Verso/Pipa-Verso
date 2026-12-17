# 11/11/2026 tarefa 4: Pipa.Engatar(..., forcar) — aplicado sobre a versão ATUAL (mescla com o que outro agente pôs)
import io, os, sys
base = os.path.dirname(os.path.abspath(__file__))
src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(base, 'antes', 'Pipa.cs')
dst = sys.argv[2] if len(sys.argv) > 2 else os.path.join(base, 'novo', 'Pipa.cs')
s = io.open(src, encoding='utf-8').read()
def rep(a, b):
    global s
    n = s.count(a)
    if n != 1: sys.exit('trecho achado %d vezes: %r' % (n, a[:80]))
    s = s.replace(a, b)
rep("""        public bool Engatar(Pipa cima, float fracaoCima)
        {""", """        /// <param name="forcar">11/11/2026 (tarefa 4): cruzamento que tem que terminar em corte — a dobra grande também prende (a sobra é
        /// recolhida devagar, a pipa é puxada para o nó); só não prende com a pipa a menos de 2 m do nó.</param>
        public bool Engatar(Pipa cima, float fracaoCima, bool forcar = false)
        {""")
rep("""            if (dobrada - ateNo < 2f || sobra > SOBRA_MAX_ENGATE) { EngateEm = null; return false; }""",
    """            if (dobrada - ateNo < 2f || (!forcar && sobra > SOBRA_MAX_ENGATE)) { EngateEm = null; return false; }""")
io.open(dst, 'w', encoding='utf-8', newline=chr(13) + chr(10)).write(s)
print('ok')

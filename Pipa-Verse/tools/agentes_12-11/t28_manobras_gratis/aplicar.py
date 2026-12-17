# t28: aplica as edicoes minimas (le do disco na hora, preserva BOM e fim de linha).
# Uso: python aplicar.py <pasta Scripts> [--seco]
import sys, os, io
S = sys.argv[1]; seco = '--seco' in sys.argv

def troca(rel, pares):
    p = os.path.join(S, rel)
    raw = io.open(p, 'rb').read(); bom = raw[:3] == b'\xef\xbb\xbf'
    t = io.open(p, encoding='utf-8-sig', newline='').read()
    for a, b, n in pares:
        c = t.count(a)
        if c != n and '\n' in a:
            a2, b2 = a.replace('\n', '\r\n'), b.replace('\n', '\r\n')
            if t.count(a2) == n: a, b, c = a2, b2, n
        if c != n: raise SystemExit(f'{rel}: esperava {n}x, achou {c}x: {a[:70]!r}')
        t = t.replace(a, b)
    if not seco: io.open(p, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(t)
    print('ok', rel)

def preco(T, v):
    a = (f'        public static int Preco({T} {v}, Manobra m, out bool rubis)\n'
         f'        {{\n            rubis = m.categoria == "lendaria";')
    b = (f'        /// <summary>Preço que vale na loja: 0 enquanto ManobrasGratis.Gratis (12/11/2026); senão o original.</summary>\n'
         f'        public static int Preco({T} {v}, Manobra m, out bool rubis) => ManobrasGratis.Aplicar(PrecoOriginal({v}, m, out rubis), ref rubis);\n\n'
         f'        /// <summary>Preço original da manobra (guardado para quando voltar a cobrar).</summary>\n'
         f'        public static int PrecoOriginal({T} {v}, Manobra m, out bool rubis)\n'
         f'        {{\n            rubis = m.categoria == "lendaria";')
    return (a, b, 1)

troca('Historia/Bicicletaria.cs', [preco('EstadoBike', 'b')])
troca('Historia/LojaSkate.cs', [preco('EstadoSkate', 's')])
troca('Historia/ManobrasPipa.cs', [preco('EstadoPipaManobras', 's')])

EST_A = 'estadoSel.text = pode ? (r ? $"{p} Reelo Rubi" : $"{p} Reelo Coins") : porque; estadoSel.color = pode ? Pv.Laranja : Pv.Vermelho;'
EST_B = 'estadoSel.text = pode ? (p == 0 ? "Grátis" : r ? $"{p} Reelo Rubi" : $"{p} Reelo Coins") : porque; estadoSel.color = pode ? (p == 0 ? Pv.VerdeTexto : Pv.Laranja) : Pv.Vermelho;'
BT_A = 'Botao1(r ? $"Comprar por {p} Rubis" : $"Comprar por {p} RC", r ? Pv.Azul : Pv.Laranja, pode,'
BT_B = 'Botao1(p == 0 ? "Pegar grátis" : r ? $"Comprar por {p} Rubis" : $"Comprar por {p} RC", p == 0 ? Pv.Verde : r ? Pv.Azul : Pv.Laranja, pode,'
SOM_A = 'estado.reeloCoins = c; estado.reeloRubis = rb; PipaVerse.Audio.SonsCidade.Moedas();\n                    return (true, m);'
SOM_B = 'estado.reeloCoins = c; estado.reeloRubis = rb; if (p > 0) PipaVerse.Audio.SonsCidade.Moedas();\n                    return (true, m);'
def bloco(X, st):
    pre = f'bool pode = {X}.PodeComprar({st}, mb, estado.reeloCoins, estado.reeloRubis, out var porque);\n                '
    com = f'if (!{X}.Comprar({st}, mb, ref c, ref rb, out var m)) return (false, m);\n                    '
    return [(pre + EST_A + '\n                ' + BT_A, pre + EST_B + '\n                ' + BT_B, 1), (com + SOM_A, com + SOM_B, 1)]
troca('Demo/InventarioRodas.cs', bloco('Bike', 'Bk') + bloco('SkateLoja', 'Sk'))
troca('Demo/InventarioManobrasPipa.cs', bloco('PipaManobras', 'Pm'))

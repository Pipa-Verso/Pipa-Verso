# t03: edição mínima (substituições exatas) em Pedalar.cs e AjustesBike.cs, relidos do disco na hora; mantém BOM e fim de linha
import sys, io
DESFAZ = "--desfazer" in sys.argv
args = [a for a in sys.argv[1:] if a != "--desfazer"]
S = args[0] if args else "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t03_re_bike/"
CRLF, LF = "\r\n", "\n"

def edit(path, old, new):
    t = io.open(path, encoding="utf-8", newline="").read()
    def fl(x):
        x = x.replace(CRLF, LF)
        return x.replace(LF, CRLF) if CRLF in t else x
    old, new = fl(old), fl(new)
    if (not DESFAZ and new in t) or (DESFAZ and new not in t): print("ja feito:", path); return
    if DESFAZ: old, new = new, old
    assert t.count(old) == 1, ("nao achei 1x", path, t.count(old))
    io.open(path, "w", encoding="utf-8", newline="").write(t.replace(old, new))
    print("ok", path)

add = io.open(D + "novo_ajustes.txt", encoding="utf-8").read().rstrip("\n")
old_a = "        public float taxaInclinar = 120f;"
edit(S + "Bike/AjustesBike.cs", old_a, old_a + add)
old1 = ": fr < -0.1f ? (v > 0.05f ? 0f : -velRe) : 0f;"
new1 = ": fr < -0.1f ? (v > 0.05f ? 0f : -aj.velRe) : 0f;"
old2 = 'float taxa = descendo ? aj.freiaDescer : fr > 0.1f ? acelera * Mp("coroa") : fr < -0.1f ? freia : solta;'
new2 = ('// 12/11/2026 (t03, Eduardo: arrancada, ré e freio "muito devagar"): taxas do AjustesBike — arranca a aj.aceleraArrancada até a'
        ' velocidade normal e a aj.aceleraAlta acima; S (ou W andando de ré) freia a aj.freia; a ré acelera a aj.aceleraRe até aj.velRe' + LF +
        '            float taxa = descendo ? aj.freiaDescer : fr > 0.1f ? (v < -0.05f ? aj.freia : (v < velNormal ? aj.aceleraArrancada : aj.aceleraAlta) * Mp("coroa"))' + LF +
        '                : fr < -0.1f ? (v > 0.05f ? aj.freia : aj.aceleraRe) : solta;')
edit(S + "Pedalar.cs", old1, new1)
edit(S + "Pedalar.cs", old2, new2)

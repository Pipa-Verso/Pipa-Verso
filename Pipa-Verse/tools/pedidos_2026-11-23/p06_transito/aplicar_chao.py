# P06 (24/11/2026), item 9 do Eduardo ("física única"): o chão dos carros do trânsito passa a usar a MESMA definição de chão do
# mundo (ChaoMundo.Mascara, do P09, commit fe025aeaa) e entra no censo ChaoMundo.Raios. Não muda a regra do TrafegoCidade.ChaoReal
# (o piso mais perto da altura da faixa, ±0,8 m — o ChaoMundo.Medir devolve o MAIS ALTO e pegaria topo de mureta/viaduto: 1,57 m no
# ar em 08/10), nem a suspensão/rodas (alturaRoda, VeiculoRodas), nem o número de raios (2 por carro, os mesmos de hoje).
# Uso:  python -I aplicar_chao.py <TrafegoCidade.cs> [--desfazer] [--ensaio]
import io, sys

ANTES = "            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.8f, Vector3.down, raios, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);"
DEPOIS = ("            // 24/11/2026 (P06, item 9 \"física única\"): a mesma máscara de chão do mundo (ChaoMundo, P09); regra e raios iguais\n"
          "            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.8f, Vector3.down, raios, 1.6f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore); ChaoMundo.Raios++;")

def main():
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    if len(a) != 1: sys.exit("uso: aplicar_chao.py <TrafegoCidade.cs> [--desfazer] [--ensaio]")
    p = a[0]; desfazer = "--desfazer" in sys.argv; ensaio = "--ensaio" in sys.argv
    raw = io.open(p, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; crlf = b"\r\n" in raw
    s = raw.decode("utf-8-sig").replace("\r\n", "\n")
    de, para = (DEPOIS, ANTES) if desfazer else (ANTES, DEPOIS)
    if s.count(para) == 1 and s.count(de) == 0: print("já está assim: nada a fazer"); return
    n = s.count(de)
    if n != 1: sys.exit(f"ÂNCORA encontrada {n} vezes (esperado 1): nada gravado")
    s = s.replace(de, para)
    if ensaio: print("ensaio ok: âncora única, nada gravado"); return
    if crlf: s = s.replace("\n", "\r\n")
    io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(s)
    print(("desfeito" if desfazer else "aplicado") + f" em {p}")

main()

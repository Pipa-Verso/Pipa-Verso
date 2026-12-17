# 11/11/2026 (tarefa 1): troca SÓ a linha do H no Jogo.cs (bytes intactos: BOM, CRLF e o resto do arquivo de outros agentes)
import sys
p = sys.argv[1]
d = open(p, 'rb').read()
velho = b"            if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.H)) hud.AlternarAjuda();"
novo = "            AtualizarInstrucaoLoja();   // 11/11/2026 (tarefa 1): H dentro da loja = cartão \"como comprar\"; fora = ajuda de controles (JogoInstrucaoLoja.cs)".encode('utf-8')
n = d.count(velho)
if n != 1:
    print("ABORTA: linha do H encontrada %d vezes" % n); sys.exit(1)
open(p, 'wb').write(d.replace(velho, novo))
print("ok: 1 linha trocada")

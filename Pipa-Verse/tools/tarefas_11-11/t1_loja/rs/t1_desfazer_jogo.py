import sys
p = sys.argv[1]; d = open(p, 'rb').read()
novo = "            AtualizarInstrucaoLoja();   // 11/11/2026 (tarefa 1): H dentro da loja = cartão \"como comprar\"; fora = ajuda de controles (JogoInstrucaoLoja.cs)".encode('utf-8')
velho = b"            if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.H)) hud.AlternarAjuda();"
if d.count(novo) != 1: print("nada a desfazer"); sys.exit(0)
open(p, 'wb').write(d.replace(novo, velho)); print("desfeito")

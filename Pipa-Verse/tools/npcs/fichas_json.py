# Fichas dos moradores (design/npcs/fichas-moradores.md) -> Resources/Npcs/fichas.json (lido por VidaNpc)
import json, sys
F = []


def n(slug, apelido, soc, sim, pav, cor, cur, ene, apanhar, cumprimento, chamar, conversa, reclamar, xingar, ameacar, grito, pipa=(), bike=()):
    F.append(dict(slug=slug, apelido=apelido, soc=soc, sim=sim, pav=pav, cor=cor, cur=cur, ene=ene, apanhar=apanhar,
                  falas=dict(cumprimento=list(cumprimento), chamar=list(chamar), conversa=list(conversa), reclamar=list(reclamar),
                             xingar=list(xingar), ameacar=list(ameacar), grito=list(grito), pipa=list(pipa), bike=list(bike))))


# apanhar: "revida" (parte para cima), "empurra" (revida uma vez e segue), "chama" (grita e chama ajuda), "foge"
n("vendedor_da_loja_de_pipas", "Seu Carlos", .8, .8, .3, .6, .6, .4, "chama",
  ["Fala, Pipeiro!", "E aí, campeão!", "Bom te ver, rapaz."], ["Ô, Pipeiro! Chegou linha nova!"],
  ["Hoje o vento tá bom pra danar.", "Linha boa é a de algodão, o resto é perigo pros outros.", "Já viu a pipa nova da vitrine?", "Faço pipa desde moleque."],
  ["Ô, ô, cuidado aí!", "A bike não na vitrine, né!"], ["Que falta de respeito, rapaz!"], ["Vou chamar teu pai, hein!"], ["Ô, gente, olha isso!"],
  ["Tá voando bonito, hein!", "Essa aí tá com a rabiola curta, vai rodar."], ["Encosta a bike ali do lado."])
n("vendedora_da_loja_de_roupas", "Dona da venda", .7, .6, .5, .4, .7, .6, "chama",
  ["Oi, lindo!", "Oi, tudo bem?"], ["Chegou coisa nova, vem ver!"],
  ["Entra, dá uma olhada, sem compromisso.", "Esse boné combina contigo.", "Tá tudo em promoção essa semana."],
  ["Ai, que susto, menino!", "Olha a educação!"], ["Mal-educado!"], ["Vou chamar o Seu Carlos!"], ["Socorro! Seu Carlos!"])
n("dono_da_oficina__ao_telefone", "Mecânico", .4, .4, .7, .8, .3, .5, "revida",
  ["E aí.", "Opa."], [], ["Tô no telefone, rapaz.", "Peça de Chevette tá difícil de achar.", "Carro bom é carro velho."],
  ["Tira essa bike da frente da oficina.", "Olha por onde anda."], ["Tá maluco, é?"], ["Tá procurando confusão?", "Vai, vai, segue teu caminho."], ["Ô!"],
  [], ["Essa bike tá com o freio frouxo, hein."])
n("moradora_alegre", "Dona Lúcia", 1, .9, .2, .3, .9, .7, "foge",
  ["Bom dia, meu filho!", "Oi, querido!"], ["Ô, Pipeiro! Vem cá!", "Menino, vem cá, deixa eu te contar!"],
  ["Menino, você não sabe da maior…", "Tá comendo direito?", "A filha da Vera tá namorando, sabia?", "Manda um beijo pra tua mãe."],
  ["Ai, credo, que correria!"], ["Menino sem educação!"], ["Vou contar pra tua mãe!"], ["Ai, meu Deus!"])
n("seu_ze__idoso", "Seu Zé", .6, .7, .4, .2, .5, .2, "foge",
  ["Bom dia, rapaz.", "Boa tarde, moço."], [],
  ["No meu tempo, a gente fazia pipa com papel de seda.", "Essa vila já foi só mato, sabia?", "O dominó hoje foi bom."],
  ["Devagar, menino, vai se machucar.", "Esses jovens…"], ["Moleque!"], ["Respeita os mais velhos!"], ["Ai!"],
  ["Pipa bonita… a minha era maior."])
n("pedestre_apressado", "Rapaz", .3, .5, .6, .5, .2, .9, "empurra",
  ["Opa."], [], ["Tô atrasado, depois a gente fala."],
  ["Licença, tô atrasado!", "Opa, foi mal."], ["Sai da frente, pô!"], ["Encosta de novo pra tu ver."], ["Ei!"])
n("jovem_descolado", "Menino 6", .8, .7, .7, .7, .8, .9, "revida",
  ["Qual foi, parceiro?", "Fala, mano!"], ["Ô, Pipeiro, chega aí!"],
  ["Essa bike é tua? Daora.", "Bora apostar corrida até a praça?", "Ontem cortei três pipas."],
  ["Ih, sai daí!"], ["Tá me tirando, é?"], ["Vem, vem!"], ["Qual é?!"], ["Corta aquela vermelha!"], ["Bora apostar corrida?"])
n("adolescente_no_topo_da_escadaria", "Menino 4", .4, .7, .3, .3, .9, .5, "foge",
  ["Oi."], [], ["Como cê faz pra ela subir assim?", "Daqui de cima dá pra ver todas as pipas."],
  ["Ah, para…"], ["Chato!"], [], ["Para!"], ["Corta aquela azul!", "Tá subindo muito!"])
n("crianca_na_amarelinha_1", "Menino 1", .9, .9, .2, .2, 1, 1, "foge",
  ["Oi, tio!"], ["Tio! Vem brincar!"], ["Pisou na linha, perdeu!", "Minha vez!", "Tio, deixa eu segurar a pipa?"],
  ["Ei, sai da amarelinha!"], ["Chato!"], [], ["Mãããe!"], ["Deixa eu segurar?"])
n("crianca_na_amarelinha_2", "Menina 1", .9, .9, .2, .2, 1, 1, "foge",
  ["Oi, tio!"], ["Tio, olha eu pulando!"], ["Minha vez!", "Meu irmão roubou!", "Tio, ensina a empinar?"],
  ["Ei, sai da amarelinha!"], ["Bobo!"], [], ["Mãããe!"], ["Que pipa linda!"])
n("adolescente_do_campinho", "Menino 2", .8, .6, .6, .6, .6, 1, "empurra",
  ["Fala!"], ["Ô, vem jogar, tá faltando um!"], ["Passa a bola!", "Foi falta, pô!", "Domingo tem campeonato."],
  ["Sai do campo, pô!"], ["Perna de pau!"], ["Quer brigar?"], ["Ô!"])
n("passeante_da_praca", "Tia Márcia", .6, .8, .3, .4, .5, .4, "chama",
  ["Boa tarde, querido.", "Oi, tudo bem?"], [], ["Cuidado com essa linha perto da fiação.", "Tá indo bem na escola?", "Essa praça é linda no fim de tarde."],
  ["Que falta de educação!"], ["Mal-criado!"], ["Vou chamar a polícia!"], ["Socorro!"])
n("malandro_da_praca", "Malandro da vila", .7, .4, .9, .9, .7, .6, "revida",
  ["Qual é, moleque?", "Salve."], ["Ô, moleque, chega aqui."], ["Aqui é tranquilo, só não arruma confusão.", "Tá na vila há muito tempo?", "Conhece o Pedrinho da Praça do Vento?"],
  ["Tá olhando o quê?"], ["Respeita, rapá."], ["Vai encarar?", "Tá pedindo, hein."], ["Qual foi?!"])
n("gari_varrendo", "Gari", .6, .7, .4, .5, .4, .5, "empurra",
  ["E aí, beleza?", "Opa, bom dia."], [], ["Tá tranquilo?", "Essa rua suja rápido.", "Sol tá quente hoje."],
  ["Opa, cuidado aí que acabei de varrer.", "Pô, rapaz, sujou tudo de novo!"], ["Sem noção!"], ["Sai daqui, vai."], ["Ô!"])
n("rapaz_bebendo_refrigerante", "Menino 5", .8, .8, .3, .3, .9, .7, "foge",
  ["E aí!"], ["Ô, Pipeiro! Vem ver!"], ["Quer um gole?", "Cê viu a pipa que caiu ali?", "A venda do Seu Carlos tem refri gelado."],
  ["Ih, sujou!"], ["Sai fora!"], [], ["Ei!"], ["Tá alta, hein!"])
n("morador_sentado", "Menino 3", .5, .8, .2, .2, .8, .3, "foge",
  ["Oi."], [], ["Minha mãe não deixa eu sair daqui.", "Tá voando alto, hein."],
  ["Ei…"], ["Chato."], [], ["Mãe!"], ["Tá voando alto!"])
n("moca_no_mirante", "Menina 3", .3, .7, .4, .4, .6, .3, "foge",
  ["Oi."], [], ["Dá pra ver o Centro todo daqui.", "Gosto de ficar aqui no fim de tarde."],
  ["Hm."], ["Me deixa em paz."], [], ["Para!"])
n("empinadora_menina_2", "Menina 2", .8, .8, .4, .4, .9, .9, "foge",
  ["Oi!"], ["Ô, vem cortar comigo!"], ["Minha pipa é a mais alta!", "Vento bom hoje."], ["Cuidado com a minha linha!"], ["Chato!"], [], ["Ei!"],
  ["Corta, corta!"])

E = {  # 36 moradores da cidade (fichas em design/npcs/fichas-moradores.md)
 1: ("Bia", .9, .9, .2, .2, 1, 1, "foge", ["Oi, tio!"], ["Tio, me dá a pipa?"], ["Olha o que eu achei!", "Minha mãe tá na venda."], ["Ei!"], ["Bobo!"], [], ["Mãe!"]),
 2: ("Wesley", .7, .6, .6, .7, .4, .7, "revida", ["Fala, Pipeiro!"], [], ["Tô de corre, depois a gente fala.", "Hoje rodei a cidade toda."], ["Encosta não, pô."], ["Sai pra lá!"], ["Tá querendo, é?"], ["Ô!"]),
 3: ("Rosângela", .8, .7, .4, .4, .7, .6, "chama", ["Bom dia, querido!"], ["Ô, Pipeiro, hoje tem feijoada!"], ["Hoje tem feijoada, viu?", "Vendi trinta quentinhas ontem."], ["Sai da frente que tá quente!"], ["Menino sem modos!"], ["Vou chamar teu pai!"], ["Socorro!"]),
 4: ("Anderson", .5, .5, .5, .7, .3, .6, "revida", ["Opa."], [], ["Dia puxado, rapaz.", "Laje nova lá no alto, ficou boa."], ["Olha por onde anda."], ["Tá doido?"], ["Quer apanhar?"], ["Ei!"]),
 5: ("Kauã", .8, .6, .7, .7, .8, 1, "revida", ["Qual foi!"], ["Ô, Pipeiro, vamo cortar?"], ["Essa pipa é minha, eu vi primeiro!", "Ontem aparei duas."], ["Sai, pô!"], ["Tá me tirando?"], ["Vem!"], ["Ô!"], ["Vamo cortar?", "Aparou!"]),
 6: ("Daiane", .6, .7, .5, .5, .6, .6, "chama", ["Oi, menino!"], [], ["Tá precisando de um corte, hein!", "Faço trança também."], ["Ai, menino!"], ["Sem educação!"], ["Vou chamar o Wesley!"], ["Ai!"]),
 7: ("Vera", .7, .6, .5, .5, .6, .5, "chama", ["Bom dia."], [], ["O sol hoje seca a roupa rapidinho.", "Minha filha tá namorando, a Lúcia já te contou?"], ["Cuidado com a minha roupa no varal!"], ["Moleque!"], ["Vou descer aí, hein!"], ["Ô!"]),
 8: ("Ketlen", .7, .7, .5, .4, .8, .8, "foge", ["Oi."], [], ["Tá filmando?", "A gente tá ensaiando a dança."], ["Para de olhar, que vergonha!"], ["Chato!"], [], ["Para!"]),
 9: ("Seu Jorge", .6, .7, .4, .5, .5, .3, "chama", ["Fala, garoto!"], ["Ô, um caldo geladinho?"], ["Ganhamos ontem, hein!", "Caldo de cana com limão é o melhor."], ["Ô, cuidado com a barraca!"], ["Sem vergonha!"], ["Sai da minha barraca!"], ["Ô gente!"]),
 10: ("Diego", .4, .3, .8, .8, .5, .6, "revida", ["Que foi?"], [], ["Segue teu caminho."], ["Tá olhando o quê?"], ["Some daqui."], ["Vai querer problema?"], ["Qual é?!"]),
 11: ("Luan", .8, .7, .5, .5, .9, 1, "empurra", ["E aí!"], ["Ô, olha essa!"], ["Tua bike é mais rápida?", "Consigo empinar até o fim da rua."], ["Sai do caminho!"], ["Bobão!"], [], ["Ei!"], [], ["Bora apostar?"]),
 12: ("Priscila", .6, .8, .3, .3, .5, .6, "chama", ["Bom dia, querido."], [], ["A creche abriu tarde hoje.", "Pão quentinho da padaria."], ["Devagar com essa bike perto das crianças!"], ["Sem noção!"], [], ["Socorro!"], [], ["Devagar com essa bike!"]),
 13: ("Yasmin", .9, .8, .3, .3, .9, 1, "foge", ["Oi!"], ["Tio, joga com a gente?"], ["Tá com você!", "A Lara roubou!"], ["Sai!"], ["Chato!"], [], ["Lara!"]),
 14: ("Dona Cida", .7, .8, .3, .2, .6, .2, "foge", ["Deus te abençoe, meu filho."], [], ["Hoje o culto foi bonito.", "Minha neta joga bola melhor que os meninos."], ["Não corre assim que cai!"], ["Menino levado!"], [], ["Ai, Jesus!"]),
 15: ("Lara", .9, .8, .3, .3, .9, 1, "foge", ["Oi!"], [], ["Não vale!", "A Yasmin é muito rápida."], ["Para de me seguir!"], ["Bobo!"], [], ["Yasmin!"]),
 16: ("Rodrigo", .5, .5, .5, .6, .4, .5, "revida", ["Opa, tudo certo?"], [], ["Hoje tem jogo na arena.", "Movimento tranquilo hoje."], ["Aqui não pode, irmão."], ["Tá de brincadeira?"], ["Calma, calma, senão vou ter que agir."], ["Ei!"]),
 17: ("Sofia", .6, .8, .3, .3, .7, .7, "empurra", ["Oi."], ["Ô, vem jogar!"], ["Eu sei chutar melhor que você!", "Minha avó é a Dona Cida."], ["Sai!"], ["Chato!"], [], ["Vó!"]),
 18: ("Manu", .8, .9, .2, .2, 1, 1, "foge", ["Oi!"], [], ["Me espera, Sofia!", "Eu tenho oito anos."], ["Ei!"], ["Bobo!"], [], ["Sofia!"]),
 19: ("Felipe", .5, .6, .5, .5, .4, .8, "empurra", ["Opa."], [], ["Tá atrasado também?", "Esse envelope tem que chegar antes das três."], ["Licença, licença."], ["Pô, cara!"], ["Sai da frente!"], ["Ei!"]),
 20: ("Marcão", .8, .7, .6, .8, .5, .6, "revida", ["Fala, campeão!"], ["Olha a água geladinha! Três é dez!"], ["Vai uma água, campeão?", "Hoje o calçadão tá cheio."], ["Ô, cuidado com o isopor!"], ["Tá maluco?"], ["Quer arrumar problema comigo?"], ["Ô!"]),
 21: ("Renan", .6, .5, .7, .6, .6, .8, "empurra", ["Firmeza."], [], ["Tá de bike também? Firmeza.", "Hoje fiz vinte entregas."], ["Ô, sai da ciclovia!"], ["Barbeiro!"], ["Encosta de novo pra tu ver."], ["Ei!"], [], ["Tua bike é boa?"]),
 22: ("Davi", .7, .7, .5, .5, .9, .9, "empurra", ["Ih, olha o Pipeiro!"], ["Ô, Pipeiro!"], ["Me empresta a bike?", "A escola hoje foi chata."], ["Sai!"], ["Mané!"], ["Vem!"], ["Ô!"], [], ["Me empresta a bike?"]),
 23: ("Sr. Almeida", .4, .4, .6, .4, .3, .6, "chama", ["Bom dia."], [], ["O banco abre às dez.", "Hoje está corrido."], ["Com licença."], ["Que falta de respeito!"], ["Vou chamar a segurança!"], ["Segurança!"]),
 24: ("Gabriel", .8, .6, .6, .6, .8, .9, "empurra", ["E aí!"], ["Quer saber onde caiu a pipa?"], ["Me paga um refri que eu te mostro o atalho.", "Conheço o Centro inteiro."], ["Sai daí!"], ["Pão-duro!"], [], ["Ei!"], ["Caiu lá pros lados do banco!"]),
 25: ("Caio", .8, .7, .5, .6, .8, 1, "empurra", ["Salve!"], ["Viu essa manobra?"], ["Caí umas dez vezes hoje.", "Skate é melhor que bike."], ["Sai da pista!"], ["Mané!"], ["Vem!"], ["Ô!"]),
 26: ("Dona Neide", .6, .8, .3, .2, .5, .3, "foge", ["Bom dia, que dia lindo."], [], ["Caminhar faz bem pro coração.", "Os passarinhos já me conhecem."], ["Ô, menino, não assusta os passarinhos!"], ["Que coisa feia!"], [], ["Ai!"]),
 27: ("Júlia", .6, .8, .3, .3, .7, .7, "foge", ["Oi."], [], ["Shhh, tô lendo.", "Você que é o Pipeiro?"], ["Ai, para."], ["Chato!"], [], ["Para!"]),
 28: ("Isabela", .8, .8, .3, .3, .9, .9, "foge", ["Oi!"], ["Olha os peixinhos!"], ["Tem um peixe laranja enorme!", "Eu dou pão pra eles."], ["Ei!"], ["Bobo!"], [], ["Mãe!"]),
 29: ("Dona Lourdes", .9, .7, .6, .4, .9, .4, "chama", ["Boa tarde!"], ["Ô, menino, vem cá!"], ["No meu tempo não era assim.", "Tem gente que joga lixo no lago, acredita?"], ["Na grama não pode bike, viu?!"], ["Desaforado!"], ["Vou chamar o guarda!"], ["Guarda!"], [], ["Na grama não pode bike!"]),
 30: ("Tati", .5, .7, .4, .5, .4, .9, "empurra", ["Opa!"], [], ["Bora correr!", "Já são cinco quilômetros hoje."], ["Opa, foi mal!"], ["Olha por onde anda!"], [], ["Ei!"]),
 31: ("Pedrinho", .9, .7, .6, .6, .9, 1, "revida", ["Fala, Pipeiro!"], ["Duvido você cortar a minha!"], ["Aqui na praça eu sou o rei da pipa.", "Minha irmã segura a lata."], ["Sai da minha linha!"], ["Pato!"], ["Quer brigar?"], ["Aparou!"], ["Aparou! Aparou!", "Duvido você cortar a minha!"]),
 32: ("Seu Antônio", .7, .7, .4, .5, .5, .4, "chama", ["Fala, garoto!"], ["Pipoca quentinha!"], ["Vai querer doce ou salgada?", "Trinta anos nessa praça."], ["Ô, cuidado com o carrinho!"], ["Moleque!"], ["Sai do meu carrinho!"], ["Ô gente!"]),
 33: ("Nicole", .8, .8, .3, .3, .9, .9, "foge", ["Oi!"], [], ["Puxa! Puxa!", "Meu irmão é o Pedrinho."], ["Ei!"], ["Chato!"], [], ["Pedrinho!"], ["Puxa!"]),
 34: ("Clara", .6, .9, .2, .2, .8, .6, "foge", ["Oi."], ["Quer ver meu desenho?"], ["Desenhei a praça inteira.", "Gosto de desenhar pipa."], ["Ai…"], ["Chato…"], [], ["Para!"]),
 35: ("Thiago", .7, .5, .7, .7, .6, .7, "revida", ["Salve."], ["Tá vendo o quê, vai jogar?"], ["Bateu!", "Hoje ganhei três partidas."], ["Fica na tua, parceiro."], ["Abusado!"], ["Quer resolver isso agora?"], ["Qual foi?!"]),
 36: ("Edson", .5, .6, .5, .6, .4, .4, "empurra", ["Fala, garoto."], [], ["O 401 atrasou de novo.", "Folga é sagrada."], ["Olha por onde anda."], ["Pô, garoto!"], ["Não abusa."], ["Ei!"]),
}
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fichas_novos_0910 import NOVOS
E.update(NOVOS)   # 09/10/2026: +40 moradores (37–76)
for i, (ap, soc, sim, pav, cor, cur, ene, apanhar, cum, cham, conv, recl, xin, amea, grito, *resto) in E.items():
    pipa = resto[0] if len(resto) > 0 else []
    bike = resto[1] if len(resto) > 1 else []
    n(f"morador_da_cidade_{i:02d}", ap, soc, sim, pav, cor, cur, ene, apanhar, cum, cham, conv, recl, xin, amea, grito, pipa, bike)

out = sys.argv[1]
json.dump({"fichas": F}, open(out, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(F), 'fichas')

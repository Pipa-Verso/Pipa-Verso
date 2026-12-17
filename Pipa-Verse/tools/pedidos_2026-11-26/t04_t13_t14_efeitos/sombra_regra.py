# -*- coding: utf-8 -*-
# T04 — espelho EXATO em Python da regra PipaVerse.Mundo.SombraConstrucao.EhConstrucao (novos/SombraConstrucao.cs), para testar
# nos nomes reais da ReeloCity.unity e das cenas de setor (censo_nomes.py). Mudou aqui = mudar lá (as 3 expressões são as mesmas).
import re
F = re.I
SIM = re.compile(r"casa|predio|prédio|pr_dio|torre|edificio|edifício|sobrado|mans[aã]o|build|apartament|residenc|tower|fachada|pf_shop"
                 r"|^lp_|frentepedra_g|guarnicao_g|galp[aã]o|pavilh[aã]o|^hall_(corpo|ala|porta)|^terraco_", F)
NAO = re.compile(r"ramal|(^|_)fios?($|_|\.|\d)|poste|cabo_|l[aâ]mpada|luzled|^luz_|[aá]rvore|palmeira|planta|vaso|borboleta|banco|lixeira"
                 r"|varal|rabiola|fita|camiseta|eletroduto", F)
INTERIOR = re.compile(r"^interior", F)


def eh_construcao(nomes):
    """nomes = [próprio, pai, avô, ...] (a hierarquia ATUAL do objeto). Prédio/casa = o próprio nome não casa NAO e ele ou um pai
    casa SIM; a subida para num pai 'Interior*' (os móveis das salas fechadas não herdam o 'casa' de Interior_casa)."""
    if not nomes or NAO.search(nomes[0] or ""): return False
    for n in nomes:
        n = n or ""
        if INTERIOR.search(n): return False
        if SIM.search(n): return True
    return False

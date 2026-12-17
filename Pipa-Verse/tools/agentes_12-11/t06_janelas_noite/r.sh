#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"; bash rs.sh "$1" "${2:-120}" 2>&1 | python "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t06_janelas_noite/r.py"

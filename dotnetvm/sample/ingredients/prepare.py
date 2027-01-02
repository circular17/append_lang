"""Makes ciqual2025.csv from the official table, in the XLSX format:
https://ciqual.anses.fr/#/cms/telechargement/node/20

    python prepare.py Table_Ciqual_2025_FR_2025_11_03.xlsx

It only chooses columns: the values are written as they are in the table.
"""
import pathlib
import re
import sys
import xml.etree.ElementTree as ET
import zipfile

NS = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'

# name of the column here -> beginning of its title in the table, without spaces
COLUMNS = {
    'code': 'alim_code', 'groupe': 'alim_ssgrp_nom_fr', 'détail': 'alim_ssssgrp_nom_fr', 'nom': 'alim_nom_fr',
    'énergie': 'Energie,RèglementUEN°11692011(kcal', 'protéines': 'Protéines,Nxfacteur', 'fibres': 'Fibres',
    'saturés': 'AGsaturés', 'ala': 'AG18:3c9,c12,c15(n-3)', 'dha': 'AG22:6', 'sel': 'Sel',
    'calcium': 'Calcium', 'cuivre': 'Cuivre', 'fer': 'Fer', 'iode': 'Iode', 'magnésium': 'Magnésium',
    'manganèse': 'Manganèse', 'phosphore': 'Phosphore', 'potassium': 'Potassium', 'sélénium': 'Sélénium',
    'zinc': 'Zinc', 'a': 'ActivitévitaminiqueA', 'rétinol': 'Rétinol', 'd2': 'VitamineD2', 'd3': 'VitamineD3',
    'd': 'VitamineD(', 'e': 'Alpha-tocophérol', 'k1': 'VitamineK1', 'c': 'VitamineC', 'b1': 'VitamineB1ou',
    'b2': 'VitamineB2ou', 'b3': 'VitamineB3ou', 'b5': 'VitamineB5ou', 'b6': 'VitamineB6(',
    'b9': 'VitamineB9ouFolatestotaux,équivalents', 'b12': 'VitamineB12(',
}


def text(element):
    return ''.join(t.text or '' for t in element.iter(NS + 't'))


def read_rows(path):
    with zipfile.ZipFile(path) as archive:
        shared = [text(s) for s in ET.fromstring(archive.read('xl/sharedStrings.xml'))]
        sheet = ET.fromstring(archive.read('xl/worksheets/sheet1.xml'))
    for row in sheet.iter(NS + 'row'):
        values = {}
        for cell in row.iter(NS + 'c'):
            letters = re.match('[A-Z]+', cell.get('r')).group()
            value = cell.find(NS + 'v')
            if value is not None:
                values[letters] = shared[int(value.text)] if cell.get('t') == 's' else value.text
        yield values


rows = read_rows(sys.argv[1])
titles = {letters: re.sub(r'\s', '', title) for letters, title in next(rows).items()}
places = []
for name, start in COLUMNS.items():
    found = [letters for letters, title in titles.items() if title.startswith(start)]
    assert len(found) == 1, (name, found)
    places += found

lines = [';'.join(COLUMNS)]
for row in rows:
    values = [' '.join(row.get(place, '-').split()) for place in places]
    assert not any(';' in value for value in values), values
    lines.append(';'.join(values))
target = pathlib.Path(__file__).with_name('ciqual2025.csv')
target.write_bytes(('\r\n'.join(lines) + '\r\n').encode('utf-8'))
print(len(lines) - 1, 'foods')

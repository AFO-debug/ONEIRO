"""Renders de presentación. Uso: python galeria.py <carpeta> [parte de un nombre de cámara]"""
from exportar import *
CAMARAS = {'plaza': ['Vista general', 'Plaza - a la altura del jugador', 'Plaza - la casa', 'Jardín - precipicio', 'Invernadero - por dentro', 'Patio - entrada', 'Cuarto oscuro - entrada'], 'camino': ['Camino - la llegada', 'Camino - teleobjetivo', 'Iglesia - al salir del laberinto'], 'iglesia': ['Interior - la nave', 'Interior - arena', 'Interior - el sapo']}
if __name__ == '__main__':
    addon_utils.enable('cycles'); d, filtro = sys.argv[1], sys.argv[2:]; os.makedirs(d, exist_ok=True); n = 0
    for clave in CAMARAS:
        if filtro and clave not in filtro: continue
        s = hacer([clave])[clave]
        for c in CAMARAS[clave]:
            antes = s['niebla_densidad']
            if c == 'Vista general': s['niebla_densidad'] = .0042
            renderizar(s, c, os.path.join(d, unicodedata.normalize('NFD', c).encode('ascii', 'ignore').decode().replace(' - ', '-').replace(' ', '_') + '.png'), 1280, 720, 24); s['niebla_densidad'] = antes

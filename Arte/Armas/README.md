# Armas de ONEIRO

`Armas.blend` necesita **Blender 5.1 o más nuevo** y trae las texturas dentro. Cada arma es una colección.

| Arma | Papel | Largo | Triángulos | Partes que se mueven |
|---|---|---|---|---|
| **Las Podadoras** (`Tijeras`) | Cuerpo a cuerpo | 95 cm | 93.592 | `Hoja_A` y `Hoja_B` giran en el tornillo: se abren, cortan o se separan en dos dagas |
| **La Mirona** (`Mirona`) | Distancia | 72 cm | 68.720 | Seis `Petalo`, `Ojo`, `Corazon` y `Manivela` |
| **La Nana** (`Nana`) | Pesada | 1,6 m | 106.752 | `Badajo`: el corazón que cuelga dentro de la campana |

Los nombres y las ideas de uso son propuestas.

## Llevarlas a Unity

Copia `fbx/` y `texturas/` a `Assets`. El origen de cada arma es el puño. Las tijeras y la Nana crecen hacia +Y; la Mirona apunta a +Z y la Nana golpea hacia +Z. Los ejes están calculados para que no haga falta girarlas (a diferencia de los FBX del nivel); falta confirmarlo dentro de Unity.

Un material por arma, con el shader Standard:

- `_color` en Albedo.
- `_metal` en Metallic, con sRGB apagado (la suavidad va en el alfa).
- `_normal` en Normal Map, con el tipo de textura Normal map.
- `_luz` en Emission, con el color en blanco.

Para abrir las tijeras, gira `Hoja_A` y `Hoja_B` en Z, en sentidos contrarios (unos 17° cada una).

## Regenerar

Con Python 3.13 y `pip install bpy==5.1.2 numpy`, desde `scripts/`:

- `python construir.py` rehace el `.blend`, los FBX y las texturas. **Reemplaza el `.blend`**: si lo editaste a mano, guarda antes una copia.
- `python galeria.py` hace los renders, sin tocar el `.blend`.

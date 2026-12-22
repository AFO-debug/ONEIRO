# Armas de ONEIRO

`Armas.blend` necesita **Blender 5.1 o más nuevo** y trae las texturas dentro. Cada arma es una colección.

| Arma | Papel | Color | Largo | Triángulos | Partes que se mueven |
|---|---|---|---|---|---|
| **Las Podadoras** (`Tijeras`) | Cuerpo a cuerpo | Lavanda | 95 cm | 20.556 | `Hoja_A` y `Hoja_B` giran en el tornillo: se abren, cortan o se separan en dos dagas |
| **La Regadera** (`Regadera`) | Distancia | Azul y hueso | 64 cm | 7.328 | `Rosa`, para girarla o hacerla latir al disparar |
| **La Capilla** (`Capilla`) | Pesada | Rojo, madera y dorado | 1,7 m | 14.184 | Ninguna |

La Regadera sale del invernadero y su rosa azul. La Capilla es la iglesia del final del camino, con su rosetón.

Los nombres y las ideas de uso son propuestas.

## Llevarlas a Unity

Copia `fbx/` y `texturas/` a `Assets`. El origen de cada arma es el puño. Las tijeras y la Capilla crecen hacia +Y; la Regadera apunta a +Z y la Capilla golpea hacia +Z. Los ejes están calculados para que no haga falta girarlas (a diferencia de los FBX del nivel); falta confirmarlo dentro de Unity.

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

La primera versión (más detallada y oscura) está en el historial de esta rama, en su primer commit.

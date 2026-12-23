# Arte del combate

- `Sujeto.blend`: El Sujeto con huesos, las tres armas y sus 30 animaciones.
- `Estatua.blend`: el enemigo genérico y sus 12 animaciones.
- `Claro.blend`: el mapa abierto.

Las animaciones están guardadas como acciones, una por movimiento.

## Regenerar

Con Blender 5.1 como módulo de Python (`bpy`), más numpy, scipy, scikit-image y pillow, desde `scripts/`:

1. `python modelo.py`: modelos, huesos y texturas.
2. `python exportar.py`: animaciones y FBX para Unity.
3. `python mapa.py`: el mapa.

**Los tres reemplazan los `.blend`.** Si editaste uno a mano, guarda una copia antes.

Para cambiar solo un movimiento, edita sus poses en `clips.py` y corre `exportar.py`. Si cambia el cuadro del impacto, cámbialo también en `Attacks.cs`.

El motor (`animar.py`) une las poses con una curva continua, hace que la cadera arranque antes que el pecho y el arma, y levanta los pies cuando cambian de sitio. Una pose marcada `'choque'` frena en seco, como el martillo contra el suelo.

Cada golpe del combo empieza con la pose y la velocidad que trae el anterior: `desde=(T['Tijera1'], 12)`. Ese cuadro es el mismo que "encadena" en `Attacks.cs`; si cambias uno, cambia el otro.

Para cambiar de personaje, se reemplaza `sujeto()` en `cuerpos.py`: con los mismos huesos, las animaciones sirven igual. La ropa se vuelve a calcular al exportar.

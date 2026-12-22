# Mapa Corazon

El nivel del corazón de Blender, solo para recorrerlo. Unity 2022.3.62f3.

1. En Unity Hub: **Add > Add project from disk** y elige esta carpeta.
2. La primera vez tarda unos minutos: importa el mapa y arma las escenas solo.
3. Cuando avise que está listo, dale a **Play** en la escena `Explorar`.

| Tecla | Qué hace |
| --- | --- |
| Clic / Esc | mirar con el ratón / soltarlo |
| WASD, Shift, Espacio | moverse, ir rápido, saltar |
| F | volar y atravesar paredes (Espacio sube, Ctrl baja) |
| 1, 2, 3 | ir a la plaza, al camino o a la iglesia |
| F1 | mostrar u ocultar los textos |

Los marcos y la puerta de la iglesia también llevan de un mapa a otro.

## Qué se carga

El mapa está partido en 95 zonas, cada una en su escena (`ZoneStreamer.cs`).

- Cerca (30 m) se carga la zona completa; al alejarte se suelta.
- Lejos se ve una versión ligera, con menos hojas y pétalos pero más grandes.
- Lo que está tapado desde donde estás no se dibuja. Lo que queda a tu espalda lo descarta Unity.

Las distancias se cambian en el objeto `Zonas` de la escena `Explorar`. Dentro del editor, Unity puede conservar en memoria cosas ya soltadas; el ahorro real de memoria se mide en un juego compilado.

La escena `Explorar` se ve casi vacía sin darle a Play. Para mirar un mapa completo en el editor está el menú **Mapa > Ver ... entero en el editor**.

## Si cambias el mapa en Blender

Guarda `Arte/NivelCorazon/NivelCorazon.blend`, corre `python mapa_unity.py` y `python comprobar_mapa.py` desde `Arte/NivelCorazon/scripts/`, y en Unity usa **Mapa > Volver a construir**.

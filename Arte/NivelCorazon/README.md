# Nivel del corazón: escenario en Blender

`NivelCorazon.blend` necesita **Blender 5.1 o más nuevo**. Trae las texturas dentro y tres escenas (se cambian arriba a la derecha):

1. **Plaza y alas**: plaza del ojo, casa, jardín de estatuas, invernadero, patio de espinas y cuarto oscuro.
2. **Camino y laberinto**: camino de rosas, laberinto e iglesia por fuera.
3. **Iglesia por dentro**: nave, travesía, arena y el sapo.

## Llevarlo a Unity

En el proyecto `Pruebas Unity/O.01`, menú **Oneiro > Construir nivel del corazón (Blender)**. Crea las escenas `NivelCorazon_1_Plaza`, `NivelCorazon_2_Camino` y `NivelCorazon_3_Iglesia` con materiales, colisiones, luces, niebla, portales y jugador.

Para solo recorrerlo, sin peleas, está el proyecto aparte `Pruebas Unity/Mapa Corazon`. Lo llena `scripts/mapa_unity.py`, que lee el `.blend` guardado sin modificarlo.

## Provisional

- Las distancias usan los números actuales de `ActionMovement.cs` (velocidad 6, salto 1.9, parpadeo 4.5 m).
- Caída lenta (baja a 1.5 m/s) e Hilo (alcanza 6.5 m) son valores supuestos: esas habilidades todavía no existen. Mientras tanto Unity pone escalones rosas donde harían falta.
- El muro de espinas no tiene colisión hasta que exista el Golpe pesado.

## Regenerar

Con Python 3.13 y `pip install bpy==5.1.2 numpy pillow`, desde `scripts/`:

- `python texturas.py ../texturas` pinta las texturas.
- `python comprobar.py` revisa que los saltos y los recorridos se puedan hacer.
- `python exportar.py` rehace el `.blend` y lo que usa Unity. **Reemplaza el `.blend`**: si lo editaste a mano, guarda antes una copia.
- `python galeria.py <carpeta>` hace los renders.

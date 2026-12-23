# Combate

Prueba de combate con El Sujeto en un mapa abierto. Unity 2022.3.62f3.

1. En Unity Hub: **Add > Add project from disk** y elige esta carpeta.
2. La primera vez tarda unos minutos: importa los modelos y arma la escena solo.
3. Cuando avise que está listo, dale a **Play** en la escena `Combate`.

| Tecla | Qué hace |
| --- | --- |
| WASD, ratón | moverse, mirar |
| Clic izquierdo | ataque liviano, tijeras |
| Clic derecho | ataque pesado, martillo |
| F | entrar o salir del modo disparo |
| Espacio | esquivar |
| E | rematar a un enemigo aturdido |
| F1 / Esc / R | ayuda / soltar el ratón / reiniciar al morir |

En modo disparo, el clic izquierdo dispara (se puede mantener) y el derecho lanza un chorro fuerte.

## Combos

| Clics | Golpe final |
| --- | --- |
| izq izq izq izq | Remolino de tijeras |
| der der der | Campanazo contra el suelo |
| izq der | Campana al cielo, lanza al enemigo por el aire |
| izq izq der | Molino, dos vueltas de martillo |
| izq izq izq der | La iglesia se cae, salto y caída |
| der izq | Estocadas |
| der der izq | Zarpazo |

Casi todos siguen: por ejemplo, izq der der lanza al enemigo y lo estrella al caer.

## Remate

Con poca vida, el enemigo queda aturdido y aparece una E encima. Al apretarla, el tiempo va más lento y salen tres teclas: dos clics al azar y F para el disparo final. Si aciertas las tres, muere y recuperas vida. Si fallas, se suelta.

## Dónde se ajusta

- Daño, alcance, ritmo y orden de los combos: `Assets/Scripts/Attacks.cs`.
- Cuánto se funde un golpe con el siguiente: `ComboFade` en `Assets/Scripts/Player.cs`.
- Cuánto se espera para salir caminando después de un golpe: `WalkCancel`, en el mismo archivo.
- La cámara lenta de los golpes fuertes: `TimeControl.Freeze` en `Strike`, en el mismo archivo.
- Qué tan cerca está la cámara: `Follow Distance` en la cámara de la escena.
- Velocidad, esquive y vida: objeto del jugador en la escena.
- Tiempo para cada tecla del remate: componente `Finisher`.
- Enemigos por oleada: componente `Waves`.

**Combate > Volver a construir** arma la escena de nuevo desde los modelos y reemplaza lo que hayas cambiado en ella.

Los modelos y las animaciones salen de `Arte/Combate`.

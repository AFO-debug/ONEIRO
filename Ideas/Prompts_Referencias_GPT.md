# Prompts para referencias visuales (GPT)

Cómo usarlos: pega primero el **bloque de estilo base** y luego el prompt de la escena. Pide 4 variaciones de cada una y quédate con lo que sirva de cada versión. Si GPT los interpreta mal, pídele que los traduzca al inglés antes de generar.

Cuando una imagen te guste: *"mantén exactamente este estilo y genera la misma escena desde otro ángulo de cámara"*.

## Bloque de estilo low-poly PS1 (recomendado)

Más técnico que el bloque base: sirve para que GPT no "embellezca" la imagen como si fuera una ilustración.

```text
Estilo: captura de pantalla real de un videojuego de PlayStation 1 de 1999, renderizado en 3D en tiempo real, NO ilustración ni pintura digital. Polígonos grandes y visibles, modelos con pocas caras, sombreado plano o Gouraud, texturas de 128x128 píxeles estiradas y borrosas, deformación afín de texturas, vértices que tiemblan, resolución 320x240 ampliada sin suavizar, tramado de colores (dithering) y bandas de color. Niebla de distancia que oculta el final del escenario. Cámara fija cinematográfica como en Silent Hill 1 o Resident Evil 1. Referencias de look: Silent Hill (1999), Signalis, juegos de la colección Haunted PS1. Paleta de pasteles fríos: blanco hueso #E9E4DA, azul pálido #B9CBE0, rosa pálido #E7B7C6, rosa lavanda #C9A3C4; rojo solo en detalles importantes. Algo en la escena tiene que estar sutilmente mal. Sin estilo anime, sin detalle pintado a mano, sin iluminación de ilustración, sin texto. Formato 4:3.
```

Para el protagonista, agregar siempre al final:

```text
El protagonista es un modelo 3D low-poly de unas 300 caras: una figura humana totalmente negra y lisa, sin ropa ni pelo, sin rostro, con dos cuencas oscuras en lugar de ojos y un pequeño corazón rosa apenas visible en el pecho.
```

Si la imagen sale demasiado "linda": *"más feo técnicamente: menos polígonos, texturas más pixeladas, que parezca una captura real de PS1 y no un concept art"*.

## Bloque de estilo base (va antes de cada prompt)

```text
Estilo: captura de un videojuego de survival horror de PlayStation 1 mezclado con estética dreamcore. Escenario 3D low-poly con texturas de baja resolución, ligero tramado de píxeles (dithering) y leve ruido de película. Cámara fija cinematográfica, como en Silent Hill 1 o Resident Evil. Personajes en pixel art 2D dentro del mundo 3D, estilo HD-2D. Paleta de pasteles fríos pero vivos: blanco hueso #E9E4DA, azul pálido #B9CBE0, azul cielo #9DB8DB, azul aciano #5B6FA6, rosa pálido #E7B7C6, rosa lavanda #C9A3C4; el rojo solo aparece en detalles importantes. Luz sobreexpuesta y suave, niebla blanca. El horror viene de que algo está mal, no de la oscuridad ni de la sangre: sin gore, sin monstruos grotescos, sin colores grises apagados. Formato 16:9, sin texto en la imagen.
```

## 1. El pasillo liminal (la regla básica)

```text
Pasillo de una casa antigua, demasiado largo, que se pierde en una niebla blanca al fondo. Paredes de papel tapiz azul pálido con flores rosa desvaídas, suelo de madera clara, ventanas a un lado tan sobreexpuestas que solo se ve blanco. Cámara fija alta en una esquina, encuadre simétrico. El pasillo está completamente vacío salvo por un detalle fuera de lugar: un osito de peluche sentado solo en el centro, mirando hacia la pared. Sensación de recuerdo de infancia que se volvió extraño. Silencio visual, nada se mueve.
```

## 2. La puerta negra en la sala luminosa (el contraste como miedo)

```text
Sala de estar amplia y muy luminosa, decorada en blanco hueso y rosa pálido, con muebles antiguos cubiertos por sábanas blancas. Luz que entra por todos lados sin una fuente visible. En la pared del fondo hay una única puerta entreabierta y detrás de ella oscuridad total, negro absoluto. Es lo único oscuro en toda la imagen. Una figura humana pequeña, negra, en pixel art, de espaldas, a mitad de camino hacia esa puerta. Cámara fija baja, desde la entrada de la sala.
```

## 3. El atrio y la estatua de las manos vacías

```text
Atrio circular de una mansión, con techo de cristal que deja caer una luz blanca y difusa. En el centro, sobre un pedestal, una estatua de piedra clara de una figura sin rostro, con las dos manos abiertas hacia arriba, vacías. Rosas rojas y azules crecen entre las baldosas alrededor del pedestal, pero ninguna toca la estatua. Seis puertas alrededor del atrio, todas iguales. Cámara fija muy alta mirando hacia abajo, la figura del protagonista diminuta a los pies de la estatua. Sensación solemne y sagrada, pero inquietante.
```

## 4. El camino de rosas hacia la iglesia gigante

```text
Camino de piedra recto entre campos infinitos de rosas rosadas, rojas y algunas azules. Al fondo, enorme y desdibujada por la niebla blanca, una iglesia de madera oscura con una torre altísima y un rosetón que brilla rosa. La iglesia es desproporcionadamente grande, como un gigante. En el cielo blanco-lavanda, casi invisible, el texto "exp 1.3.q" escrito como si fuera una nube. Una figura pequeña, negra, en pixel art, caminando por el camino de espaldas a la cámara. Cámara fija baja con teleobjetivo, que comprime la distancia y hace que la iglesia parezca encima del personaje, como en God of War al acercarse a los colosos.
```

## 5. El pasillo de las puertas

```text
Pasillo estrecho con muchas puertas de madera idénticas a ambos lados, todas cerradas, demasiadas para el tamaño del pasillo. Luz de lámparas de pared cálidas que se están apagando una por una desde el fondo: la mitad lejana del pasillo ya está en penumbra azulada, la mitad cercana sigue cálida. Choque de temperaturas de color. Una nota de papel clavada en la pared. El protagonista, pequeño y negro en pixel art, quieto en el centro, esperando. Cámara fija desde un extremo del pasillo.
```

## 6. El invernadero y el altar del duelo

```text
Invernadero de hierro y cristal lleno de luz blanca lechosa, con plantas mustias y macetas rotas en el suelo. En el centro, un altar de piedra con cinco macetas, cada una con una planta distinta: una flor que da la espalda a la ventana, un rosal lleno de espinas con pétalos chamuscados, una flor dentro de una jaula, una flor doblada hasta tocar la tierra y una flor pequeña abierta hacia la luz. Detrás del altar, un capullo de rosa azul cerrado. Atmósfera de tristeza tranquila y luminosa, no oscura.
```

## 7. La iglesia por dentro, más grande que por fuera

```text
Interior de una iglesia de madera imposible: la nave es inmensa, mucho más grande de lo que la iglesia parecía por fuera, con bancos que se repiten hasta perderse en la niebla. A los costados, puertas que dan a cuartos que no deberían estar ahí: una cocina doméstica iluminada, el pasillo blanco de un hospital, un aula escolar vacía. Luz que entra por vitrales rosa y azul pálido. Al fondo, sobre el altar, un sapo pequeño y tierno sentado, iluminado como si fuera sagrado. Mezcla de solemnidad religiosa y absurdo de sueño.
```

## 8. Una versión fallida de ti (el encuentro)

```text
Una figura humana en pixel art, idéntica al protagonista (negra, con cuencas vacías en lugar de ojos y el pecho vacío), pero cubierta de rosas negras que le crecen sobre el cuerpo. Está de pie en un jardín de setos de rosas, quieta, de espaldas, temblando levemente. A su alrededor la luz es suave y bonita, en tonos pastel, lo que hace la escena más inquietante. El protagonista la observa desde lejos. Tono melancólico, no agresivo: da más tristeza que miedo.
```

## 9. Cuando el sueño se vuelve pesadilla

```text
Díptico: dos versiones del mismo pasillo una al lado de la otra, misma cámara fija. A la izquierda, el sueño: pasillo luminoso, papel tapiz azul pálido, rosas rosadas en jarrones, niebla blanca. A la derecha, la pesadilla: el mismo pasillo con las paredes oxidadas, tuberías al descubierto, rejas metálicas, luz verde de laboratorio, rosas negras secas en los jarrones y oscuridad. Inspirado en el "otro mundo" de Silent Hill. Los mismos objetos en el mismo lugar, solo transformados.
```

## 10. La habitación del protagonista (la pausa)

```text
Dormitorio pequeño y austero de noche, con una sola cama de manta azul pálido y una ventana por donde entra luz de luna blanca muy brillante. Paredes lisas, casi nada más en la habitación. Una lámpara cálida tenue en una esquina. El protagonista en pixel art, sentado al borde de la cama mirando la ventana. Sensación de lugar seguro, pero demasiado vacío, como si fuera un decorado. Cámara fija en la esquina opuesta a la cama.
```

## 11. Hoja de referencia de la paleta y la atmósfera

```text
Lámina de dirección de arte para un videojuego dreamcore de survival horror. Arriba, una tira con la paleta de colores en muestras grandes: blanco hueso #E9E4DA, azul pálido #B9CBE0, azul cielo #9DB8DB, azul aciano #5B6FA6, rosa pálido #E7B7C6, rosa lavanda #C9A3C4, y un rojo rosa intenso como acento. Debajo, seis miniaturas de escenas: un pasillo liminal vacío, un campo de rosas con niebla blanca, una puerta oscura en una sala luminosa, una iglesia de madera gigante en la niebla, un invernadero con luz lechosa y un dormitorio con luz de luna. Estilo de lámina de concept art limpia. Con títulos en español para cada sección.
```

## 12. Prueba de estilo HD-2D (personaje pixel art en mundo 3D)

```text
Captura de un videojuego estilo HD-2D (como Octopath Traveler) pero de terror onírico: un escenario 3D low-poly de una sala de mansión con niebla y luz pastel, y dentro, el protagonista como sprite de pixel art de 64 píxeles de alto: una figura humana totalmente negra, de contorno claro, con cuencas en lugar de ojos y un corazón rosa tenue apenas visible en el pecho. El sprite proyecta sombra en el suelo 3D. Profundidad de campo suave en el fondo. Cámara fija en ángulo de tres cuartos desde arriba.
```

## 13. La plaza central del nivel 1 (el espacio del ojo)

Prompt completo, no necesita el bloque de estilo (ya lo incluye al final).

```text
Escena: la plaza central de un sueño, en un videojuego de survival horror dreamcore. Composición exactamente así, vista desde una cámara fija elevada, ligeramente en picado, desde la esquina inferior izquierda de la plaza:

LADO IZQUIERDO (ocupa el 40 % izquierdo de la imagen): la fachada de una casa antigua de piedra color lavanda grisáceo, de dos pisos. Abajo a la izquierda, una puerta de madera rosa pálido con una sola rosa roja enganchada en el picaporte. Junto a la puerta, un farol de pared encendido con luz cálida. En la pared, un cuadro con marco dorado que muestra un cielo con nubes. Una escalera exterior de piedra sube en diagonal hacia un balcón con baranda en el segundo piso. Detrás de la casa, al fondo del pasaje, un arco de piedra por el que se ve un campo de rosas rojas en la niebla. En primer plano, abajo a la izquierda, arbustos de rosas lilas y rosadas, grandes y cercanos a la cámara. Un banco de madera simple contra el muro bajo.

CENTRO: un camino de baldosas en damero de colores lila, rosa pálido y blanco hueso, que va de la cámara hacia el arco. Sobre el camino, de pie y de espaldas a la cámara, el protagonista, pequeño, mirando hacia la fuente.

LADO DERECHO (ocupa el 55 % derecho): una fuente octogonal grande de piedra clara, con escalones y un estanque de agua quieta que refleja el cielo. En el centro, sobre un pedestal cubierto de rosas rosadas y rojas, la estatua de una figura encapuchada sin rostro, con una pequeña corona, que sostiene una rosa roja contra el pecho con las dos manos.

FONDO Y CIELO: la plaza termina en un borde que cae a un mar de niebla blanca. A lo lejos, flotando en la niebla, ruinas de torres y estandartes rosados colgando de la nada, muy desdibujados. En el cielo, entre las nubes, un ojo gigante con el iris rojo y la pupila negra, abierto, mirando hacia la plaza. No hay ninguna iglesia ni ningún camino de rosas en el cielo ni en el horizonte de la plaza: solo niebla, nubes y ruinas lejanas.

EL MARCO (lo más importante): a la derecha de la fuente, de pie sobre las baldosas, un marco de madera dorada vacío, del tamaño de una puerta, sin pared detrás. A través del marco NO se ve la plaza, sino otro lugar: un cielo azul limpio de día y un campo de rosas rojas que se extiende lejos, y en el fondo de ese campo, muy pequeña y lejana, casi en el horizonte, la silueta de una iglesia de madera con una torre alta y una luz rosa en su puerta. La iglesia solo existe dentro del marco. Alrededor del marco, por fuera, la plaza sigue normal, con niebla.

LUZ Y AMBIENTE: luz blanca difusa de un cielo nublado sin sol visible, niebla baja que cubre el borde de la plaza, sombras muy suaves. Paleta: blanco hueso #E9E4DA, lavanda #C9A3C4, azul pálido #B9CBE0, rosa pálido #E7B7C6; el rojo solo en la rosa del picaporte, la rosa de la estatua, el iris del ojo y las rosas del campo detrás del marco. Sensación: bonita, tranquila y silenciosa, pero algo está mal: el ojo vigila, nada se mueve, no hay nadie más.

PROTAGONISTA: una figura humana totalmente negra y lisa, sin ropa ni pelo, sin rostro, con dos cuencas oscuras en lugar de ojos y un pequeño corazón rosa apenas visible en el pecho.

ESTILO: captura de pantalla real de un videojuego de PlayStation 1 de 1999, renderizado en 3D en tiempo real, NO ilustración ni pintura digital. Polígonos grandes y visibles, modelos con pocas caras, texturas de baja resolución estiradas y borrosas, deformación afín de texturas, resolución 320x240 ampliada sin suavizar, tramado de colores (dithering) y bandas de color, niebla de distancia. El protagonista es un modelo 3D low-poly de unas 300 caras. Referencias: Silent Hill (1999), Signalis, la colección Haunted PS1. Sin estilo anime, sin detalle pintado a mano, sin texto. Formato 16:9.
```

Variantes:

- Mismo acabado pintado que la primera imagen: reemplazar el párrafo de ESTILO por *"Estilo: ilustración pixel art de alta resolución estilo HD-2D, con texturas de píxeles visibles, grano y leve aberración de color, igual que la imagen de referencia."* y adjuntar la imagen diciendo *"misma composición, solo cambia lo que indico"*.
- Estatua del puzzle de las dos rosas: cambiar *"que sostiene una rosa roja contra el pecho"* por *"con las dos manos abiertas hacia adelante, vacías"*.

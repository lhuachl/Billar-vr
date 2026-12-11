---
name: Billar
description: Billar de bola 8 en VR con la campaña como tirada de lotería; cartulina con marco de tinta sobre un tablero de nogal, dentro del bar.
colors:
  rojo-loteria: "#D23B2E"
  azul-reverso: "#2F5DA8"
  oro-foco: "#E8B92F"
  cartulina: "#F3EBD8"
  tinta: "#1C1A17"
  cartulina-apagada: "#C9C0AC"
  tinta-apagada: "#7A7264"
  tiza: "#EDEBE0"
  tiza-tenue: "#DBD9CF"
typography:
  display:
    fontFamily: "Alfa Slab One"
    fontSize: "96px"
    fontWeight: 400
    lineHeight: 1.37
    letterSpacing: "0.04em"
  headline:
    fontFamily: "Alfa Slab One"
    fontSize: "64px"
    fontWeight: 400
    lineHeight: 1.37
    letterSpacing: "0em"
  numeral:
    fontFamily: "Alfa Slab One"
    fontSize: "92px"
    fontWeight: 400
    lineHeight: 1.37
    letterSpacing: "0em"
  title:
    fontFamily: "Alfa Slab One"
    fontSize: "28px"
    fontWeight: 400
    lineHeight: 1.37
    letterSpacing: "0em"
  label:
    fontFamily: "Alfa Slab One"
    fontSize: "15px"
    fontWeight: 400
    lineHeight: 1.37
    letterSpacing: "0em"
  body:
    fontFamily: "Archivo"
    fontSize: "32px"
    fontWeight: 600
    lineHeight: 1.09
    letterSpacing: "0em"
  body-strong:
    fontFamily: "Archivo"
    fontSize: "37px"
    fontWeight: 800
    lineHeight: 1.09
    letterSpacing: "0em"
  caption:
    fontFamily: "Archivo"
    fontSize: "23px"
    fontWeight: 600
    lineHeight: 1.09
    letterSpacing: "0em"
rounded:
  marco: "20px"
  fila: "12px"
  fila-densa: "12px"
  carta: "11px"
  placa: "12px"
spacing:
  hueco-denso: "8px"
  margen-ventana: "12px"
  margen-placa: "13px"
  hueco-fila: "14px"
  hueco-carta: "22px"
components:
  fila:
    backgroundColor: "{colors.cartulina}"
    textColor: "{colors.tinta}"
    typography: "{typography.body}"
    rounded: "{rounded.fila}"
    padding: "{spacing.margen-placa}"
    width: "600px"
    height: "66px"
  fila-foco:
    backgroundColor: "{colors.oro-foco}"
    textColor: "{colors.tinta}"
  fila-deshabilitada:
    backgroundColor: "{colors.cartulina-apagada}"
    textColor: "{colors.tinta-apagada}"
  fila-densa:
    backgroundColor: "{colors.cartulina}"
    textColor: "{colors.tinta}"
    typography: "{typography.body}"
    rounded: "{rounded.fila-densa}"
    padding: "{spacing.margen-placa}"
    width: "760px"
    height: "54px"
  placa:
    backgroundColor: "{colors.rojo-loteria}"
    textColor: "{colors.cartulina}"
    typography: "{typography.title}"
    rounded: "{rounded.placa}"
    width: "54px"
    height: "46px"
  placa-densa:
    backgroundColor: "{colors.rojo-loteria}"
    textColor: "{colors.cartulina}"
    typography: "{typography.title}"
    rounded: "{rounded.placa}"
    width: "42px"
    height: "34px"
  carta:
    backgroundColor: "{colors.cartulina}"
    textColor: "{colors.tinta}"
    typography: "{typography.label}"
    rounded: "{rounded.carta}"
    padding: "{spacing.margen-ventana}"
    width: "150px"
    height: "225px"
  carta-foco:
    backgroundColor: "{colors.oro-foco}"
    textColor: "{colors.tinta}"
  carta-reverso:
    backgroundColor: "{colors.azul-reverso}"
    textColor: "{colors.cartulina}"
    typography: "{typography.numeral}"
    rounded: "{rounded.carta}"
    width: "150px"
    height: "225px"
  cartel:
    backgroundColor: "{colors.cartulina}"
    textColor: "{colors.tinta}"
    typography: "{typography.headline}"
    rounded: "{rounded.carta}"
    width: "780px"
    height: "180px"
  panel-azul:
    backgroundColor: "{colors.azul-reverso}"
    textColor: "{colors.cartulina}"
    typography: "{typography.headline}"
    rounded: "{rounded.marco}"
    width: "800px"
    height: "900px"
  mensaje:
    backgroundColor: "{colors.cartulina}"
    textColor: "{colors.tinta}"
    typography: "{typography.body-strong}"
    rounded: "{rounded.marco}"
    width: "1000px"
    height: "150px"
  bocadillo:
    backgroundColor: "{colors.cartulina}"
    textColor: "{colors.tinta}"
    typography: "{typography.body}"
    rounded: "{rounded.marco}"
    width: "580px"
    height: "150px"
  hud-apuntado:
    backgroundColor: "{colors.cartulina}"
    textColor: "{colors.tinta}"
    typography: "{typography.label}"
    rounded: "{rounded.fila-densa}"
  marcador-linea:
    textColor: "{colors.tiza-tenue}"
  marcador-linea-activa:
    textColor: "{colors.oro-foco}"
---

# Design System: Billar

## Overview

**Creative North Star: "La tirada de lotería"**

La interfaz de Billar es una baraja de lotería clavada en el bar. Cada nivel de la campaña es una carta numerada con su personaje y su nombre; todo lo demás (partida rápida, desafíos, práctica, opciones, pausa) son tiras de la misma cartulina, con el mismo marco de tinta grueso y la misma placa roja numerada. Las piezas no flotan en la nada: viven sobre un tablero de nogal con tornillos de latón (modelo de Blender `MarcoMenu.fbx`, textura `MenuWalnutBaseColor.png`) y las cartas se apoyan de pie en un listón de madera (`TableroLoteria.fbx`); cuando un subpanel sustituye a las cartas, en ese listón se levanta un cartel de la misma cartulina con su cabecera. Es un objeto del local, no una pantalla de móvil.

El mundo es imprenta de feria: cartulina crema, marco negro grueso y tres tintas planas a registro (rojo, azul y oro), con rotulación slab de cartel en mayúsculas para títulos y números, y una grotesca robusta para las frases. La densidad es baja y la lectura, inmediata: un jugador sentado a 1,3 m, con joystick y gatillo, entiende de un vistazo que hay siete cartas abiertas y cinco filas debajo. El foco se ve porque la pieza se pinta de oro y se despega del tablero sobre su sombra suave, nunca solo por el color.

Rechazos confirmados: el panel oscuro semitransparente con botones apilados típico de los juegos de Quest; degradados, cristal, desenfoques de fondo y brillos en la interfaz; iconos hechos con caracteres Unicode o emoji.

**Key Characteristics:**
- Cartulina #F3EBD8 con un marco de tinta #1C1A17 grueso (7,5–8 mm) horneado en sprites 9-slice; las tintas planas son rojo, azul y oro.
- Alfa Slab One en mayúsculas para titulares y números; Archivo SemiBold y ExtraBold para frases.
- Foco = relleno oro más elevación sobre una sombra suave que se queda en el tablero (las cartas suben 40 mm, crecen un 12 % y se inclinan 8° hacia la cabeza).
- Gesto propio: al aceptar, la carta se queda en alto e inclinada y ahí se voltea para enseñar el reverso azul con su número antes de cargar el nivel.
- Lienzos en espacio de mundo donde 1 px = 1 mm en el menú; todo está hecho como asset (prefabs, sprites, fuentes TMP y modelos de Blender), no se genera por código al compilar.

## Colors

Tres tintas planas de imprenta sobre cartulina crema y tinta casi negra, sin degradados ni transparencias decorativas.

### Primary
- **Rojo Lotería** (#D23B2E): la tinta que numera. Rellena las placas con el número de cada fila, es la sombra de dos tintas de los titulares slab (material `AlfaSlabOne-Regular SDF Titulo`), el punto de mira del HUD y el extremo de máxima potencia de la barra. También es fondo del arte de algunas cartas.

### Secondary
- **Azul Reverso** (#2F5DA8): el reverso de las cartas y el fondo de los paneles de pausa, fin de partida y créditos. Sobre él el texto va siempre en cartulina (contraste 5,4:1).

### Tertiary
- **Oro de Foco** (#E8B92F): relleno de la fila o carta enfocada (texto en tinta, 9,4:1). Fuera de las piezas de cartulina marca lo activo: el jugador con turno en la pizarra, el mensaje del marcador, el arranque de la barra de potencia, los encabezados de los créditos y el título «PERDISTE».

### Neutral
- **Cartulina** (#F3EBD8): el papel. Fondo de filas, cartas, carteles, bocadillos, mensajes y HUD; color del texto y de los titulares sobre madera o azul. Es el blanco más claro del sistema.
- **Tinta** (#1C1A17): el marco de todas las piezas (va horneado en los sprites), el texto sobre cartulina (14,6:1) y la cabecera de los carteles. Es el negro más oscuro del sistema.
- **Cartulina Apagada** (#C9C0AC) y **Tinta Apagada** (#7A7264): solo para un elemento deshabilitado (relleno y texto). Su contraste (2,6:1) no sirve para texto que haya que leer.
- **Tiza** (#EDEBE0) y **Tiza Tenue** (#DBD9CF): exclusivas del marcador-pizarra de la pared. Tiza para el turno y el pie (este al 70 %), Tiza Tenue para la línea del jugador sin turno.

### Named Rules
**La regla de las tres tintas.** La interfaz solo usa cartulina, tinta, rojo, azul y oro; la tiza vive únicamente en la pizarra. Los neones magenta, cian o violeta de los locales son luz de escena, nunca color de interfaz.

**La regla del oro es foco.** Una pieza de cartulina solo se rellena de oro cuando está enfocada. Ninguna fila ni carta lleva oro en reposo.

**La regla sin blanco ni negro puros.** Cartulina y tinta son los extremos. No se pinta texto ni superficies en #FFFFFF o #000000 (el blanco solo aparece como tinte neutro de un sprite, y el negro como sombra translúcida).

## Typography

**Display Font:** Alfa Slab One (asset TMP `AlfaSlabOne-Regular SDF`; material `AlfaSlabOne-Regular SDF Titulo` con sombra roja)
**Body Font:** Archivo SemiBold (asset TMP `Archivo-SemiBold SDF`), con Archivo ExtraBold (`Archivo-ExtraBold SDF`) para el mensaje flotante y la línea de estrellas
**Label/Mono Font:** las etiquetas y los números usan Alfa Slab One; no hay monoespaciada

**Character:** Un slab de cartel de feria, ancho y pesado, para todo lo que se rotularía a mano en una carta o un letrero; una grotesca firme y sin filigranas para lo que se lee como frase. Las dos fuentes se distribuyen con licencia OFL dentro del proyecto (`Art/UI/Fuentes`).

### Hierarchy
- **Display** (400, 96px, 1.37, tracking 0.04em): solo el título «BILLAR» del menú, en cartulina con sombra roja.
- **Headline** (400, 64px, 1.37): cabeceras de los subpaneles («PARTIDA RÁPIDA», «DESAFÍOS», «PRÁCTICA LIBRE», «OPCIONES»), en tinta sobre el cartel y con el material liso, sin sombra. La misma voz rotula «PAUSA» (76px) y «¡GANASTE!» (68px) sobre azul en lienzos a 0,8–0,9 mm/px, «TROFEOS» en la vitrina (54px a 1,5 mm/px) y «BOLA 8» en la pizarra (58px a 1,3 mm/px).
- **Numeral** (400, 92px, 1.37): el número grande del reverso de la carta, en cartulina con sombra roja.
- **Title** (400, 28px, 1.37): los números de las placas rojas y la «B» de las filas «Volver»; el número de la esquina de la carta usa 24px.
- **Label** (400, 15px, interlineado −15, sin tracking, mayúsculas): el nombre de cada carta, fijo y sin autoajuste en una caja de 130×35 entre la ventana del arte y las estrellas; los nombres largos (BILLAR PINBALL, AURORA MÍSTICA, LA GRAN FINAL) pasan a dos líneas en vez de encoger, para que las siete cartas lean al mismo cuerpo. Las etiquetas del HUD («POTENCIA», «EFECTO») usan 14–15px sin tracking a 0,75 mm/px, y la marca «BILLAR» del reverso, 17px.
- **Body** (600, 32px, 1.09): el texto de las filas (autoajuste de 18 a 32px; tope de 28px en las listas densas), los bocadillos de los rivales, el cuerpo de la pausa (34px) y las líneas de la pizarra (44–46px a 1,3 mm/px).
- **Body Strong** (800, 37px, 1.09): el mensaje flotante delante del jugador y la fila de estrellas del fin de partida (50px).
- **Caption** (600, 23px, 1.09): la ayuda de controles al pie del menú (cartulina al 82 %) y el subtítulo bajo «BILLAR» (27px, al 88 %); la ayuda del HUD usa 13px a 0,75 mm/px.

### Named Rules
**La regla del cartel.** Alfa Slab One va siempre en mayúsculas y solo en titulares, números y etiquetas cortas. Nunca compone una frase.

**La regla de la sombra de dos tintas.** Los titulares de cartel sobre madera, azul o el propio local (BILLAR, PAUSA, ¡GANASTE!, el número del reverso, TROFEOS) llevan la sombra roja del material Titulo: subcapa TMP desplazada 0.55/−0.55, dilatada 0.15, sin suavizado. Es una segunda tinta de imprenta, no una sombra de profundidad. Sobre cartulina el slab va siempre sin sombra (las cabeceras de los carteles van en tinta lisa), y en la pizarra la tiza va lisa.

**La regla del peso mínimo.** Ningún texto baja de SemiBold (600). En un visor, el trazo fino se deshace.

## Layout

Todo vive en lienzos uGUI en espacio de mundo. En el menú la escala es 0,001 (1 px = 1 mm); los bocadillos también; la pausa y el fin de partida van a 0,8–0,9 mm/px, el mensaje flotante y el HUD a 0,75, la pizarra a 1,3 y el rótulo de la vitrina a 1,5. Los tamaños de este documento son píxeles de lienzo.

**Menú principal.** Lienzo de 1300×1000 mm sobre el tablero de nogal, adelantado 20 mm, a 1,3 m de la cabeza y 0,15 m por debajo de los ojos. Arriba, una banda de 1240×200 con «BILLAR» y el subtítulo. Debajo, la franja de 7 cartas de 150×225 con un paso de 172 (hueco de 22), de pie sobre el listón. Bajo el listón, 5 filas de 600×66 centradas con un paso de 80 (hueco de 14), que siguen la numeración de las cartas (8 a 12). Al pie, una línea de ayuda de 1240×50.

**Subpaneles** (partida rápida, desafíos, práctica, opciones). La banda «BILLAR» se queda arriba. En el sitio de las cartas se levanta un cartel de 780×180 centrado a 150 mm, de pie sobre el listón como las cartas, con la cabecera dentro. Las filas pasan a la variante densa de 760×54 con un paso de 62 (hueco de 8), hasta 7 filas, numeradas desde 1. Desafíos se pagina: 5 por página, una fila «Página» que se cambia con el joystick y «Volver». Práctica libre lista las cinco mesas solo por su nombre.

**Pausa y fin de partida.** Panel azul de 800×900 con filas de 600×66 y un paso de 80.

El espaciado es pequeño y repetido: la placa empieza a 13 mm del canto de la fila y deja 10 mm arriba y abajo, y el texto arranca 11 mm después de la placa; 12 mm de margen hasta la ventana del arte de la carta, 15 mm hasta el filete interior del cartel, 14 mm entre filas, 8 mm entre filas densas y 22 mm entre cartas. Todo va centrado, en simetría, en el cono frontal del jugador sentado. El mensaje flotante va a 1,1 m (−0,12 m) y solo se recoloca si te giras más de 35°.

### Named Rules
**La regla de la columna única.** Cada panel es una sola columna centrada; la franja de cartas cuenta como una fila (izquierda/derecha se mueve por ella, arriba/abajo sale). El último elemento es siempre la salida: «Volver» o «Salir».

## Elevation & Depth

La profundidad es física y escasa. El lienzo se separa 20 mm del tablero de madera, las cartas y los carteles se apoyan en un listón real y cada pieza deja detrás una sombra suave desplazada hacia abajo a la derecha. El foco no cambia una sombra: despega la pieza. La parte que se eleva (`lift`) sube mientras su sombra, que es hermana suya y no hija, se queda en el sitio, así que el hueco crece y la pieza parece levantarse del tablero. No hay degradados, cristal, desenfoques de fondo, brillos ni componentes Shadow/Outline de uGUI; el canto suave de la sombra va pintado en su propio sprite. La luz cálida que baña el tablero (`LuzMenu`) es iluminación de escena, no un degradado pintado.

### Shadow Vocabulary
- **Sombra suave** (sprite `sombra`: 128 px con un difuminado de 24 px y borde de corte 56; teñida de negro al 40 % y puesta a ×2,5, con el rect 24 mm más grande que la pieza para que quepa el difuminado, que en el lienzo mide unos 10 mm): 8 px abajo a la derecha en cartas y carteles, 6 px en filas (también las de la pausa).
- **Elevación de foco**: las filas suben 5 mm y escalan ×1,03; las cartas suben 40 mm, escalan ×1,12 y se inclinan 8° hacia la cabeza.

### Named Rules
**La regla del foco que despega.** El foco siempre son dos señales a la vez: el relleno oro y la elevación sobre la sombra. Nunca solo color.

**La regla sin brillo.** En la interfaz no hay degradados, cristal, desenfoques de fondo ni emisión; lo único que se difumina es el canto de la sombra. Lo que brilla en el bar es el bar.

## Shapes

Cada pieza es una cartulina troquelada con el canto redondeado y un marco de tinta, sacada de sprites 9-slice con la tinta horneada y el interior blanco. El color de `Image` solo tiñe el relleno; el marco sigue siendo tinta.

- **Marco grueso** (`marco_grueso.png`, 128 px, trazo de 12 px, radio 18, borde de corte 28): el marco de las piezas del menú. A ×1,6 (frente y reverso de la carta, carteles) da unos 7,5 mm de trazo; a ×1,5 (filas del menú y de la pausa), unos 8 mm. Las filas densas lo llevan a ×1,3, unos 9 mm.
- **Marco** (`marco.png`, 64 px, borde de corte 26): radio de 20 px y trazo de 6 px a ×1. Lo llevan los paneles azules de pausa, fin de partida y créditos, el mensaje flotante y los bocadillos; el HUD lo usa a ×1,3 (unos 15/4,6 px).
- **Marco fino** (`marco_fino.png`, 40 px, borde 16): radio de 12 px y trazo de 4 px. Lo usan las placas, la insignia del número de la carta (×1,5, unos 8/2,7 px) y el canal de la barra de potencia (×2).
- **Línea** (`linea.png`, 32 px, borde 12): solo el trazo de tinta, sin relleno. A ×1,6 da el filete de 2,5 px alrededor del arte de la carta, el anillo interior del reverso (a 11 mm del canto) y el filete interior del cartel (a 15 mm).
- **Sombra** (`sombra.png`): ver Elevation & Depth.
- **Círculo** (`circulo.png`): la bola blanca y el punto de mira del HUD. **Pico** (`pico.png`): la cola del bocadillo.

La carta es un rectángulo 2:3 con una ventana de arte 4:5 (118×148, renders de Blender de 640×800 con fondos de tinta plana y personajes con contorno de tinta). El cartel es la misma cartulina en apaisado, 780×180.

## Components

### Buttons
Tiras de cartulina, firmes y táctiles, con su número de lotería.
- **Shape:** marco grueso de tinta con canto redondeado (×1,5 en la fila normal y en la densa).
- **Primary (fila):** relleno cartulina, texto Archivo SemiBold en tinta alineado a la izquierda y placa roja con el número en slab cartulina. La placa empieza a 13 mm del canto, ocupa el alto de la fila menos 20 mm y deja 11 mm hasta el texto.
- **Hover / Focus:** relleno oro, texto en tinta, sube 5 mm y escala ×1,03 con aproximación exponencial (k = 1 − e^(−18·dt)), en tiempo sin escalar. Suena `PlayUiMove` al moverse y `PlayUiConfirm` al aceptar.
- **Disabled:** relleno cartulina apagada, texto tinta apagada, sin elevación.
- **Fila de valor:** «Etiqueta:  ◂ valor ▸» con las flechas dibujadas como sprites (`UiGlyphs.Choice`) en toda fila que se ajusta, también Línea guía y Viñeta de confort; izquierda/derecha cambia el valor y el gatillo lo avanza.
- **Volver:** la última fila de cada subpanel lleva en la placa una «B» en slab cartulina, el botón del mando que hace lo mismo.

### Chips (placa numerada)
- **Style:** rectángulo rojo con marco fino de tinta y número slab en cartulina; 54×46 (42×34 en filas densas).
- **State:** no cambia con el foco; la fila que la contiene es la que cambia.
- **Placa de ajuste:** la fila «Página» de Desafíos lleva la placa en cartulina con las dos flechas dibujadas al 62 %, porque esa fila no se elige por número: se gira con el joystick. En la última página, las filas de desafío sobrantes se ocultan en vez de quedar en blanco.

### Cards / Containers
- **Corner Style:** marco grueso a ×1,6 en cartas y carteles; marco a ×1 en los paneles azules, el mensaje y los bocadillos.
- **Background:** cartulina para las piezas que se leen de cerca; azul reverso para los paneles de pausa, fin de partida y créditos.
- **Shadow Strategy:** sombra suave desplazada (ver Elevation & Depth).
- **Border:** siempre tinta, horneada en el sprite.
- **Internal Padding:** 12 mm hasta la ventana del arte; 15 mm hasta el filete del cartel; 13 mm hasta la placa en las filas.

### Navigation
Solo joystick y gatillo, sin láser. Arriba/abajo elige (umbral 0,6), izquierda/derecha ajusta un valor o recorre la franja de cartas, gatillo/A acepta, B vuelve, Menú pausa. La repetición es de 0,4 s al primer paso y 0,18 s después; el gatillo que abre un panel queda bloqueado 0,3 s para que no lo confirme. Cada panel entra subiendo 20 mm con un fundido de 0,22 s (ease-out cúbico). Al volver a la franja se recupera la última carta enfocada. Al aceptar una carta, el panel se compromete: deja de responder al mando, pero mantiene la carta en alto mientras se voltea.

### Carta de lotería (signature)
La pieza que define el sistema. 150×225, cartulina con marco grueso de tinta (×1,6, unos 7,5 mm), ventana de arte con filete de 2,5 px, insignia cuadrada de 38 px con el número (slab de 24px) solapada en la esquina superior izquierda, el nombre en slab mayúsculas al pie (15 px fijos sin tracking, en dos líneas cuando no cabe) y tres estrellas dibujadas de 18 px (sprites `estrella` / `estrella_vacia` del TMP Sprite Asset «Estrellas»). Al enfocarla se rellena de oro, sube 40 mm, crece un 12 % y se inclina 8° hacia la cabeza, y su sombra suave sube con ella; durante el giro la sombra se estrecha con |cos θ| (`LoteriaCard.shadow`). Al aceptarla, el panel se compromete (`MenuNavigator.Commit`): deja de responder, pero la carta conserva la elevación, la escala y la inclinación del foco, y desde ahí gira 180° en Y en 0,45 s (ease-out cúbico), cambia de cara a 90°, enseña el reverso azul con el número grande y la marca «BILLAR», espera 0,25 s y carga el nivel. Las siete cartas están abiertas desde el principio. (La dirección pedía cartas de unos 22×33 cm y un marco oro al enfocarlas; el build mide 150×225 mm y rellena toda la carta de oro, y aquí manda el build.)

### Cartel de cabecera
El letrero de cada subpanel, de la misma cartulina que las cartas y de pie en el mismo listón. 780×180, relleno cartulina con marco grueso ×1,6, un filete interior de `linea` a 15 mm del canto y la sombra suave de las cartas (8 px). La cabecera va en Alfa Slab One de 64 px en tinta con el material liso: sobre cartulina el slab nunca lleva la sombra roja.

### Mensaje flotante
Cartulina con marco en un lienzo de 1000×150 a 0,75 mm/px y texto Archivo ExtraBold en tinta, centrado. Aparece a 1,1 m con un fundido de 0,25 s mientras sube 18 px (ease-out cúbico), dura 2,8 s y sigue la mirada con pereza (se recoloca a partir de 35° de giro, interpolando a 3/s).

### Bocadillo
Cartulina con marco y una cola (`pico`) en cartulina, con texto Archivo SemiBold en tinta (580×150). Mira siempre al jugador y entra y sale con un fundido de 0,2 s mientras el rival «habla» con sílabas grabadas.

### HUD de apuntado
Placa de cartulina (marco ×1,3) con las etiquetas slab «POTENCIA» y «EFECTO». La barra de potencia se rellena dentro de un canal de marco fino y pasa de oro a rojo según la fuerza: la longitud y el color dicen lo mismo. El indicador de efecto es una bola cartulina con un punto rojo.

### Marcador (pizarra)
Rotulado con tiza sobre la pizarra de la pared: el título en slab cartulina sin sombra, las líneas en Archivo SemiBold. El jugador con turno pasa a oro y el resto se queda en tiza tenue.

## Do's and Don'ts

### Do:
- **Do** enmarcar cada pieza nueva de cartulina con `marco_grueso` (×1,6 en cartas y carteles, ×1,5 en filas), usar `marco_fino` para placas e insignias y `linea` para filetes, todos teñidos con la paleta (relleno cartulina #F3EBD8, marco de tinta horneado).
- **Do** poner bajo cada pieza la sombra suave `sombra` a ×2,5, negro al 40 %, con el rect 24 mm más grande y desplazada 8 px (cartas, carteles) o 6 px (filas) abajo a la derecha, como primer hijo de la parte que se eleva (en la carta, `Cuerpo`), para que suba y se incline con la pieza.
- **Do** marcar el foco con relleno oro #E8B92F más elevación (5 mm y ×1,03 en filas; 40 mm, ×1,12 y 8° en cartas), con aproximación exponencial k = 1 − e^(−18·dt) en tiempo sin escalar.
- **Do** dibujar las estrellas y las flechas con el TMP Sprite Asset «Estrellas» a través de `UiGlyphs` (`estrella`, `estrella_vacia`, `flecha_izq`, `flecha_der`).
- **Do** poner el texto en tinta #1C1A17 sobre cartulina (también las cabeceras de los carteles) y en cartulina #F3EBD8 sobre azul o madera.
- **Do** colgar la cabecera de un subpanel en un cartel de cartulina de pie sobre el listón, con el slab en tinta y sin sombra roja.
- **Do** rotular los titulares en Alfa Slab One mayúscula y escribir las frases en Archivo SemiBold de 23 px o más en el lienzo del menú.
- **Do** hacer los menús como assets (prefabs en `Assets/_Billar/Prefabs/UI`, sprites, fuentes TMP y modelos de Blender), no generados por código al compilar.
- **Do** abrir cada panel subiendo 20 mm con un fundido de 0,22 s y ease-out cúbico.

### Don't:
- **Don't** usar el panel oscuro semitransparente con botones apilados de cualquier juego de Quest.
- **Don't** usar caracteres Unicode ni emoji como iconos (★, ☆, ▸, →); cada icono es un sprite del asset «Estrellas», y donde una frase pediría una flecha se escribe con palabras.
- **Don't** añadir degradados, cristal, desenfoques de fondo, brillos ni emisión a las piezas de la interfaz.
- **Don't** introducir una cuarta tinta: la interfaz es cartulina, tinta, rojo, azul y oro, y la tiza solo vive en la pizarra.
- **Don't** pintar texto ni superficies en blanco puro o negro puro, ni bajar de Archivo SemiBold (600).
- **Don't** usar el sprite `liso` como sombra: no tiene difuminado y deja un canto duro.
- **Don't** poner la sombra roja del material Titulo a un slab que va sobre cartulina.
- **Don't** señalar un estado solo con color: el foco también eleva la pieza y lo deshabilitado también apaga el texto.

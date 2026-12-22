# Somebody's There: pausa, Opcions, final de demo y sonidos

## 1. Copiar los archivos
1. Cierra el Play de Unity, si está en marcha.
2. Descomprime este zip **dentro de la carpeta del proyecto** (la que contiene `Assets`, `Packages` y `ProjectSettings`).
   - Windows preguntará si quieres **reemplazar** `MainMenuManager.cs`, `OptionsManager.cs` y `FlashlightMenu.cs`: di que **sí**.
   - Así se conservan sus `.meta`, y la escena no pierde las referencias.
3. Vuelve a Unity y espera a que compile. La Console no tiene que mostrar errores rojos.

## 2. Montarlo todo con un clic
Menú **Tools > Somebody's There > 1. Muntar-ho tot**.
- Si tienes cambios sin guardar, primero te pregunta si quieres guardarlos.
- Al acabar, sale una ventana con lo que ha hecho:
  - `Assets/Menu/Prefabs/Opcions.prefab`: la pantalla de Opcions nueva.
  - `Assets/Menu/Prefabs/MenuPausa.prefab`: el menú de pausa (lleva dentro el mismo prefab de Opcions).
  - `Assets/Scenes/FinalDemo.unity`: la escena final.
  - **MainMenu** actualizado: Opcions nuevas, sonidos de botones y música de túnel.
  - **Build Settings**: MainMenu queda primera y FinalDemo al final.
- El panel de Opcions viejo **no se borra**: queda desactivado con el nombre `OptionsPanel_ANTIC`. Cuando hayas comprobado que todo va bien, bórralo.

## 3. Poner la pausa en cada nivel
Abre el nivel (ProvesPato, TestPlanta1_V2…) y haz **Tools > Somebody's There > 2. Afegir menú de pausa a l'escena oberta**. Después guarda la escena (Ctrl+S).
- **Esc** pausa y reanuda.
- Si estás en Opcions, Esc vuelve a la pausa.

## 4. Cuando acabe la demo
- Opción A: en el sitio donde acaba la demo, crea un objeto con un **Box Collider** y añádele el componente **ZonaFinalDemo**. Cuando el jugador entre, se carga FinalDemo.
- Opción B: desde cualquier script, llama a `FinalDemo.Carrega();`.

## 5. Comprobar en Play
- **MainMenu:**
  - Suena la música de túnel con eco, entrando poco a poco.
  - Al pasar el ratón por un botón suena un clic suave; al pulsarlo, otro.
  - OPCIONS: el foco de la linterna se hace grande, la oscuridad baja y los fallos se paran.
  - Los sliders y los desplegables funcionan y guardan. El slider de Música baja la música y el de Efectes baja los clics.
  - TORNAR vuelve al menú.
  - JUGAR se pone rojo, se funden la imagen y la música, y carga la partida.
- **Nivel con pausa:**
  - Esc: el juego se para, se oscurece y sale el cursor.
  - CONTINUAR vuelve al juego con el ratón bloqueado como antes.
  - OPCIONS son las mismas que en el menú (los valores se comparten).
  - SORTIR hace un fundido y vuelve al MainMenu.
- **FinalDemo:** se enciende la linterna, se escribe "GRÀCIES PER JUGAR" a máquina, después "CONTINUARÀ..." y aparecen los botones.

## Notas
- Los scripts del menú ahora son: `MainMenuManager`, `MenuNavigation`, `OptionsManager`, `FlashlightMenu` (solo la linterna), `BotonsMenu` (hover, corchetes y sonidos), `MusicaMenu`, `MenuPausa`, `FinalDemo`, `ZonaFinalDemo` y `Volums`.
- Antes, el slider de **Música** controlaba el volumen de todo el juego. Ahora controla la música del menú. Si alguien del grupo quiere que un sonido del juego siga los sliders, puede multiplicar su volumen por `Volums.Musica` o por `Volums.Efectes`.
- Durante la pausa se desactivan `HorrorPlayerController` y `DynamoFlashlight`, para que la cámara no se mueva. Si hay más scripts que leen el ratón o el teclado, añade su nombre en **Components A Desactivar** del componente MenuPausa (en el prefab).
- Esc también sirve para salir de los agujeros para mirar (peephole). Si se pulsa allí, sale del agujero y además pausa.
- Si quieres que SORTIR de la pausa cierre el juego en lugar de volver al menú, marca **Sortir Del Joc** en MenuPausa.

## Créditos que hay que añadir a CREDITOS-Y-LICENCIAS.md
- `rollover2.wav`, `click3.wav` y `click4.wav`: Kenney, «UI SFX Set», CC0 (licencia en `Assets/Menu/Audio/Kenney_UI_SFX_LICENSE.txt`).
- `dungeon_ambient_1_0.ogg` y `atmo.mp3`: ya estaban en los créditos.
- El eco es el filtro de reverberación que trae Unity (AudioReverbFilter): no es ningún archivo nuevo.

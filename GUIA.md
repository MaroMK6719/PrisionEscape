# Guía rápida · Prison Escape (PLATYBYTES)

Repositorio común del equipo: aquí está el **proyecto de Unity completo** con los minijuegos de *Prison Escape*. Cada minijuego vive en su propia carpeta dentro de `Assets/Platybytes/`.

## Requisitos

- **Unity 6000.6.6f1** (la misma versión para todo el equipo, instalada desde Unity Hub).
- **Git** o **GitHub Desktop**.
- Para probar en el móvil: módulo **Android Build Support** (con OpenJDK y Android SDK & NDK).

## Estructura

```
Assets/Platybytes/
├── Comun/               Menú principal y flujo de la partida (escena Menu.unity)
├── PressTheButton/      Minijuego de las flechas (script + escena PressTheButton.unity)
├── PetaDrones/          Minijuego de realidad virtual (scripts + escena)
├── MataGuardias/        Minijuego de realidad aumentada (scripts + menú del editor)
└── RescataLaLlave/      Minijuego del laberinto (scripts + menú del editor)
ProjectSettings/         Configuración común del proyecto
Packages/                Paquetes del proyecto (URP, Input System, TextMeshPro...)
```

## 1. Descargar y abrir el proyecto

1. Clona el repositorio:
   ```
   git clone https://github.com/MaroMK6719/PrisionEscape.git
   ```
   (o en GitHub Desktop: **File > Clone repository**).
2. En **Unity Hub**, pulsa **Add > Add project from disk** y elige la carpeta clonada.
3. Ábrelo y espera a que Unity importe todo (la primera vez tarda unos minutos).

## 2. Jugar la partida completa (menú)

1. La primera vez, pulsa **Platybytes > Menú > Crear escena del menú**. Crea la escena `Menu`, la de Rescata la llave si faltaba, y ordena las escenas de la build: **Menu**, **PressTheButton**, **RescataLaLlave**, **PetaDrones**, **MataGuardias** y **PrisonRun**.
2. Con la escena `Menu` abierta, pulsa **Play** y después **JUGAR**.

La partida sigue el orden de la historia de la fuga: **1. Press the Button!** (abrir la celda) → **2. Rescata la llave** (la llave del tejado) → **3. Peta Drones VR** (los drones del perímetro) → **4. Mata Guardias AR** (la torre de control) → **5. Prison Run** (la huida en coche; una sola vida: si te pillan, se acaba la fuga) → vuelta al menú con el resultado. Hay **3 vidas para toda la partida**. Al acabar cada prueba aparece una pantalla con la historia y los botones **SIGUIENTE PRUEBA** (o **REINTENTAR**) y **MENÚ**. Al probar una prueba suelta desde el menú, salen **REINTENTAR** y **MENÚ**.

## 3. Probar cada minijuego por separado

**Press the Button! (flechas):** abre `Assets/Platybytes/PressTheButton/PressTheButton.unity` y pulsa **Play**.

**Rescata la llave (laberinto):**
1. Pulsa **Platybytes > Rescata la llave > Crear escena** en la barra de menús (solo la primera vez).
2. Pon la vista **Game** en horizontal (por ejemplo, **1920x1080**) y pulsa **Play**.
3. En el ordenador se juega con las flechas o **WASD**; en el móvil, inclinando el teléfono.

**Mata Guardias AR:** se prepara una sola vez (apartado 4). En el editor se juega en **modo simulación**, sobre una mesa virtual: **clic** sobre un guardia para noquearlo y **tecla G** o **clic derecho** para la granada de gas. En el móvil se usa la cámara de verdad.

## 4. Preparar la realidad aumentada (una sola vez)

1. **Window > Package Manager > Unity Registry**: instala **AR Foundation** y **Google ARCore XR Plugin**.
2. **Edit > Project Settings > XR Plug-in Management**: en la pestaña de **Android** (el robot), marca **Google ARCore**.
3. En **XR Plug-in Management > Project Validation**, pulsa **Fix All** si aparece algún aviso.
4. Pulsa **Platybytes > Mata Guardias > Crear escena** y después **Platybytes > Menú > Crear escena del menú** para ordenar la build.
5. Sube con Git los cambios que se han generado (`Packages`, `ProjectSettings`, `Assets/XR` y la escena nueva).

Sin estos pasos el minijuego funciona igual, pero solo en modo simulación.

## 5. Probar en el móvil (opcional)

1. En el móvil Android, activa las **Opciones de desarrollador** y la **Depuración USB**, y conéctalo por USB.
2. En Unity: **File > Build Profiles > Android > Switch Platform**.
3. En **Scene List**, comprueba que `Menu` es la primera escena (o deja primera la que quieras probar sola).
4. Desmarca **Export Project**, elige tu móvil en **Run Device** y pulsa **Build And Run**.

## 6. Normas para trabajar juntos

- **Cada uno trabaja solo en su carpeta** de `Assets/Platybytes/`. No edites la escena ni los scripts de otro minijuego.
- **Antes de empezar:** `git pull` (o **Fetch origin > Pull origin** en GitHub Desktop).
- **Al terminar:** `git add`, `git commit` y `git push` (o **Commit to main > Push origin**).
- **No subas archivos desde la web de GitHub:** se salta las subcarpetas y deja todo en la raíz.
- Sube siempre los archivos **`.meta`** junto a sus archivos. Nunca subas `Library`, `Temp`, `Logs`, `Build` ni `.apk` (el `.gitignore` ya los excluye).

## Si algo falla

| Problema | Solución |
| --- | --- |
| Unity avisa de que la versión es distinta | Instala **6000.6.6f1** desde Unity Hub y abre el proyecto con ella. |
| No aparece el menú **Platybytes** o hay errores de `InputSystem` / `TMPro` | Abre **Window > General > Console**. Si faltan paquetes, comprueba que la carpeta `Packages` está en el repositorio. |
| Sale «Missing script» | Faltan archivos `.meta`. Haz `git pull` de nuevo y, en Rescata la llave, borra la escena y créala otra vez con el menú **Platybytes**. |
| La bola del laberinto va al revés en el móvil | En `RescataLaLlave/Scripts/RescataLaLlave.cs`, pon `InvertirX` o `InvertirY` a `true`. |
| En el móvil, Mata Guardias no encuentra la mesa | Mueve el móvil despacio apuntando a una superficie con textura y buena luz (las mesas lisas o blancas cuestan). Cuando aparece el círculo amarillo, toca la pantalla. |
| En el móvil, la cámara sale en negro en Mata Guardias | Si el proyecto usa un asset de URP, añade **AR Background Renderer Feature** a su *Renderer*. Comprueba también que ARCore está marcado (apartado 4). |
| Error al hacer `git push` porque hay cambios nuevos | Haz `git pull` primero y después `git push`. |

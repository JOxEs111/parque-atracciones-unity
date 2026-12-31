# CLAUDE.md

## Proyecto
- Práctica de Unity 6000.6.12f1 (URP) con build WebGL publicada en Unity Play.
- Espacio: entrada, avenida, fuente, Top Spin y La Lanzadera del Parque de Atracciones de Madrid (~5.460 m²).
- Interactivos: La Lanzadera y la fuente; Top Spin solo si da tiempo.
- Escala: 1 unidad = 1 m. Módulo base: 2x2 m.

## Estructura
- `Assets/Prefabs`, `Assets/Scenes`, `Assets/Scripts`.
- Documentación en `docs/`.

## Restricciones
- Los prefabs estructurales son propios. De terceros solo texturas, materiales y sonidos, con su licencia anotada en `README.md`.
- Sin plantillas completas de locomoción, interacción ni interfaz.
- No editar a mano archivos `.unity` ni `.prefab`: se generan con scripts de Editor.
- Muestrario.unity solo lo commitea el responsable de la base; los demás pueden regenerarlo para probar, pero no incluirlo en sus commits.

## Git
Flujo
- Nadie commitea directamente en main. main debe abrir en Unity sin errores.
- Cada tarea va en su propia rama, creada desde main actualizado (git switch main, git pull, git switch -c <rama>).
- Nombres de rama: faseN/tema (por ejemplo fase2/edificios); para documentación y configuración, docs/tema.

Commits
- Pequeños y frecuentes, cada vez que algo funcione, con la identidad git local y sin Co-Authored-By.
- Antes de commitear: recordarme guardar en Unity (Ctrl+S y File > Save Project) y revisar git status.
- git add solo de los archivos de la tarea, siempre con sus .meta. Si Unity ha modificado archivos ajenos a la tarea, no añadirlos.
- No subir Library, Temp, Obj, Logs, Build, Builds ni Data.
- Preguntar antes de hacer push.

Integración
- Antes del Pull Request: git fetch, git merge origin/main (no rebase), probar en Unity y subir.
- El PR a main se fusiona con "Create a merge commit", sin squash, y después se borra la rama.

Conflictos
- git merge --abort y avisarme para hablar con el responsable del archivo.
- En .unity, .prefab y .asset no se mezclan líneas a mano: se conserva la versión del responsable y, si hace falta, se regenera.

Prohibido
- git push --force, git reset --hard y git add -f.
- git restore descarta cambios sin commitear: enseñar antes git diff y preguntar.

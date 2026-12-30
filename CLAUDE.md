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

## Git
- Commits pequeños, sin `Co-Authored-By`, con la identidad git local.
- Preguntar antes de hacer push.

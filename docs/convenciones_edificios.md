# Convenciones de los prefabs de edificios (E1-E9)

Lo que `GeneradorEscena.cs` (menú **Parque > 4. Escena**) espera de cada prefab. Si se cumple, las piezas encajan sin huecos ni solapes y no hay que tocar el generador.

## Reglas comunes

- Ruta: `Assets/Prefabs/Edificios/<código>.prefab`, con el código exacto (`E1`, `E2`...). Se busca por ese nombre.
- Generados con `UtilPrefabs` y los materiales comunes. Escala de la raíz: 1.
- Pivote en el suelo de la pieza (Y = 0) y centrado en su ancho.
- Con rotación 0, el exterior mira a **+Z**. El generador gira la pieza en Y (0 = +Z, 90 = +X, 180 = -Z, 270 = -X).
- Colliders solo de caja (`UtilPrefabs.Colision`) y sin salir de las medidas de la pieza.

## Paredes: E1-E6

El pivote está en la **cara exterior**, no en el centro del grosor. La cara exterior cae sobre la línea de la huella y el grosor va hacia dentro del edificio.

| Código | Pieza | Ancho (X) | Alto (Y) | Grosor (Z) |
|---|---|---|---|---|
| E1 | Pared | 2 m: de -1 a 1 | 3,5 m: de 0 a 3,5 | 0,2 m: de -0,2 a 0 |
| E2 | Esquina | **1,8 m**: de -0,9 a 0,9 | igual | igual |
| E3 | Pared con hueco | igual que E1 | igual | igual |
| E4 | Pared acristalada | igual que E1 | igual | igual |
| E5 | Puerta | igual que E1 | igual | igual |
| E6 | Ventana | igual que E1 | igual | igual |

- **Collider:** una caja con las medidas de la tabla. También en E3 y E5: los edificios no son visitables y sus huecos no se cruzan.
- **Relieve exterior** (marcos, tiradores, mostrador de E3): puede salir hasta 0,3 m hacia +Z, sin collider, y sin llegar a los extremos en X.
- Nada debe sobresalir de los extremos en X ni por encima de 3,5 m: ahí empiezan la pieza vecina y el tejado.

### Cómo funciona E2

E2 **no tiene forma de L**. Es una pared recta 0,2 m más corta que E1 y simétrica, con el mismo material.

- En una esquina saliente, las dos paredes ocuparían el mismo cuadrado de 0,2 x 0,2 m. Una de ellas se lo queda y la otra es E2, que termina a tope contra su cara interior.
- El generador elige cuál de las dos es E2 (nunca un tramo con puerta, ventana u otro módulo) y la desplaza 0,1 m para alejarla de la esquina.
- En una esquina entrante no hace falta E2: las dos E1 se tocan por la arista.
- Una L de 2 + 2 m no serviría: hay lados de 2 m entre dos esquinas, como los de la caseta de Top Spin, y las L se solaparían.

```text
        exterior
  +------------------+
  |   E1 (2 m)       |   E1 llega hasta la esquina
  +--------------+---+
                 |   |
      interior   | E2|   E2 (1,8 m) empieza bajo E1
                 |   |
```

## Cubiertas: E7 y E8

| Código | Pieza | Planta | Alto | Pivote | Dónde se coloca |
|---|---|---|---|---|---|
| E7 | Tejado | 2 x 2 m exactos, sin vuelo | 0,5 m | centro de la base | una por celda de la huella, en Y = 3,5 |
| E8 | Cúpula | libre, recomendada 4 x 4 m | 3 m | centro de la base | Templete en Y = 3,5; Tienda en Y = 4, sobre el tejado |

- E7 lleva una caja de 2 x 0,5 x 2 m. Se repite en todas las celdas, así que debe quedar bien junto a otra igual: plana o sin bordes marcados.
- El generador **escala** E8 en X y Z hasta 10 x 16 m (Templete) o 4 x 4 m (Tienda), midiendo sus renderers; la altura no cambia. Una caja basta como collider.

## Marquesina: E9

- Placa de 2 x 2 m exactos con la cara superior en Y = 3 y un canto de 0,2 m (de 2,8 a 3). Pivote en el centro de la planta, en el suelo (Y = 0).
- Collider: solo la placa.
- **Sin postes.** Se coloca una por celda y los postes caerían sobre las máquinas expendedoras o junto a los tornos. Si se quieren apoyos, hay que darles posición propia en `layout.json`.

## Cómo comprobarlo

1. Genera los prefabs y ejecuta **Parque > 4. Escena**.
2. En la consola no debe salir el aviso de prefabs que faltan ni el de solapes entre piezas.
3. Recorre las esquinas en la vista de escena: no debe verse el interior.

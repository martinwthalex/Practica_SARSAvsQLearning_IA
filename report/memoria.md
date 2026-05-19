# Práctica 3 - Aprendizaje por Refuerzo

SARSA vs Q-Learning sobre un laberinto 5x5  
Inteligencia Artificial Avanzada  
Curso 2025-2026

Autores: Alejandro Martín, Alvaro Camas y Andrés Luque 

## 1. Planteamiento

La práctica consiste en entrenar un agente que se mueve por un laberinto 5x5. El agente empieza en la casilla `S`, debe llegar a `G` y aprende a partir de recompensas, no a partir de una ruta escrita a mano.

El problema se ha modelado como aprendizaje por refuerzo tabular. Cada celda del mapa es un estado. Las acciones posibles son cuatro: `Up`, `Right`, `Down` y `Left`. Si una acción choca contra un muro, el agente permanece en la misma celda y recibe el coste normal de movimiento. Llegar a la meta termina el episodio.

El objetivo principal no era solo que el agente encontrara un camino, sino comparar dos algoritmos parecidos en apariencia pero distintos en su comportamiento:

- Q-Learning, que aprende una política greedy respecto a la tabla Q aunque durante el entrenamiento explore.
- SARSA, que aprende usando la acción realmente elegida por la política epsilon-greedy.

Esa diferencia importa poco en un mapa limpio. Se vuelve más interesante cuando hay riesgo, porque SARSA incorpora el coste real de explorar cerca de zonas peligrosas.

## 2. Entorno y recompensas

El mapa base tiene 25 estados. Las paredes interiores son fijas y las exteriores se crean automáticamente. La configuración por defecto es:

| Elemento | Valor |
|---|---:|
| Recompensa por movimiento | -1 |
| Recompensa por llegar a meta | 100 |
| Número de acciones | 4 |
| Número de episodios por experimento | 500 |
| Máximo de pasos por episodio | 500 |

También se ha implementado un segundo mapa con celdas especiales:

- `X`: pozo. Al entrar, el episodio puede terminar con una penalización fuerte.
- `$`: moneda. Al entrar, el agente obtiene un bonus adicional.

Las monedas se tratan como recogibles de un solo uso dentro de cada episodio. Esto evita que el agente aprenda bucles artificiales para sumar recompensa sin avanzar hacia la meta. Es una decisión importante: si la moneda pudiera recogerse infinitas veces, la tarea dejaría de ser realmente "llegar a G".

## 3. Implementación

La solución mantiene separadas las tres piezas principales:

- `Maze`: define el entorno, paredes, recompensas, meta, pozos, monedas y carga desde fichero.
- `LearningAgent`: contiene la tabla Q, selecciona acciones y aplica SARSA o Q-Learning.
- `Experiment`: ejecuta episodios, decae epsilon y calcula métricas.

La regla de Q-Learning implementada es:

```text
Q(s,a) <- Q(s,a) + alpha * [r + gamma * max Q(s',a') - Q(s,a)]
```

La regla de SARSA implementada es:

```text
Q(s,a) <- Q(s,a) + alpha * [r + gamma * Q(s',a') - Q(s,a)]
```

En los estados terminales no se suma valor futuro. Esto evita que la meta o la muerte por pozo arrastren valores inexistentes desde el siguiente estado.

La política de entrenamiento es epsilon-greedy. Al principio explora mucho y al final explora menos. Si varias acciones tienen el mismo valor Q, se desempata aleatoriamente; esto evita que al comienzo todas las decisiónes se inclinen por la primera acción del enum.

## 4. Opcionales implementados

### 4.1 Mapas desde fichero

Se ha implementado `Maze.LoadFromFile(path)`. El fichero permite definir:

- tamaño del mapa
- posición inicial
- posición de la meta
- pozos
- monedas
- paredes por celda

El proyecto incluye `mapa_ejemplo.txt`. El cargador acepta tanto filas compactas, por ejemplo `..R..`, como celdas separadas por espacios cuando una casilla necesita varias paredes, por ejemplo `. UR . D L`.

### 4.2 Pozos y monedas

El entorno extendido incluye riesgo y recompensa intermedia. Este apartado es el que hace más visible la diferencia entre SARSA y Q-Learning.

En el mapa con peligros usado para el benchmark:

- hay un pozo en la posición `(2,2)` con probabilidad de muerte `0.5`;
- hay una moneda de bonus `15` en `(0,4)`;
- hay una moneda de bonus `5` en `(3,1)`.

El pozo no siempre mata. Esa incertidumbre deja espacio a una política más agresiva, que puede intentar pasar por zonas cercanas si la recompensa esperada lo compensa.

## 5. Diseño experimental

Se han ejecutado experimentos sobre dos mapas:

- `base`: mapa original sin pozos ni monedas;
- `hazards`: mapa extendido con pozo y monedas.

Para cada mapa se han probado tres configuraciones. Cada configuración se ha ejecutado con los dos algoritmos y cinco semillas distintas.

| Configuración | alpha | gamma | epsilon inicial | epsilon final | Episodios |
|---|---:|---:|---:|---:|---:|
| config_a | 0.10 | 0.95 | 1.00 | 0.05 | 500 |
| config_b | 0.20 | 0.95 | 1.00 | 0.01 | 500 |
| config_c | 0.10 | 0.80 | 1.00 | 0.05 | 500 |

Semillas usadas:

```text
42, 101, 202, 303, 404
```

Las métricas de la tabla siguiente se calculan sobre los últimos 50 episodios y después se promedian entre las cinco semillas.

## 6. Resultados numéricos

| Mapa | Configuración | Algoritmo | éxito últimos 50 (%) | Pasos medios | Recompensa media | Tiempo medio (ms) |
|---|---|---|---:|---:|---:|---:|
| base | config_a | Q-Learning | 100.0 | 8.896 | 92.104 | 2.2 |
| base | config_a | SARSA | 100.0 | 8.860 | 92.140 | 1.4 |
| base | config_b | Q-Learning | 100.0 | 8.448 | 92.552 | 1.4 |
| base | config_b | SARSA | 100.0 | 8.472 | 92.528 | 1.0 |
| base | config_c | Q-Learning | 100.0 | 8.832 | 92.168 | 1.0 |
| base | config_c | SARSA | 100.0 | 8.844 | 92.156 | 1.0 |
| hazards | config_a | Q-Learning | 98.4 | 8.860 | 93.520 | 1.0 |
| hazards | config_a | SARSA | 100.0 | 9.080 | 92.220 | 1.0 |
| hazards | config_b | Q-Learning | 99.6 | 8.476 | 96.564 | 1.0 |
| hazards | config_b | SARSA | 100.0 | 8.552 | 92.448 | 1.0 |
| hazards | config_c | Q-Learning | 99.2 | 8.904 | 95.096 | 1.0 |
| hazards | config_c | SARSA | 100.0 | 9.000 | 92.060 | 1.0 |

En el mapa base, los dos algoritmos terminan prácticamente empatados. Tiene sentido: no hay una zona peligrosa que castigue la exploración. Casi cualquier camino razonable hacia la meta acaba convergiendo a una política muy parecida.

En el mapa con peligros aparece una diferencia más clara. Q-Learning obtiene más recompensa media en las tres configuraciones con `hazards`, sobre todo en `config_b`. SARSA conserva una tasa de éxito ligeramente más estable, siempre del 100% en estos resultados. La lectura que hago es esta: Q-Learning aprende una política algo más ambiciosa respecto al valor esperado, mientras que SARSA queda más condicionado por las acciones exploratorias que realmente ejecuta durante el entrenamiento.

## 7. Curvas de aprendizaje

Las curvas estan promediadas sobre cinco semillas y suavizadas con una media móvil de 15 episodios. El suavizado no cambia los datos de las tablas; solo hace que las figuras se lean mejor.

### 7.1 Mapa base

#### Configuración A

![Recompensa base config A](figures/base_config_a_reward.svg)

![Pasos base config A](figures/base_config_a_steps.svg)

#### Configuración B

![Recompensa base config B](figures/base_config_b_reward.svg)

![Pasos base config B](figures/base_config_b_steps.svg)

#### Configuración C

![Recompensa base config C](figures/base_config_c_reward.svg)

![Pasos base config C](figures/base_config_c_steps.svg)

### 7.2 Mapa con peligros

#### Configuración A

![Recompensa hazards config A](figures/hazards_config_a_reward.svg)

![Pasos hazards config A](figures/hazards_config_a_steps.svg)

#### Configuración B

![Recompensa hazards config B](figures/hazards_config_b_reward.svg)

![Pasos hazards config B](figures/hazards_config_b_steps.svg)

#### Configuración C

![Recompensa hazards config C](figures/hazards_config_c_reward.svg)

![Pasos hazards config C](figures/hazards_config_c_steps.svg)

En las gráficas del mapa base se ve una caida rapida de los pasos por episodio. Al principio hay exploracion casi aleatoria; hacia el final, con epsilon bajo, el agente repite una ruta corta.

En `hazards`, las curvas son algo más irregulares. No es raro: el pozo tiene probabilidad de muerte, y las monedas introducen recompensas intermedias. Una misma ruta puede salir muy bien o terminar mal dependiendo de la transición concreta.

## 8. Políticas finales

Las siguientes políticas son ejemplos representativos de `config_b` con semilla `42`. Uso esta configuración porque fue la más rápida en el mapa base y también dio la mayor recompensa media de Q-Learning en el mapa con peligros.

### 8.1 Mapa base - Q-Learning

```text
+---+---+---+---+---+
| v   v | v   v   v |
+   +   +   +   +   +
| v | v   >   >   v |
+   +   +---+   +   +
| v   v | v   >   v |
+   +   +   +---+   +
| v | >   v | v   v |
+   +---+   +   +   +
| >   >   >   >   G |
+---+---+---+---+---+
```

### 8.2 Mapa base - SARSA

```text
+---+---+---+---+---+
| v   v | >   v   v |
+   +   +   +   +   +
| v | v   >   >   v |
+   +   +---+   +   +
| v   v | v   >   v |
+   +   +   +---+   +
| v | >   v | v   v |
+   +---+   +   +   +
| >   >   >   >   G |
+---+---+---+---+---+
```

En el mapa base las políticas son casi iguales. La diferencia de la primera fila no cambia mucho el resultado final, porque ambas terminan llevando al agente hacia la zona inferior derecha.

### 8.3 Mapa con peligros - Q-Learning

```text
+---+---+---+---+---+
| v   v | >   >   v |
+   +   +   +   +   +
| v | v   >   v   v |
+   +   +---+   +   +
| >   v | X   >   v |
+   +   +   +---+   +
| v | >   v | v   v |
+   +---+   +   +   +
| >   >   >   >   G |
+---+---+---+---+---+
```

### 8.4 Mapa con peligros - SARSA

```text
+---+---+---+---+---+
| v   < | >   ^   v |
+   +   +   +   +   +
| v | v   >   >   v |
+   +   +---+   +   +
| v   < | X   >   v |
+   +   +   +---+   +
| v | >   v | >   v |
+   +---+   +   +   +
| >   >   >   >   G |
+---+---+---+---+---+
```

Aquí si aparece una diferencia más interesante. Q-Learning toma decisiones que maximizan el valor de la mejor acción futura. SARSA, al actualizar con la acción que realmente ejecuta, queda más expuesto al coste de explorar cerca del pozo. Por eso puede aprender rutas algo más conservadoras en zonas donde una acción exploratoria mala tiene consecuencias.

No afirmaría que en este mapa la diferencia sea extrema. El laberinto es pequeño, el pozo solo tiene probabilidad de muerte `0.5` y hay monedas que compensan parte del riesgo. Aun así, los resultados ya muestran el patrón esperado: Q-Learning saca más recompensa media en `hazards`, mientras SARSA mantiene el éxito más estable.

## 9. Efecto de gamma

La configuración C usa `gamma = 0.80`, frente a `gamma = 0.95` en A y B. Al bajar gamma, el agente valora menos las recompensas lejanas. Dicho de forma simple: mira menos a largo plazo.

En el mapa base no cambia demasiado el resultado final. La meta está cerca, el mapa es pequeño y no hay recompensas intermedias. Por eso `config_c` sigue llegando al 100% de éxito con ambos algoritmos.

En `hazards`, bajar gamma reduce un poco la ventaja de planificar a largo plazo, pero no destruye el aprendizaje. Q-Learning mantiene recompensas medias altas: `95.096` en `config_c`, frente a `96.564` en `config_b`. SARSA se queda cerca de `92`, con pequeñas variaciones. Mi interpretación es que el mapa no es lo bastante grande para que gamma cambie radicalmente la política, pero si se nota en la forma de valorar monedas, riesgo y meta.

## 10. Respuestas a las preguntas de comparativa

### Qué algoritmo aprende más rápido en el mapa base

En el mapa base no hay una diferencia fuerte. Ambos llegan al 100% de éxito en los últimos 50 episodios para las tres configuraciónes. Si miramos pasos medios, `config_b` es la mejor: Q-Learning obtiene `8.448` pasos medios y SARSA `8.472`. La diferencia es mínima.

Mi conclusión es que, en este mapa concreto, ninguno domina de forma clara. Q-Learning puede converger algo más directo en algunas semillas porque usa el máximo valor futuro, pero SARSA no queda atrás porque el entorno no castiga demasiado la exploración.

### Si las políticas finales son idénticas

No son exactamente idénticas, aunque en el mapa base terminan siendo muy parecidas. En el mapa con peligros hay más diferencias locales, sobre todo alrededor del pozo y de las monedas.

La razon es la actualización. Q-Learning actualiza suponiendo que en el siguiente estado se tomará la mejor acción. SARSA actualiza usando la acción que se ha elegido de verdad, que durante el entrenamiento puede ser exploratoria. Eso hace que SARSA internalice mejor el riesgo de desviarse.

### Cómo afecta gamma al horizonte

Un gamma alto mantiene mucho peso en recompensas futuras. El agente está más dispuesto a seguir rutas que no dan recompensa inmediata si conducen a una buena recompensa después.

Un gamma más bajo vuelve al agente más miope. En mapas pequeños puede seguir funcionando bien, pero en mapas grandes o con recompensas intermedias mal colocadas podría preferir decisiones que parecen buenas a corto plazo y no tanto a largo plazo.

## 11. Archivos generados

Los datos crudos estan en:

```text
results/benchmark/
```

Los resumenes principales son:

```text
results/benchmark/summary_by_seed.csv
results/benchmark/summary_averages.csv
```

Las figuras de esta memoria se han generado desde los CSV con:

```text
python scripts/generate_report_figures.py
```

Esto permite regenerarlas si se cambian semillas, configuraciones o recompensas.

## 12. Conclusiones

La práctica confirma la diferencia clásica entre SARSA y Q-Learning. En el mapa base, donde no hay riesgo real, los dos algoritmos se comportan casi igual. Los dos aprenden rutas cortas y alcanzan el 100% de éxito.

En el mapa con peligros, Q-Learning obtiene más recompensa media. SARSA mantiene una tasa de éxito ligeramente más solida. No es una contradicción: Q-Learning aprende una política más optimista respecto al mejor futuro posible, mientras SARSA aprende teniendo en cuenta la política exploratoria que sigue durante el entrenamiento.

Para una práctica de videojuegos, esta diferencia es bastante útil. Si se quiere un NPC que busque rutas eficientes y acepte riesgo, Q-Learning encaja bien. Si se quiere un comportamiento más prudente cuando hay peligro cerca, SARSA tiene más sentido.

## 13. Bibliografía

- Sutton, R. S. y Barto, A. G. Reinforcement Learning: An Introduction. Segunda edición. MIT Press, 2018. Capitulo 6.
- Transparencias de la asignatura Inteligencia Artificial Avanzada, Tema 4: Aprendizaje por Refuerzo.

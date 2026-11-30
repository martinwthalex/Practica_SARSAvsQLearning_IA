# SARSA vs Q-Learning

Práctica de **Inteligencia Artificial Avanzada** (curso 2025-2026): un agente aprende a salir de un laberinto 5x5 mediante aprendizaje por refuerzo tabular, comparando **SARSA** (on-policy) y **Q-Learning** (off-policy).

Autores: Alejandro Martín, Álvaro Camas y Andrés Luque.

## Qué hace

- El agente parte de `S`, debe llegar a `G` y aprende solo a partir de recompensas (`-1` por movimiento, `+100` al llegar a la meta).
- Cuatro acciones (`Up`, `Right`, `Down`, `Left`); chocar con un muro deja al agente en la misma celda.
- Política **epsilon-greedy** con decaimiento de epsilon y desempate aleatorio entre acciones con el mismo valor Q.
- Dos entornos:
  - `base`: laberinto sin peligros.
  - `hazards`: añade un **pozo** (`X`, muerte con probabilidad configurable) y **monedas** (`$`, bonus de un solo uso por episodio).
- Carga de mapas propios desde fichero de texto (`mapa_ejemplo.txt`).
- Visualización en consola de la tabla Q, un mapa de calor de valores y la política final.
- Exportación de métricas por episodio a CSV y modo benchmark automático.

Reglas de actualización implementadas:

```text
Q-Learning: Q(s,a) <- Q(s,a) + α [r + γ · max Q(s',a') - Q(s,a)]
SARSA:      Q(s,a) <- Q(s,a) + α [r + γ · Q(s',a')     - Q(s,a)]
```

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download)

## Uso

Modo interactivo (pide algoritmo, hiperparámetros, mapa y recompensas; Enter acepta el valor por defecto):

```bash
dotnet run
```

Benchmark completo (2 mapas × 3 configuraciones × 2 algoritmos × 5 semillas):

```bash
dotnet run -- --benchmark
```

Los resultados se guardan en `results/benchmark/` (CSV por ejecución, tablas Q, heatmaps, políticas y los resúmenes `summary_by_seed.csv` y `summary_averages.csv`).

## Formato de mapa

```text
5 5              # filas columnas
@start 0 0
@goal 4 4
@pit 2 2 0.5     # fila columna probabilidad_de_muerte
@coin 0 4 15     # fila columna bonus
..R..            # una línea por fila; letras U R D L = paredes de la celda
.R...
..RD.
.RR..
..U..
```

## Resultados

Media de los últimos 50 episodios sobre 5 semillas (500 episodios por ejecución):

| Mapa | Config (α, γ, ε final) | Algoritmo | Éxito | Pasos | Recompensa |
|---|---|---|---:|---:|---:|
| base | B (0.2, 0.95, 0.01) | Q-Learning | 100 % | 8.45 | 92.55 |
| base | B (0.2, 0.95, 0.01) | SARSA | 100 % | 8.47 | 92.53 |
| hazards | B (0.2, 0.95, 0.01) | Q-Learning | 99.6 % | 8.48 | 96.56 |
| hazards | B (0.2, 0.95, 0.01) | SARSA | 100 % | 8.55 | 92.45 |

- En el mapa **base** ambos algoritmos convergen prácticamente a la misma política.
- En el mapa con **peligros**, Q-Learning obtiene más recompensa media (rutas más ambiciosas cerca del pozo), mientras que SARSA, al aprender con la acción exploratoria realmente ejecutada, mantiene un 100 % de éxito con rutas más conservadoras.

El análisis completo, las curvas de aprendizaje y las políticas finales están en la memoria: [`report/memoria.md`](report/memoria.md) ([PDF](report/memoria.pdf)).

## Estructura

```text
Program.cs           Entrada interactiva y modo benchmark
Maze.cs              Entorno: paredes, recompensas, pozos, monedas, carga desde fichero
LearningAgent.cs     Tabla Q, selección de acciones, actualización SARSA / Q-Learning
Experiment.cs        Bucle de episodios, decaimiento de epsilon, métricas y CSV
BenchmarkRunner.cs   Batería de experimentos y resúmenes
Visualizer.cs        Tabla Q, heatmap y política en consola
report/              Memoria y figuras
results/benchmark/   Datos crudos de los experimentos
```

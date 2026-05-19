import csv
from pathlib import Path


# Raiz del proyecto usada para localizar datos y guardar figuras.
PROJECT_ROOT = Path(__file__).resolve().parents[1]

# Carpeta con los CSV generados por el benchmark.
BENCHMARK_DIR = PROJECT_ROOT / "results" / "benchmark"

# Carpeta donde se escriben las figuras de la memoria.
FIGURES_DIR = PROJECT_ROOT / "report" / "figures"

# Semillas usadas en la bateria experimental.
SEEDS = [42, 101, 202, 303, 404]

# Algoritmos comparados en cada grafica.
ALGORITHMS = ["QLearning", "Sarsa"]

# Colores fijos para leer las graficas de forma consistente.
COLORS = {
    "QLearning": "#2563eb",
    "Sarsa": "#dc2626",
}


def read_episode_series(map_name, config_name, algorithm, metric):
    """Lee las series por episodio de las cinco semillas."""
    file_algorithm = algorithm.lower()
    series = []

    for seed in SEEDS:
        csv_path = BENCHMARK_DIR / map_name / config_name / f"{file_algorithm}_seed{seed}.csv"
        values = []

        with csv_path.open("r", encoding="utf-8-sig", newline="") as csv_file:
            reader = csv.DictReader(csv_file)
            for row in reader:
                values.append(float(row[metric]))

        series.append(values)

    return series


def average_series(series):
    """Calcula la media episodio a episodio entre semillas."""
    length = min(len(values) for values in series)
    averaged = []

    for index in range(length):
        averaged.append(sum(values[index] for values in series) / len(series))

    return averaged


def moving_average(values, window_size=15):
    """Suaviza una curva para que la tendencia se vea sin tanto ruido."""
    smoothed = []

    for index in range(len(values)):
        start = max(0, index - window_size + 1)
        window = values[start:index + 1]
        smoothed.append(sum(window) / len(window))

    return smoothed


def scale_points(values, min_value, max_value, width, height, margin):
    """Convierte valores numericos a coordenadas SVG."""
    if max_value == min_value:
        max_value = min_value + 1.0

    points = []
    last_index = max(1, len(values) - 1)

    for index, value in enumerate(values):
        x = margin + (index / last_index) * width
        y = margin + height - ((value - min_value) / (max_value - min_value)) * height
        points.append((x, y))

    return points


def format_number(value):
    """Da formato compacto a las etiquetas de los ejes."""
    if abs(value) >= 100:
        return f"{value:.0f}"

    return f"{value:.1f}"


def build_path(points):
    """Crea el atributo d de un path SVG."""
    commands = []

    for index, (x, y) in enumerate(points):
        prefix = "M" if index == 0 else "L"
        commands.append(f"{prefix}{x:.2f},{y:.2f}")

    return " ".join(commands)


def write_svg_chart(map_name, config_name, metric, output_path):
    """Genera una grafica SVG con una linea por algoritmo."""
    width = 920
    height = 570
    margin = 70
    chart_width = width - 2 * margin
    chart_height = height - 2 * margin

    averaged_by_algorithm = {}
    for algorithm in ALGORITHMS:
        raw_series = read_episode_series(map_name, config_name, algorithm, metric)
        averaged_by_algorithm[algorithm] = moving_average(average_series(raw_series))

    all_values = [value for values in averaged_by_algorithm.values() for value in values]
    min_value = min(all_values)
    max_value = max(all_values)
    value_padding = (max_value - min_value) * 0.08 if max_value != min_value else 1.0
    min_value -= value_padding
    max_value += value_padding

    title_metric = "Recompensa por episodio" if metric == "reward" else "Pasos por episodio"
    title = f"{title_metric} - {map_name} - {config_name}"
    y_label = "Recompensa media" if metric == "reward" else "Pasos medios"

    lines = [
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">',
        '<rect width="100%" height="100%" fill="white"/>',
        f'<text x="{width / 2}" y="32" text-anchor="middle" font-family="Arial" font-size="22" fill="#111827">{title}</text>',
        f'<text x="{width / 2}" y="{margin + chart_height + 52}" text-anchor="middle" font-family="Arial" font-size="15" fill="#374151">Episodio</text>',
        f'<text x="22" y="{height / 2}" text-anchor="middle" transform="rotate(-90 22 {height / 2})" font-family="Arial" font-size="15" fill="#374151">{y_label}</text>',
    ]

    for grid_index in range(6):
        ratio = grid_index / 5
        y = margin + chart_height - ratio * chart_height
        value = min_value + ratio * (max_value - min_value)
        lines.append(f'<line x1="{margin}" y1="{y:.2f}" x2="{margin + chart_width}" y2="{y:.2f}" stroke="#e5e7eb" stroke-width="1"/>')
        lines.append(f'<text x="{margin - 12}" y="{y + 5:.2f}" text-anchor="end" font-family="Arial" font-size="12" fill="#4b5563">{format_number(value)}</text>')

    for tick in [1, 100, 200, 300, 400, 500]:
        x = margin + ((tick - 1) / 499) * chart_width
        lines.append(f'<line x1="{x:.2f}" y1="{margin}" x2="{x:.2f}" y2="{margin + chart_height}" stroke="#f3f4f6" stroke-width="1"/>')
        lines.append(f'<text x="{x:.2f}" y="{margin + chart_height + 22}" text-anchor="middle" font-family="Arial" font-size="12" fill="#4b5563">{tick}</text>')

    lines.append(f'<line x1="{margin}" y1="{margin}" x2="{margin}" y2="{margin + chart_height}" stroke="#111827" stroke-width="1.5"/>')
    lines.append(f'<line x1="{margin}" y1="{margin + chart_height}" x2="{margin + chart_width}" y2="{margin + chart_height}" stroke="#111827" stroke-width="1.5"/>')

    legend_x = width - margin - 170
    legend_y = margin + 8

    for offset, algorithm in enumerate(ALGORITHMS):
        points = scale_points(averaged_by_algorithm[algorithm], min_value, max_value, chart_width, chart_height, margin)
        color = COLORS[algorithm]
        lines.append(f'<path d="{build_path(points)}" fill="none" stroke="{color}" stroke-width="2.4"/>')

        item_y = legend_y + offset * 26
        lines.append(f'<line x1="{legend_x}" y1="{item_y}" x2="{legend_x + 28}" y2="{item_y}" stroke="{color}" stroke-width="3"/>')
        lines.append(f'<text x="{legend_x + 38}" y="{item_y + 5}" font-family="Arial" font-size="14" fill="#111827">{algorithm}</text>')

    lines.append(f'<text x="{margin}" y="{height - 22}" font-family="Arial" font-size="12" fill="#6b7280"></text>')
    lines.append("</svg>")

    output_path.write_text("\n".join(lines), encoding="utf-8")


def main():
    """Genera todas las graficas usadas por la memoria."""
    FIGURES_DIR.mkdir(parents=True, exist_ok=True)

    for map_name in ["base", "hazards"]:
        for config_name in ["config_a", "config_b", "config_c"]:
            for metric in ["reward", "steps"]:
                output_path = FIGURES_DIR / f"{map_name}_{config_name}_{metric}.svg"
                write_svg_chart(map_name, config_name, metric, output_path)


if __name__ == "__main__":
    main()

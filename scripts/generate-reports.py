#!/usr/bin/env python3
"""
Generate dissertation-quality comparison charts from LLM evaluation results.

Usage:
    python scripts/generate-reports.py <results-dir>
    python scripts/generate-reports.py results/raw/run-2026-04-05_120000

The script reads combined-results.csv and generates:
    - pass-rate-by-llm.png          (bar chart, grouped by complexity)
    - heatmap-llm-scenario.png      (heatmap, LLM × Scenario)
    - maintainability-radar.png     (radar chart, multi-dimensional)
    - score-distribution.png        (box plot, score distributions)
    - overall-ranking.png           (horizontal bar chart)
"""

import sys
import os
import pandas as pd
import matplotlib.pyplot as plt
import matplotlib
import numpy as np

matplotlib.use("Agg")
plt.rcParams.update({
    "figure.figsize": (12, 7),
    "figure.dpi": 150,
    "font.size": 12,
    "axes.titlesize": 14,
    "axes.labelsize": 12,
})


def load_data(results_dir: str) -> pd.DataFrame:
    csv_path = os.path.join(results_dir, "combined-results.csv")
    if not os.path.exists(csv_path):
        print(f"ERROR: {csv_path} not found")
        sys.exit(1)
    return pd.read_csv(csv_path)


def save(fig, results_dir: str, name: str):
    reports_dir = os.path.join(results_dir, "..", "..", "reports")
    os.makedirs(reports_dir, exist_ok=True)
    path = os.path.join(reports_dir, name)
    fig.savefig(path, bbox_inches="tight", dpi=200)
    plt.close(fig)
    print(f"  Saved: {path}")


def plot_pass_rate_by_llm(df: pd.DataFrame, results_dir: str):
    """Bar chart: pass rate by LLM, grouped by complexity tier."""
    pivot = df.pivot_table(
        values="PassRate", index="LlmName", columns="ScenarioComplexity", aggfunc="mean"
    )
    # Reorder columns
    for col in ["Simple", "Medium", "Complex"]:
        if col not in pivot.columns:
            pivot[col] = 0
    pivot = pivot[["Simple", "Medium", "Complex"]]

    fig, ax = plt.subplots()
    pivot.plot(kind="bar", ax=ax, color=["#2ecc71", "#f39c12", "#e74c3c"])
    ax.set_title("Test Pass Rate by LLM and Complexity Tier")
    ax.set_ylabel("Pass Rate (%)")
    ax.set_xlabel("")
    ax.set_ylim(0, 105)
    ax.legend(title="Complexity")
    ax.tick_params(axis="x", rotation=45)
    save(fig, results_dir, "pass-rate-by-llm.png")


def plot_heatmap(df: pd.DataFrame, results_dir: str):
    """Heatmap: LLM × Scenario matrix with pass rates."""
    pivot = df.pivot_table(values="PassRate", index="LlmName", columns="ScenarioId", aggfunc="mean")

    fig, ax = plt.subplots(figsize=(16, 8))
    im = ax.imshow(pivot.values, cmap="RdYlGn", aspect="auto", vmin=0, vmax=100)

    ax.set_xticks(range(len(pivot.columns)))
    ax.set_xticklabels([s.replace("_", "\n") for s in pivot.columns], rotation=45, ha="right", fontsize=9)
    ax.set_yticks(range(len(pivot.index)))
    ax.set_yticklabels(pivot.index)

    # Annotate cells
    for i in range(len(pivot.index)):
        for j in range(len(pivot.columns)):
            val = pivot.values[i, j]
            if not np.isnan(val):
                ax.text(j, i, f"{val:.0f}%", ha="center", va="center", fontsize=8,
                        color="white" if val < 50 else "black")

    fig.colorbar(im, ax=ax, label="Pass Rate (%)")
    ax.set_title("Pass Rate Heatmap: LLM × Scenario")
    save(fig, results_dir, "heatmap-llm-scenario.png")


def plot_radar(df: pd.DataFrame, results_dir: str):
    """Radar chart: multi-dimensional comparison per LLM."""
    metrics = ["PassRate", "CompilationScore", "MaintainabilityScore"]
    labels = ["Functional\n(Pass Rate)", "Compilation\nSuccess", "Maintainability\nScore"]

    grouped = df.groupby("LlmName")[metrics].mean()

    angles = np.linspace(0, 2 * np.pi, len(metrics), endpoint=False).tolist()
    angles += angles[:1]

    fig, ax = plt.subplots(figsize=(8, 8), subplot_kw=dict(polar=True))

    colors = plt.cm.Set2(np.linspace(0, 1, len(grouped)))
    for idx, (llm, row) in enumerate(grouped.iterrows()):
        values = row.tolist()
        values += values[:1]
        ax.plot(angles, values, "o-", label=llm, color=colors[idx], linewidth=2)
        ax.fill(angles, values, alpha=0.1, color=colors[idx])

    ax.set_xticks(angles[:-1])
    ax.set_xticklabels(labels)
    ax.set_ylim(0, 100)
    ax.set_title("Multi-Dimensional LLM Comparison", pad=20)
    ax.legend(loc="upper right", bbox_to_anchor=(1.3, 1.0))
    save(fig, results_dir, "maintainability-radar.png")


def plot_box(df: pd.DataFrame, results_dir: str):
    """Box plot: distribution of overall scores per LLM."""
    fig, ax = plt.subplots()

    llms = df.groupby("LlmName")["OverallScore"].median().sort_values(ascending=False).index
    data = [df[df["LlmName"] == llm]["OverallScore"].dropna().values for llm in llms]

    bp = ax.boxplot(data, labels=llms, patch_artist=True)
    colors = plt.cm.Set3(np.linspace(0, 1, len(llms)))
    for patch, color in zip(bp["boxes"], colors):
        patch.set_facecolor(color)

    ax.set_title("Overall Score Distribution by LLM")
    ax.set_ylabel("Overall Score")
    ax.tick_params(axis="x", rotation=45)
    save(fig, results_dir, "score-distribution.png")


def plot_ranking(df: pd.DataFrame, results_dir: str):
    """Horizontal bar chart: overall ranking."""
    ranking = df.groupby("LlmName")["OverallScore"].mean().sort_values()

    fig, ax = plt.subplots(figsize=(10, 6))
    bars = ax.barh(ranking.index, ranking.values, color=plt.cm.viridis(np.linspace(0.2, 0.8, len(ranking))))

    for bar, val in zip(bars, ranking.values):
        ax.text(bar.get_width() + 0.5, bar.get_y() + bar.get_height() / 2,
                f"{val:.1f}", va="center", fontsize=11)

    ax.set_title("Overall LLM Ranking (Higher = Better)")
    ax.set_xlabel("Average Overall Score")
    ax.set_xlim(0, 105)
    save(fig, results_dir, "overall-ranking.png")


def main():
    if len(sys.argv) < 2:
        print("Usage: python generate-reports.py <results-dir>")
        print("  e.g.: python generate-reports.py results/raw/run-2026-04-05_120000")
        sys.exit(1)

    results_dir = sys.argv[1]
    print(f"Loading data from: {results_dir}")
    df = load_data(results_dir)

    # Compute derived columns if not present
    if "CompilationScore" not in df.columns:
        df["CompilationScore"] = df["CompilationSuccess"].apply(lambda x: 100.0 if x else 0.0)
    if "OverallScore" not in df.columns:
        df["OverallScore"] = (
            0.50 * df["PassRate"] +
            0.10 * df["CompilationScore"] +
            0.40 * df.get("MaintainabilityScore", 0)
        )

    print(f"Loaded {len(df)} results for {df['LlmName'].nunique()} LLMs across {df['ScenarioId'].nunique()} scenarios")
    print("\nGenerating charts...")

    plot_pass_rate_by_llm(df, results_dir)
    plot_heatmap(df, results_dir)
    plot_radar(df, results_dir)
    plot_box(df, results_dir)
    plot_ranking(df, results_dir)

    print("\nAll reports generated successfully!")


if __name__ == "__main__":
    main()

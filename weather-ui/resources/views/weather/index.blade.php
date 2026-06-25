<!DOCTYPE html>
<html lang="da">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Weather Dashboard</title>
    <style>
        body {
            margin: 0;
            font-family: Arial, Helvetica, sans-serif;
            background: #e9edf2;
            color: #1f2937;
        }

        .page {
            width: min(980px, calc(100% - 24px));
            margin: 18px auto;
        }

        .top-box,
        .section-box {
            background: #ffffff;
            border: 1px solid #b9c3cf;
            padding: 16px;
            margin-bottom: 14px;
             width: min(980px, calc(100% - 24px));
        }

        .top-box {
            background: #f8fafc;
        }

        h1,
        h2,
        h3,
        p {
            margin-top: 0;
        }

        h1 {
            font-size: 2rem;
            margin-bottom: 8px;
        }

        h2 {
            font-size: 1.2rem;
            margin-bottom: 10px;
        }

        .project-note {
            display: inline-block;
            padding: 4px 8px;
            margin-bottom: 10px;
            background: #dbeafe;
            border: 1px solid #93c5fd;
            font-size: 0.9rem;
        }

        .top-info {
            display: flex;
            gap: 10px;
            flex-wrap: wrap;
            margin: 10px 0 14px;
        }

        .small-box {
            padding: 8px 10px;
            background: #eef2f7;
            border: 1px solid #cbd5e1;
            font-size: 0.95rem;
        }

        button {
            border: 1px solid #94a3b8;
            background: #2563eb;
            color: #fff;
            padding: 8px 12px;
            font-size: 0.95rem;
            cursor: pointer;
        }

        button:hover {
            background: #1d4ed8;
        }

        .grid {
            display: grid;
            grid-template-columns: 1.2fr 0.8fr;
            gap: 14px;
            
        }

        .comparison-label {
            display: inline-block;
            margin-bottom: 8px;
            font-size: 0.85rem;
            background: #fef3c7;
            border: 1px solid #facc15;
            padding: 4px 7px;
        }

        .metric-list {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 10px;
            margin-top: 12px;
        }

        .metric {
            border: 1px solid #cbd5e1;
            background: #f8fafc;
            padding: 10px;
        }

        .metric strong {
            display: block;
            margin-top: 4px;
            color: #0f172a;
        }

        .helper-text {
            font-size: 0.92rem;
            color: #475569;
        }

        .empty-state {
            background: #f8fafc;
            border: 1px dashed #94a3b8;
            padding: 12px;
        }

        .snapshot-table {
            width: 100%;
            border-collapse: collapse;
            margin-top: 8px;
            font-size: 0.95rem;
        }

        .snapshot-table th,
        .snapshot-table td {
            border: 1px solid #cbd5e1;
            padding: 8px;
            text-align: left;
        }

        .snapshot-table th {
            background: #e2e8f0;
        }

        .snapshot-table tr:nth-child(even) {
            background: #f8fafc;
        }

        canvas {
            margin-top: 8px;
            background: #fff;
            border: 1px solid #cbd5e1;
            padding: 6px;
        }

        @media (max-width: 800px) {
            .grid {
                grid-template-columns: 1fr;
            }

            .metric-list {
                grid-template-columns: 1fr;
            }
        }
    </style>
</head>
<body>
    <main class="page">
        <section class="top-box">
            
            <h1>Weather dashboard</h1>

            <div class="top-info">
                <div class="small-box">Auto refresh: 5 sek</div>
                <div class="small-box">Valgt by: Barcelona</div>
                <div class="small-box">Antal snapshots: {{ $snapshots->count() }}</div>
            </div>

            <form method="GET" action="/">
                <button type="submit">Opdater data</button>
            </form>
        </section>

        <section class="grid">
            <article class="section-box">
                <h2>Temperatur graf</h2>
                <p class="helper-text">
                    Grafen viser temperatur over tid baseret på de gemte snapshots.
                </p>
                <canvas id="weatherChart"></canvas>
            </article>

            

    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <script>
        const ctx = document.getElementById('weatherChart').getContext('2d');
        const labels = @json($chartLabels);
        const data = @json($chartTemperatures);

        new Chart(ctx, {
            type: 'line',
            data: {
                labels: labels,
                datasets: [{
                    label: 'Temperatur (°C)',
                    data: data,
                    borderColor: '#2563eb',
                    backgroundColor: 'rgba(37, 99, 235, 0.12)',
                    pointBackgroundColor: '#2563eb',
                    pointBorderColor: '#1e293b',
                    pointRadius: 3,
                    pointHoverRadius: 4,
                    fill: true,
                    tension: 0.2
                }]
            },
            options: {
                responsive: true,
                plugins: {
                    legend: {
                        labels: {
                            color: '#1f2937'
                        }
                    }
                },
                scales: {
                    x: {
                        ticks: {
                            color: '#1f2937'
                        },
                        title: {
                            display: true,
                            text: 'Tidspunkt',
                            color: '#1f2937'
                        },
                        grid: {
                            color: 'rgba(148, 163, 184, 0.35)'
                        }
                    },
                    y: {
                        ticks: {
                            color: '#1f2937'
                        },
                        title: {
                            display: true,
                            text: 'Temperatur',
                            color: '#1f2937'
                        },
                        grid: {
                            color: 'rgba(148, 163, 184, 0.35)'
                        }
                    }
                }
            }
        });

        // setInterval(() => { location.reload(); }, 5000);
    </script>
</body>
</html>

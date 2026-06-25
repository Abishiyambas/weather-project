<?php

namespace App\Http\Controllers;

use App\Models\WeatherSnapshot;

class WeatherController extends Controller
{
    public function index()
    {
        $snapshots = WeatherSnapshot::orderBy('measured_at', 'desc')->get();
        $chartSnapshots = $snapshots->reverse()->values();
        $latestSnapshot = $snapshots->first();
        $previousSnapshot = $snapshots->skip(1)->first();

        $comparison = null;

        if ($latestSnapshot && $previousSnapshot) {
            $temperatureChange = $latestSnapshot->temperature - $previousSnapshot->temperature;
            $humidityChange = $latestSnapshot->humidity - $previousSnapshot->humidity;
            $windSpeedChange = $latestSnapshot->wind_speed - $previousSnapshot->wind_speed;

            $comparison = [
                'latest' => $latestSnapshot,
                'previous' => $previousSnapshot,
                'temperature_change' => round($temperatureChange, 2),
                'temperature_percent_change' => $this->calculatePercentChange(
                    $previousSnapshot->temperature,
                    $latestSnapshot->temperature
                ),
                'humidity_change' => round($humidityChange, 2),
                'wind_speed_change' => round($windSpeedChange, 2),
            ];
        }

        $chartLabels = $chartSnapshots
            ->map(fn (WeatherSnapshot $snapshot) => $snapshot->created_at->format('Y-m-d H:i:s'))
            ->all();

        $chartTemperatures = $chartSnapshots
            ->pluck('temperature')
            ->all();

        return view('weather.index', [
            'snapshots' => $snapshots,
            'chartLabels' => $chartLabels,
            'chartTemperatures' => $chartTemperatures,
            'comparison' => $comparison,
        ]);
    }

    private function calculatePercentChange(float $previousValue, float $currentValue): ?float
    {
        if ($previousValue == 0.0) {
            return null;
        }

        return round((($currentValue - $previousValue) / $previousValue) * 100, 2);
    }
}

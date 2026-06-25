<?php

use App\Models\WeatherSnapshot;

test('weather page renders stored history and comparison feature', function () {
    WeatherSnapshot::query()->create([
        'city' => 'Barcelona',
        'temperature' => 21.5,
        'humidity' => 48,
        'wind_speed' => 4.2,
        'measured_at' => now()->subHour(),
        'created_at' => now()->subHour(),
        'updated_at' => now()->subHour(),
    ]);

    WeatherSnapshot::query()->create([
        'city' => 'Barcelona',
        'temperature' => 24.0,
        'humidity' => 53,
        'wind_speed' => 6.0,
        'measured_at' => now(),
        'created_at' => now(),
        'updated_at' => now(),
    ]);

    $response = $this->get('/');

    $response->assertOk();
    $response->assertSee('Individuel feature: sammenligning mellem seneste og forrige snapshot');
    $response->assertSee('24');
    $response->assertSee('21.5');
});

test('weather page shows empty state when no snapshots exist', function () {
    $response = $this->get('/');

    $response->assertOk();
    $response->assertSee('Ingen snapshots endnu. Kør fetcheren for at hente første datapunkt.');
});

# Weather Snapshot System

projektet henter vejrdata fra Open-Meteo, gemmer snapshots i MySQL og viser dem i et Laravel-UI.

## Krav

- PHP / Composer
- Node.js / npm
- .NET
- MySQL

## Opsætning

1. Opret databasen i MySQL:

```sql
CREATE DATABASE weather_ui;
```

2. Installer dependencies til Laravel:

```bash
cd weather-ui
composer install
npm install
```

3. Opret `.env` i `weather-ui` og sæt databaseforbindelsen:

```bash
cp .env.example .env
php artisan key:generate
```

```env
DB_CONNECTION=mysql
DB_HOST=127.0.0.1
DB_PORT=3306
DB_DATABASE=weather_ui
DB_USERNAME=root
DB_PASSWORD=
```

4. Kør migrationer:

```bash
php artisan migrate
```

5. Byg frontend assets:

```bash
npm run build
```

6. Sæt databaseforbindelsen til fetcheren:

```bash
export WEATHER_DB_CONNECTION="Server=127.0.0.1;Port=3306;Database=weather_ui;Uid=root;Pwd=;"
```

`WEATHER_FETCH_INTERVAL_SECONDS` og `WEATHER_API_TIMEOUT_SECONDS` er valgfrie, fordi projektet allerede har standardværdier.

## Kør projektet

1. Start Laravel:

```bash
cd weather-ui
php artisan serve
```

2. Start fetcheren:

```bash
cd ../weather-fetcher
dotnet run
```

3. Åbn i browser:

```text
http://127.0.0.1:8000
```

## Kør fetcheren én gang

```bash
cd weather-fetcher
dotnet run -- --once
```

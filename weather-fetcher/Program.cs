using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.Json;
using MySql.Data.MySqlClient;

class Program
{
    // Default Open-Meteo endpoint for Barcelona.
    private const string DefaultApiUrl = "https://api.open-meteo.com/v1/forecast?latitude=41.3874&longitude=2.1686&current=temperature_2m,apparent_temperature,relative_humidity_2m,pressure_msl,wind_speed_10m&timezone=Europe/Madrid&timeformat=unixtime";
    private const int DefaultFetchIntervalMinutes = 10;
    private const int DefaultFetchIntervalSeconds = 600;
    private const int DefaultApiTimeoutSeconds = 10;
    private const string WeatherDbConnectionEnv = "WEATHER_DB_CONNECTION";
    private const string WeatherApiUrlEnv = "WEATHER_API_URL";
    private const string WeatherFetchIntervalEnv = "WEATHER_FETCH_INTERVAL_MINUTES";
    private const string WeatherFetchIntervalSecondsEnv = "WEATHER_FETCH_INTERVAL_SECONDS";
    private const string WeatherApiTimeoutEnv = "WEATHER_API_TIMEOUT_SECONDS";
    private const string City = "Barcelona";

    static async Task Main(string[] args)
    {
        string apiUrl = GetApiUrl();
        TimeSpan fetchInterval = GetFetchInterval();
        int apiTimeoutSeconds = GetPositiveIntFromEnvironment(
            WeatherApiTimeoutEnv,
            DefaultApiTimeoutSeconds);
        bool runOnce = args.Contains("--once", StringComparer.OrdinalIgnoreCase);

        using HttpClient client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(apiTimeoutSeconds),
        };

        do
        {
            try
            {
                await FetchAndSaveSnapshot(client, apiUrl);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Snapshot error: {ex.Message}");
            }

            if (runOnce)
            {
                Console.WriteLine("One-time run completed.");
                return;
            }

            Console.WriteLine($"Waiting {fetchInterval.TotalSeconds} seconds for the next snapshot...");
            await Task.Delay(fetchInterval);
        }
        while (true);
    }

    static async Task FetchAndSaveSnapshot(HttpClient client, string url)
    {
        // Retry temporary API failures and skip this snapshot run if all retries fail.
        string? result = await TryFetchApiResponse(client, url);

        if (result is null)
        {
            return;
        }

        double temperature;
        double humidity;
        double wind;
        DateTime measuredAt;

        try
        {
            using JsonDocument doc = JsonDocument.Parse(result);
            JsonElement root = doc.RootElement;

            if (!root.TryGetProperty("current", out JsonElement current))
            {
                Console.WriteLine("JSON error: Field 'current' is missing from the API response.");
                return;
            }

            if (!TryGetRequiredDoubleProperty(current, "temperature_2m", out temperature))
            {
                return;
            }

            if (!TryGetRequiredDoubleProperty(current, "relative_humidity_2m", out humidity))
            {
                return;
            }

            if (!TryGetRequiredDoubleProperty(current, "wind_speed_10m", out wind))
            {
                return;
            }

            if (!current.TryGetProperty("time", out JsonElement timeElement))
            {
                Console.WriteLine("JSON error: Field 'time' is missing from the API response.");
                return;
            }

            if (!timeElement.TryGetInt64(out long unixTime))
            {
                Console.WriteLine("JSON error: Field 'time' does not contain a valid Unix timestamp.");
                return;
            }

            // measured_at should reflect the timestamp from the API, not the local save time.
            DateTime utcMeasuredAt = DateTimeOffset.FromUnixTimeSeconds(unixTime).UtcDateTime;
            TimeZoneInfo barcelonaTimeZone = GetBarcelonaTimeZoneInfo();
            measuredAt = TimeZoneInfo.ConvertTimeFromUtc(utcMeasuredAt, barcelonaTimeZone);
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"JSON error: The API response could not be parsed. {ex.Message}");
            return;
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"JSON error: A required field is missing or has the wrong type. {ex.Message}");
            return;
        }

        try
        {
            string? connectionString = Environment.GetEnvironmentVariable(WeatherDbConnectionEnv);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Console.WriteLine(
                    $"Database error: Environment variable '{WeatherDbConnectionEnv}' is missing. The snapshot run is skipped.");
                return;
            }

            using MySqlConnection connection = new MySqlConnection(connectionString);
            connection.Open();

            string query = @"INSERT INTO weather_snapshots
                (city, temperature, humidity, wind_speed, measured_at, created_at, updated_at)
                VALUES
                (@city, @temperature, @humidity, @wind_speed, @measured_at, @created_at, @updated_at)";

            using MySqlCommand command = new MySqlCommand(query, connection);

            // created_at and updated_at show when the snapshot was saved locally.
            DateTime now = DateTime.Now;

            command.Parameters.AddWithValue("@city", City);
            command.Parameters.AddWithValue("@temperature", temperature);
            command.Parameters.AddWithValue("@humidity", humidity);
            command.Parameters.AddWithValue("@wind_speed", wind);
            command.Parameters.AddWithValue("@measured_at", measuredAt);
            command.Parameters.AddWithValue("@created_at", now);
            command.Parameters.AddWithValue("@updated_at", now);

            command.ExecuteNonQuery();

            Console.WriteLine($"measured_at (Europe/Madrid) saved as {measuredAt:O}");
            Console.WriteLine($"created_at (local save time) is {now:O}");
            Console.WriteLine("Weather data saved as a new local snapshot");
        }
        catch (MySqlException ex)
        {
            Console.WriteLine($"Database error: {ex.Message}");
            return;
        }
    }

    static async Task<string?> TryFetchApiResponse(HttpClient client, string url)
    {
        const int maxAttempts = 3;

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }

                Console.WriteLine($"API error on attempt {attempt}/{maxAttempts}: {response.StatusCode}");
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"Network error on API call attempt {attempt}/{maxAttempts}: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                Console.WriteLine($"API timeout on attempt {attempt}/{maxAttempts}: {ex.Message}");
            }

            if (attempt < maxAttempts)
            {
                int delaySeconds = attempt * 2;
                Console.WriteLine($"Retrying in {delaySeconds} seconds...");
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
            }
        }

        Console.WriteLine("API call failed after 3 attempts. The snapshot run is skipped.");
        return null;
    }

    static bool TryGetRequiredDoubleProperty(JsonElement parent, string propertyName, out double value)
    {
        value = default;

        if (!parent.TryGetProperty(propertyName, out JsonElement property))
        {
            Console.WriteLine($"JSON error: Field '{propertyName}' is missing from the API response.");
            return false;
        }

        if (!property.TryGetDouble(out value))
        {
            Console.WriteLine($"JSON error: Field '{propertyName}' does not contain a valid numeric value.");
            return false;
        }

        return true;
    }

    static TimeZoneInfo GetBarcelonaTimeZoneInfo()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time");
        }
    }

    static string GetApiUrl()
    {
        string? apiUrl = Environment.GetEnvironmentVariable(WeatherApiUrlEnv);

        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            return DefaultApiUrl;
        }

        return apiUrl;
    }

    static int GetPositiveIntFromEnvironment(string variableName, int defaultValue)
    {
        string? rawValue = Environment.GetEnvironmentVariable(variableName);

        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return defaultValue;
        }

        if (int.TryParse(rawValue, out int parsedValue) && parsedValue > 0)
        {
            return parsedValue;
        }

        Console.WriteLine(
            $"Warning: '{variableName}' has an invalid value '{rawValue}'. Default '{defaultValue}' will be used instead.");
        return defaultValue;
    }

    static TimeSpan GetFetchInterval()
    {
        string? rawSecondsValue = Environment.GetEnvironmentVariable(WeatherFetchIntervalSecondsEnv);

        if (!string.IsNullOrWhiteSpace(rawSecondsValue))
        {
            if (int.TryParse(rawSecondsValue, out int intervalSeconds) && intervalSeconds > 0)
            {
                return TimeSpan.FromSeconds(intervalSeconds);
            }

            Console.WriteLine(
                $"Warning: '{WeatherFetchIntervalSecondsEnv}' has an invalid value '{rawSecondsValue}'. Fallback will be used instead.");
        }

        int intervalMinutes = GetPositiveIntFromEnvironment(
            WeatherFetchIntervalEnv,
            DefaultFetchIntervalMinutes);

        if (intervalMinutes == DefaultFetchIntervalMinutes)
        {
            return TimeSpan.FromSeconds(DefaultFetchIntervalSeconds);
        }

        return TimeSpan.FromMinutes(intervalMinutes);
    }
}

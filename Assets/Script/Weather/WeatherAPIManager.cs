using System;
using System.Collections;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class WeatherAPIManager : MonoBehaviour
{
    public enum LocationMode
    {
        NetworkIP,          // Detect from the connected network's public IP (default)
        GpsThenNetworkIP    // Try device GPS / browser location first, then network IP
    }

    [Header("Weather UI")]
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private TMP_Text temperatureText;
    [SerializeField] private TMP_Text conditionText;
    [SerializeField] private TMP_Text humidityText;
    [SerializeField] private TMP_Text windSpeedText;
    [SerializeField] private TMP_Text lastUpdatedText;
    [SerializeField] private TMP_Text statusText;

    [Header("Weather Icon")]
    [Tooltip("The UI Image that shows the icon for the current weather")]
    [SerializeField] private Image weatherIconImage;
    [SerializeField] private bool preserveIconAspect = true;

    [Header("Weather Icons (assign one sprite per condition)")]
    [Tooltip("Weather code 0")]
    [SerializeField] private Sprite clearSkyIcon;
    [Tooltip("Weather code 1. Uses Clear Sky icon if empty")]
    [SerializeField] private Sprite mainlyClearIcon;
    [Tooltip("Weather code 2")]
    [SerializeField] private Sprite partlyCloudyIcon;
    [Tooltip("Weather code 3")]
    [SerializeField] private Sprite overcastIcon;
    [Tooltip("Weather codes 45, 48. Uses Overcast icon if empty")]
    [SerializeField] private Sprite fogIcon;
    [Tooltip("Weather codes 51-57. Uses Rain icon if empty")]
    [SerializeField] private Sprite drizzleIcon;
    [Tooltip("Weather codes 61-67")]
    [SerializeField] private Sprite rainIcon;
    [Tooltip("Weather codes 71-77")]
    [SerializeField] private Sprite snowIcon;
    [Tooltip("Weather codes 80-82. Uses Rain icon if empty")]
    [SerializeField] private Sprite rainShowersIcon;
    [Tooltip("Weather codes 85, 86. Uses Snow icon if empty")]
    [SerializeField] private Sprite snowShowersIcon;
    [Tooltip("Weather codes 95-99. Uses Rain icon if empty")]
    [SerializeField] private Sprite thunderstormIcon;
    [Tooltip("Used when the code is unknown or the matching icon is empty")]
    [SerializeField] private Sprite unknownIcon;

    [Header("Night Icons (optional)")]
    [Tooltip("Clear / Mainly Clear at night (moon). Uses day icon if empty")]
    [SerializeField] private Sprite clearNightIcon;
    [Tooltip("Partly Cloudy at night. Uses day icon if empty")]
    [SerializeField] private Sprite partlyCloudyNightIcon;

    [Header("Network Info (optional)")]
    [Tooltip("Shows the detected public IP and ISP")]
    [SerializeField] private TMP_Text networkText;

    [Header("Buttons")]
    [SerializeField] private Button refreshButton;

    [Header("City Search (optional)")]
    [SerializeField] private TMP_InputField searchInput;
    [SerializeField] private Button searchButton;

    [Header("Location Detection")]
    [SerializeField] private LocationMode locationMode = LocationMode.NetworkIP;

    [Header("Auto Update")]
    [SerializeField] private bool autoRefresh = true;
    [Tooltip("Re-detect network location and weather every N seconds")]
    [SerializeField] private float autoRefreshSeconds = 120f;

    [Header("Editor Testing (optional)")]
    [SerializeField] private bool useManualCoordinatesInEditor = false;
    [SerializeField] private float editorLatitude = 11.0168f;
    [SerializeField] private float editorLongitude = 76.9558f;

    [Header("GPS Settings (GpsThenNetworkIP mode)")]
    [SerializeField] private float gpsTimeoutSeconds = 20f;

    private Coroutine weatherCoroutine;
    private bool manualCityActive;   // true after the user searched a city -> pause auto refresh
    private string lastIp = "";

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void RequestBrowserLocation(string gameObjectName);
#endif

    // Browser location result (WebGL)
    private bool browserDone;
    private bool browserSuccess;
    private float browserLat;
    private float browserLon;

    // ---------- Internal result type ----------
    private class IpLocation
    {
        public string ip;
        public string city;
        public string region;
        public string country;
        public string isp;
        public string source;
        public float latitude;
        public float longitude;
    }

    // ---------- JSON models ----------
    [Serializable]
    public class GeoJSResponse
    {
        public string ip;
        public string city;
        public string region;
        public string country;
        public string latitude;
        public string longitude;
        public string organization_name;
    }

    [Serializable]
    public class IpWhoConnection
    {
        public string isp;
        public string org;
    }

    [Serializable]
    public class IpWhoResponse
    {
        public bool success;
        public string ip;
        public string city;
        public string region;
        public string country;
        public float latitude;
        public float longitude;
        public IpWhoConnection connection;
    }

    [Serializable]
    public class IpApiCoResponse
    {
        public string ip;
        public string city;
        public string region;
        public string country_name;
        public float latitude;
        public float longitude;
        public string org;
        public bool error;
    }

    [Serializable]
    public class ReverseGeoResponse
    {
        public string city;
        public string locality;
        public string principalSubdivision;
        public string countryName;
    }

    [Serializable]
    public class GeocodeResponse
    {
        public GeocodeResult[] results;
    }

    [Serializable]
    public class GeocodeResult
    {
        public string name;
        public string admin1;
        public string admin2;
        public string country;
        public float latitude;
        public float longitude;
    }

    [Serializable]
    public class WeatherResponse
    {
        public CurrentWeather current;
    }

    [Serializable]
    public class CurrentWeather
    {
        public float temperature_2m;
        public int relative_humidity_2m;
        public float wind_speed_10m;
        public int weather_code;
        public int is_day = 1;   // 1 = day, 0 = night
        public string time;
    }

    // ---------- Lifecycle ----------
    private void Start()
    {
        if (refreshButton != null)
            refreshButton.onClick.AddListener(GetWeather);

        if (searchButton != null)
            searchButton.onClick.AddListener(SearchCity);

        if (searchInput != null)
            searchInput.onSubmit.AddListener(OnSearchSubmit);

        GetWeather();
        StartCoroutine(AutoRefreshLoop());
    }

    /// <summary>Auto-detect location from the network and load weather.</summary>
    public void GetWeather()
    {
        manualCityActive = false;

        if (weatherCoroutine != null)
            StopCoroutine(weatherCoroutine);

        weatherCoroutine = StartCoroutine(DetectLocationAndGetWeather());
    }

    // Keeps weather + location up to date, and reacts when the network changes
    private IEnumerator AutoRefreshLoop()
    {
        NetworkReachability lastReach = Application.internetReachability;
        float timer = 0f;

        while (true)
        {
            yield return new WaitForSecondsRealtime(5f);
            timer += 5f;

            NetworkReachability now = Application.internetReachability;
            bool networkChanged =
                now != lastReach && now != NetworkReachability.NotReachable;
            lastReach = now;

            if (!autoRefresh || manualCityActive || weatherCoroutine != null)
                continue;

            if (networkChanged || timer >= autoRefreshSeconds)
            {
                timer = 0f;
                GetWeather();
            }
        }
    }

    // ---------- Called from BrowserGeolocation.jslib (WebGL, GPS mode only) ----------
    public void OnBrowserLocationSuccess(string payload)
    {
        string[] parts = payload.Split(',');
        if (parts.Length >= 2 &&
            float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out browserLat) &&
            float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out browserLon))
        {
            browserSuccess = true;
        }
        browserDone = true;
    }

    public void OnBrowserLocationError(string error)
    {
        Debug.LogWarning("Browser location error: " + error);
        browserSuccess = false;
        browserDone = true;
    }

    // ---------- Main flow ----------
    private IEnumerator DetectLocationAndGetWeather()
    {
        SetStatus("Detecting your location...");

        float latitude = 0f;
        float longitude = 0f;
        string locationName = null;
        bool locationFound = false;
        bool exactLocation = false; // true = GPS/browser coordinates

        // 1) Editor testing with fixed coordinates
#if UNITY_EDITOR
        if (useManualCoordinatesInEditor)
        {
            latitude = editorLatitude;
            longitude = editorLongitude;
            locationFound = true;
            exactLocation = true;
        }
#endif

        // 2) Optional: device GPS / browser location first
        if (!locationFound && locationMode == LocationMode.GpsThenNetworkIP)
        {
            bool ok = false;
            float gLat = 0f, gLon = 0f;

            yield return StartCoroutine(TryDeviceLocation((success, la, lo) =>
            {
                ok = success;
                gLat = la;
                gLon = lo;
            }));

            if (ok)
            {
                latitude = gLat;
                longitude = gLon;
                locationFound = true;
                exactLocation = true;
            }
        }

        // 3) Connected network's public IP -> location
        if (!locationFound)
        {
            SetStatus("Detecting network IP and its location...");

            IpLocation ipLoc = null;
            yield return StartCoroutine(GetIpLocation(r => ipLoc = r));

            if (ipLoc != null)
            {
                latitude = ipLoc.latitude;
                longitude = ipLoc.longitude;
                locationName = BuildName(ipLoc.city, ipLoc.region, ipLoc.country);
                locationFound = true;

                ShowNetworkInfo(ipLoc);

                if (!string.IsNullOrEmpty(lastIp) && lastIp != ipLoc.ip)
                    Debug.Log("Network IP changed: " + lastIp + " -> " + ipLoc.ip);

                lastIp = ipLoc.ip;
            }
        }

        if (!locationFound)
        {
            if (Application.internetReachability == NetworkReachability.NotReachable)
                SetStatus("No internet connection.");
            else
                SetStatus("Could not detect location from the network. Press refresh to try again.");

            weatherCoroutine = null;
            yield break;
        }

        // Exact coordinates -> readable place name
        if (exactLocation)
        {
            SetStatus("Finding your place name...");
            yield return StartCoroutine(
                ReverseGeocode(latitude, longitude, n => locationName = n));
        }

        if (string.IsNullOrEmpty(locationName))
            locationName = latitude.ToString("F3", CultureInfo.InvariantCulture) + ", " +
                           longitude.ToString("F3", CultureInfo.InvariantCulture);

        Debug.Log("Location: " + locationName + " (" + latitude + ", " + longitude + ")");

        yield return StartCoroutine(FetchWeather(latitude, longitude, locationName));

        weatherCoroutine = null;
    }

    // ---------- Network IP location (several providers, first one that works wins) ----------
    private IEnumerator GetIpLocation(Action<IpLocation> onDone)
    {
        IpLocation result = null;

        yield return StartCoroutine(QueryGeoJS(r => result = r));

        if (result == null)
            yield return StartCoroutine(QueryIpWho(r => result = r));

        if (result == null)
            yield return StartCoroutine(QueryIpApiCo(r => result = r));

        onDone(result);
    }

    private IEnumerator QueryGeoJS(Action<IpLocation> onDone)
    {
        using (UnityWebRequest req = UnityWebRequest.Get("https://get.geojs.io/v1/ip/geo.json"))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                GeoJSResponse d = SafeFromJson<GeoJSResponse>(req.downloadHandler.text);

                float lat, lon;
                if (d != null &&
                    float.TryParse(d.latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out lat) &&
                    float.TryParse(d.longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out lon) &&
                    ValidCoords(lat, lon))
                {
                    onDone(new IpLocation
                    {
                        ip = d.ip,
                        city = d.city,
                        region = d.region,
                        country = d.country,
                        isp = d.organization_name,
                        latitude = lat,
                        longitude = lon,
                        source = "geojs.io"
                    });
                    yield break;
                }
            }
            else
            {
                Debug.LogWarning("GeoJS failed: " + req.responseCode + " " + req.error);
            }
        }

        onDone(null);
    }

    private IEnumerator QueryIpWho(Action<IpLocation> onDone)
    {
        using (UnityWebRequest req = UnityWebRequest.Get("https://ipwho.is/"))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                IpWhoResponse d = SafeFromJson<IpWhoResponse>(req.downloadHandler.text);

                if (d != null && d.success && ValidCoords(d.latitude, d.longitude))
                {
                    onDone(new IpLocation
                    {
                        ip = d.ip,
                        city = d.city,
                        region = d.region,
                        country = d.country,
                        isp = d.connection != null ? d.connection.isp : null,
                        latitude = d.latitude,
                        longitude = d.longitude,
                        source = "ipwho.is"
                    });
                    yield break;
                }
            }
            else
            {
                Debug.LogWarning("ipwho.is failed: " + req.responseCode + " " + req.error);
            }
        }

        onDone(null);
    }

    private IEnumerator QueryIpApiCo(Action<IpLocation> onDone)
    {
        using (UnityWebRequest req = UnityWebRequest.Get("https://ipapi.co/json/"))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                IpApiCoResponse d = SafeFromJson<IpApiCoResponse>(req.downloadHandler.text);

                if (d != null && !d.error && ValidCoords(d.latitude, d.longitude))
                {
                    onDone(new IpLocation
                    {
                        ip = d.ip,
                        city = d.city,
                        region = d.region,
                        country = d.country_name,
                        isp = d.org,
                        latitude = d.latitude,
                        longitude = d.longitude,
                        source = "ipapi.co"
                    });
                    yield break;
                }
            }
            else
            {
                Debug.LogWarning("ipapi.co failed: " + req.responseCode + " " + req.error);
            }
        }

        onDone(null);
    }

    private void ShowNetworkInfo(IpLocation loc)
    {
        if (networkText == null) return;

        string text = "IP: " + (string.IsNullOrEmpty(loc.ip) ? "unknown" : loc.ip);
        if (!string.IsNullOrEmpty(loc.isp)) text += "  |  " + loc.isp;
        networkText.text = text;
    }

    private static bool ValidCoords(float lat, float lon)
    {
        // (0,0) is what many APIs return when they don't know
        if (Mathf.Approximately(lat, 0f) && Mathf.Approximately(lon, 0f)) return false;
        return lat >= -90f && lat <= 90f && lon >= -180f && lon <= 180f;
    }

    private static T SafeFromJson<T>(string json) where T : class
    {
        try { return JsonUtility.FromJson<T>(json); }
        catch (Exception e)
        {
            Debug.LogWarning("JSON parse error: " + e.Message);
            return null;
        }
    }

    // ---------- Optional GPS / browser location ----------
    private IEnumerator TryDeviceLocation(Action<bool, float, float> onDone)
    {
        yield return null; // keeps this an iterator on every platform

#if UNITY_WEBGL && !UNITY_EDITOR
        SetStatus("Please allow location access in your browser...");

        browserDone = false;
        browserSuccess = false;
        RequestBrowserLocation(gameObject.name);

        float t = 0f;
        while (!browserDone && t < gpsTimeoutSeconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (browserDone && browserSuccess)
        {
            onDone(true, browserLat, browserLon);
            yield break;
        }
#endif

        if (Application.isMobilePlatform)
        {
#if UNITY_ANDROID
            if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                Permission.RequestUserPermission(Permission.FineLocation);

                float waited = 0f;
                while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation) &&
                       waited < 15f)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
#endif
            if (Input.location.isEnabledByUser)
            {
                Input.location.Start(10f, 10f);

                float waited = 0f;
                while (Input.location.status == LocationServiceStatus.Initializing &&
                       waited < gpsTimeoutSeconds)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (Input.location.status == LocationServiceStatus.Running)
                {
                    LocationInfo gps = Input.location.lastData;
                    Input.location.Stop();
                    onDone(true, gps.latitude, gps.longitude);
                    yield break;
                }

                Input.location.Stop();
            }
        }

        onDone(false, 0f, 0f);
    }

    // ---------- Reverse geocoding (coordinates -> place name) ----------
    private IEnumerator ReverseGeocode(float lat, float lon, Action<string> onDone)
    {
        string url =
            "https://api.bigdatacloud.net/data/reverse-geocode-client" +
            "?latitude=" + lat.ToString(CultureInfo.InvariantCulture) +
            "&longitude=" + lon.ToString(CultureInfo.InvariantCulture) +
            "&localityLanguage=en";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 15;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                ReverseGeoResponse r =
                    SafeFromJson<ReverseGeoResponse>(request.downloadHandler.text);

                if (r != null)
                {
                    string place = !string.IsNullOrEmpty(r.locality) ? r.locality : r.city;
                    onDone(BuildName(place, r.principalSubdivision, r.countryName));
                    yield break;
                }
            }
            else
            {
                Debug.LogWarning("Reverse geocode failed: " + request.error);
            }
        }

        onDone(null);
    }

    private string BuildName(string city, string region, string country)
    {
        string name = string.IsNullOrEmpty(city) ? "Your Location" : city;
        if (!string.IsNullOrEmpty(region) && region != city) name += ", " + region;
        if (!string.IsNullOrEmpty(country)) name += ", " + country;
        return name;
    }

    // ---------- City search (Open-Meteo Geocoding API) ----------
    private void OnSearchSubmit(string _)
    {
        SearchCity();
    }

    public void SearchCity()
    {
        if (searchInput == null) return;

        string query = searchInput.text.Trim();
        if (string.IsNullOrEmpty(query))
        {
            SetStatus("Type a city name to search.");
            return;
        }

        manualCityActive = true; // pause auto refresh until Refresh is pressed

        if (weatherCoroutine != null)
            StopCoroutine(weatherCoroutine);

        weatherCoroutine = StartCoroutine(SearchCityAndGetWeather(query));
    }

    private IEnumerator SearchCityAndGetWeather(string query)
    {
        SetStatus("Searching for " + query + "...");

        // Open-Meteo matches the place NAME only, so try the full text first,
        // then shorter versions ("tiruchirappalli west" -> "tiruchirappalli").
        string[] words = query.Replace(',', ' ')
            .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        float lat = 0f;
        float lon = 0f;
        string name = null;
        bool found = false;

        for (int count = words.Length; count >= 1 && !found; count--)
        {
            string searchName = string.Join(" ", words, 0, count);
            string[] extras = string.Join(" ", words, count, words.Length - count)
                .ToLowerInvariant()
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            string url =
                "https://geocoding-api.open-meteo.com/v1/search" +
                "?name=" + UnityWebRequest.EscapeURL(searchName) +
                "&count=10&language=en&format=json";

            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.timeout = 15;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    SetStatus("City search failed: " + request.error);
                    weatherCoroutine = null;
                    yield break;
                }

                GeocodeResponse data =
                    SafeFromJson<GeocodeResponse>(request.downloadHandler.text);

                if (data != null && data.results != null && data.results.Length > 0)
                {
                    GeocodeResult pick = data.results[0];

                    if (extras.Length > 0)
                    {
                        foreach (GeocodeResult r in data.results)
                        {
                            string where = ((r.admin1 ?? "") + " " + (r.admin2 ?? "") + " " +
                                            (r.country ?? "")).ToLowerInvariant();
                            bool match = false;
                            foreach (string e in extras)
                            {
                                if (e.Length >= 2 && where.Contains(e)) { match = true; break; }
                            }
                            if (match) { pick = r; break; }
                        }
                    }

                    lat = pick.latitude;
                    lon = pick.longitude;
                    name = BuildName(pick.name, pick.admin1, pick.country);
                    found = true;
                }
            }
        }

        if (!found)
        {
            SetStatus("City not found: " + query);
            weatherCoroutine = null;
            yield break;
        }

        yield return StartCoroutine(FetchWeather(lat, lon, name));

        weatherCoroutine = null;
    }

    // ---------- Weather (Open-Meteo Forecast API) ----------
    private IEnumerator FetchWeather(float latitude, float longitude, string locationName)
    {
        SetStatus("Fetching local weather...");

        string url =
            "https://api.open-meteo.com/v1/forecast" +
            "?latitude=" + latitude.ToString(CultureInfo.InvariantCulture) +
            "&longitude=" + longitude.ToString(CultureInfo.InvariantCulture) +
            "&current=temperature_2m,relative_humidity_2m,wind_speed_10m,weather_code,is_day" +
            "&timezone=auto";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 20;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                SetStatus("Weather request failed: " + request.error);
                yield break;
            }

            WeatherResponse weather =
                SafeFromJson<WeatherResponse>(request.downloadHandler.text);

            if (weather == null || weather.current == null)
            {
                SetStatus("Invalid weather response.");
                yield break;
            }

            DisplayWeather(weather.current, locationName);
        }
    }

    private void DisplayWeather(CurrentWeather weather, string locationName)
    {
        if (locationText != null) locationText.text = locationName;
        if (temperatureText != null) temperatureText.text = weather.temperature_2m.ToString("F1") + " °C";
        bool isDay = weather.is_day != 0;

        if (conditionText != null) conditionText.text = GetWeatherCondition(weather.weather_code, isDay);
        if (humidityText != null) humidityText.text = weather.relative_humidity_2m + "%";
        if (windSpeedText != null) windSpeedText.text = weather.wind_speed_10m.ToString("F1") + " km/h";
        if (lastUpdatedText != null) lastUpdatedText.text = "Updated: " + weather.time;

        SetWeatherIcon(weather.weather_code, isDay);

        SetStatus("Weather updated successfully.");
    }

    // ---------- Weather icon ----------
    private void SetWeatherIcon(int code, bool isDay)
    {
        if (weatherIconImage == null) return;

        Sprite icon = GetWeatherIcon(code, isDay);

        if (icon == null)
            icon = unknownIcon;

        weatherIconImage.sprite = icon;
        weatherIconImage.preserveAspect = preserveIconAspect;
        weatherIconImage.enabled = icon != null; // hide the Image if no sprite is assigned
    }

    // Picks the sprite for a weather code. If that sprite is empty,
    // it falls back to a similar one (e.g. Drizzle -> Rain).
    private Sprite GetWeatherIcon(int code, bool isDay)
    {
        if (code == 0)
            return isDay ? First(clearSkyIcon)
                         : First(clearNightIcon, clearSkyIcon);

        if (code == 1)
            return isDay ? First(mainlyClearIcon, clearSkyIcon)
                         : First(clearNightIcon, mainlyClearIcon, clearSkyIcon);

        if (code == 2)
            return isDay ? First(partlyCloudyIcon, overcastIcon)
                         : First(partlyCloudyNightIcon, partlyCloudyIcon, overcastIcon);

        if (code == 3) return First(overcastIcon, partlyCloudyIcon);
        if (code == 45 || code == 48) return First(fogIcon, overcastIcon);
        if (code >= 51 && code <= 57) return First(drizzleIcon, rainIcon);
        if (code >= 61 && code <= 67) return First(rainIcon, drizzleIcon);
        if (code >= 71 && code <= 77) return First(snowIcon);
        if (code >= 80 && code <= 82) return First(rainShowersIcon, rainIcon);
        if (code == 85 || code == 86) return First(snowShowersIcon, snowIcon);
        if (code >= 95 && code <= 99) return First(thunderstormIcon, rainIcon);
        return unknownIcon;
    }

    private static Sprite First(params Sprite[] sprites)
    {
        foreach (Sprite s in sprites)
        {
            if (s != null) return s;
        }
        return null;
    }

    // Names follow the usual phone weather app wording (Sunny/Clear by day or night,
    // Light / Heavy rain, etc.) using the exact WMO weather codes from Open-Meteo.
    private string GetWeatherCondition(int code, bool isDay)
    {
        switch (code)
        {
            case 0: return isDay ? "Sunny" : "Clear";
            case 1: return isDay ? "Mostly Sunny" : "Mostly Clear";
            case 2: return "Partly Cloudy";
            case 3: return "Cloudy";

            case 45:
            case 48: return "Fog";

            case 51: return "Light Drizzle";
            case 53: return "Drizzle";
            case 55: return "Heavy Drizzle";
            case 56: return "Light Freezing Drizzle";
            case 57: return "Freezing Drizzle";

            case 61: return "Light Rain";
            case 63: return "Rain";
            case 65: return "Heavy Rain";
            case 66: return "Light Freezing Rain";
            case 67: return "Freezing Rain";

            case 71: return "Light Snow";
            case 73: return "Snow";
            case 75: return "Heavy Snow";
            case 77: return "Snow Grains";

            case 80: return "Light Showers";
            case 81: return "Showers";
            case 82: return "Heavy Showers";

            case 85: return "Light Snow Showers";
            case 86: return "Heavy Snow Showers";

            case 95: return "Thunderstorm";
            case 96:
            case 99: return "Thunderstorm with Hail";

            default: return "Unknown Weather";
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
        Debug.Log(message);
    }

    private void OnDestroy()
    {
        if (refreshButton != null)
            refreshButton.onClick.RemoveListener(GetWeather);

        if (searchButton != null)
            searchButton.onClick.RemoveListener(SearchCity);

        if (searchInput != null)
            searchInput.onSubmit.RemoveListener(OnSearchSubmit);

        if (Input.location.status == LocationServiceStatus.Running)
            Input.location.Stop();
    }
}
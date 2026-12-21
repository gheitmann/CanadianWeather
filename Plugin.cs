using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Net;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using MediaPortal.Configuration;
using MediaPortal.GUI.Library;
using MediaPortal.Profile;

namespace CanadianWeather
{
  public class Plugin : GUIWindow, ISetupForm
  {
    private const string Section = "canadianweather";
    public override int GetID { get { return 35353; } set { } }
    public string PluginName() { return "Canadian Weather"; }
    public string Description() { return "Canadian weather and 7-day forecast (Open-Meteo)"; }
    public string Author() { return "doug; clean-room MediaPortal 1.39 rebuild by gheitmann"; }
    public bool CanEnable() { return true; }
    public bool DefaultEnabled() { return true; }
    public bool HasSetup() { return true; }
    public int GetWindowId() { return GetID; }
    public void ShowPlugin() { using (var f = new ConfigForm()) f.ShowDialog(); }
    public bool GetHome(out string strButtonText, out string strButtonImage, out string strButtonImageFocus, out string strPictureImage)
    {
      strButtonText = "Canadian Weather"; strButtonImage = strButtonImageFocus = strPictureImage = string.Empty; return true;
    }
    public override bool Init() { return Load(GUIGraphicsContext.Skin + "\\CanadianWeather.xml"); }
    internal static string LoadCity()
    {
      using (var xml = new Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
        return xml.GetValueAsString(Section, "city", "Toronto");
    }
    internal static void SaveCity(string city)
    {
      using (var xml = new Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
        xml.SetValue(Section, "city", city);
    }
    protected override void OnPageLoad()
    {
      base.OnPageLoad();
      Set("City", LoadCity());
      Set("Updated", "Loading weather...");
      try { Refresh(); }
      catch (Exception ex) { Log.Error("CanadianWeather: refresh failed: {0}", ex.Message); Set("Updated", "Weather service unavailable"); }
    }
    public override void OnAction(MediaPortal.GUI.Library.Action action)
    {
      if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU ||
          action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_CLOSE_DIALOG)
      { GUIWindowManager.ShowPreviousWindow(); return; }
      base.OnAction(action);
    }
    private void Refresh()
    {
      ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
      string city = LoadCity();
      var geo = GetDict("https://geocoding-api.open-meteo.com/v1/search?name=" + Uri.EscapeDataString(city) + "&count=1&language=en&format=json");
      if (geo == null || !geo.ContainsKey("results")) { Set("Updated", "City not found: " + city); return; }
      var results = geo["results"] as object[];
      if (results == null || results.Length == 0) { Set("Updated", "City not found: " + city); return; }
      var first = results[0] as Dictionary<string, object>;
      string lat = Convert.ToString(first["latitude"], CultureInfo.InvariantCulture);
      string lon = Convert.ToString(first["longitude"], CultureInfo.InvariantCulture);
      string name = Convert.ToString(first["name"]) + ", " + Convert.ToString(first.ContainsKey("admin1") ? first["admin1"] : "");
      Set("City", name.TrimEnd(',', ' '));
      string url = "https://api.open-meteo.com/v1/forecast?latitude=" + lat + "&longitude=" + lon +
        "&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m" +
        "&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=7";
      var data = GetDict(url);
      if (data == null) { Set("Updated", "No weather data"); return; }
      var current = data["current"] as Dictionary<string, object>;
      Set("Temp", Convert.ToString(current["temperature_2m"], CultureInfo.InvariantCulture) + " C");
      Set("Cond", WeatherText(ToInt(current["weather_code"])));
      Set("Feels", "Feels like " + Convert.ToString(current["apparent_temperature"], CultureInfo.InvariantCulture) + " C");
      Set("Wind", "Wind " + Convert.ToString(current["wind_speed_10m"], CultureInfo.InvariantCulture) + " km/h");
      Set("Humidity", "Humidity " + Convert.ToString(current["relative_humidity_2m"], CultureInfo.InvariantCulture) + " %");
      Set("Updated", "Updated " + Convert.ToString(current["time"]).Replace('T', ' '));
      var daily = data["daily"] as Dictionary<string, object>;
      var times = daily["time"] as object[]; var codes = daily["weather_code"] as object[];
      var maxs = daily["temperature_2m_max"] as object[]; var mins = daily["temperature_2m_min"] as object[];
      for (int i = 0; i < 7 && i < times.Length; i++)
      {
        DateTime dt;
        string day = DateTime.TryParse(Convert.ToString(times[i]), out dt) ? dt.ToString("ddd dd.MM", CultureInfo.InvariantCulture) : Convert.ToString(times[i]);
        Set("Day" + (i + 1) + ".Day", day);
        Set("Day" + (i + 1) + ".High", Convert.ToString(maxs[i], CultureInfo.InvariantCulture) + " C");
        Set("Day" + (i + 1) + ".Low", Convert.ToString(mins[i], CultureInfo.InvariantCulture) + " C");
        Set("Day" + (i + 1) + ".Cond", WeatherText(ToInt(codes[i])));
      }
    }
    private static Dictionary<string, object> GetDict(string url)
    {
      using (var client = new WebClient())
      {
        client.Encoding = System.Text.Encoding.UTF8;
        client.Headers.Add("User-Agent", "MediaPortal-CanadianWeather/0.9.9.999");
        string json = client.DownloadString(url);
        var ser = new JavaScriptSerializer();
        return ser.DeserializeObject(json) as Dictionary<string, object>;
      }
    }
    private static int ToInt(object o) { try { return Convert.ToInt32(o, CultureInfo.InvariantCulture); } catch { return -1; } }
    private static string WeatherText(int code)
    {
      if (code == 0) return "Clear";
      if (code >= 1 && code <= 3) return "Partly cloudy";
      if (code == 45 || code == 48) return "Fog";
      if (code >= 51 && code <= 57) return "Drizzle";
      if (code >= 61 && code <= 67) return "Rain";
      if (code >= 71 && code <= 77) return "Snow";
      if (code >= 80 && code <= 82) return "Showers";
      if (code == 85 || code == 86) return "Snow showers";
      if (code >= 95) return "Thunderstorm";
      return "-";
    }
    private static void Set(string name, string value) { GUIPropertyManager.SetProperty("#CanadianWeather." + name, value ?? ""); }
  }
  internal class ConfigForm : Form
  {
    private TextBox city = new TextBox();
    public ConfigForm()
    {
      Text = "Canadian Weather setup"; Size = new Size(420, 160); StartPosition = FormStartPosition.CenterScreen;
      var l = new Label { Text = "City:", Left = 12, Top = 20, Width = 80 };
      city.SetBounds(100, 18, 280, 24); city.Text = Plugin.LoadCity();
      var ok = new Button { Text = "OK", Left = 210, Top = 70, Width = 80, DialogResult = DialogResult.OK };
      var cancel = new Button { Text = "Cancel", Left = 300, Top = 70, Width = 80, DialogResult = DialogResult.Cancel };
      Controls.AddRange(new Control[] { l, city, ok, cancel }); AcceptButton = ok; CancelButton = cancel;
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
      if (DialogResult == DialogResult.OK && city.Text.Trim().Length > 0) Plugin.SaveCity(city.Text.Trim());
      base.OnFormClosing(e);
    }
  }
}

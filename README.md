# Canadian Weather 0.9.9.999 for MediaPortal 1.39

## Original project

- Original repository: https://www.team-mediaportal.com/extensions/plugins/weather/canadian-weather-using-environment-canada-content
- Original author(s): doug, Godevin
- Licence: GNU General Public License (per the original extension listing).
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

Clean-room 1.39 rebuild of Canadian Weather Using Environment Canada Content (author doug, version 0.9.9). The retired Environment Canada feed is replaced by the public Open-Meteo geocoding/forecast API.

| Item | Value |
|---|---|
| Version | 0.9.9.999 |
| Package | `CanadianWeather-0.9.9.999.mpe1` |
| Target | AnyCPU, .NET 4.7.2, MediaPortal 1.39 |
| Build | 0 errors |
| Runtime | x64 loads DLL, opens window 35353 on Titan and displays live Toronto current weather and 7-day forecast (no raw tokens, no clipping) |
| MPE1 probe | Preflight PASS; install/uninstall probe OK |
| Extension GUID | `c0dd920e-febd-4460-aac0-749d28718e49` |

## Behaviour
- Configurable city (default `Toronto`) in MediaPortal.xml section `canadianweather`, key `city`.
- Shows current temperature, condition, apparent temperature, wind, humidity and a 7-day forecast (day, condition, high/low) with update time.

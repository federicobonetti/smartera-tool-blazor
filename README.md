# Smartera Co-design Tool — Blazor version

Migration of the Unity project (`../Hexagons`) to Blazor WebAssembly. Plan and status:
`../Hexagons/MIGRATION_RECON_BLAZOR.md`; inventory and feature checklist: `../Hexagons/Migration/`.

## Projects

| Project | Target | Content |
| --- | --- | --- |
| `src/Smartera.Core` | netstandard2.1, C# 9 | Logic shared with Unity: save model, migrations, SESAM, scoring, badges, TSV parsing (filled in M0-4). Newtonsoft.Json 13.0.2, same as Unity. |
| `src/Smartera.Web` | net11.0 | Blazor WebAssembly standalone app (static files, no server). |
| `tests/Smartera.Core.Tests` | net11.0 | NUnit tests for `Smartera.Core` (the Unity Edit Mode tests move here in M0-4). |

The SDK is pinned to .NET 11 in `global.json`.

## Services (M2-2)

| Where | What | Unity |
| --- | --- | --- |
| `Smartera.Core/Api/ApiClient.cs` | Server calls; guests send nothing, SIP data waits for the privacy terms | `API.cs` |
| `Smartera.Web/Services/AuthState.cs` | Who is signed in; everyone is the sample save's guest until the real login (M1-1) | `LoginManager` |
| `Smartera.Web/Services/SaveService.cs` | Sends what the shared logic asks to save | `SaveManager.Save` |
| `Smartera.Web/Services/StaticData.cs` | Missions, badges, cards, SESAM files from `wwwroot/unity` | `LoadingManager` |
| `Smartera.Web/Services/LocalizationService.cs` | Language: texts, missions, badges, cards; runtime switch (M2-3) | `LoadingManager.ChangeLanguage` |
| `Smartera.Web/Services/LocalStore.cs` | Browser local storage | `PlayerPrefs` |
| `Smartera.Web/wwwroot/config.json` | API address | `loginConfig.json` |

## Build, test, run

```
dotnet build Smartera.sln
dotnet test                                # core and component tests
dotnet run --project src/Smartera.Web      # then open the URL it prints
```

## Rules

- The Unity project stays the live product; files are copied from it, never moved.
- The save JSON format does not change: old saves must load, new saves must stay readable by Unity.
- Backend, API and login provider are unchanged.
- No new third-party packages without approval.

## Building on its own

The repo does not need the Unity project. `unity-assets/` is a snapshot of the Unity files the app and the tests
read (texts, pictures, cards, saves, SESAM data, theme colours), in Unity's folder layout. While Unity stays live
(until M6), refresh it with `tools/sync-unity-assets.sh` when those files change in `../Hexagons`.

Netlify builds from `netlify.toml`: it installs the .NET SDK named in `global.json`, publishes `src/Smartera.Web`
and serves `out/wwwroot`, sending page addresses to `index.html`.

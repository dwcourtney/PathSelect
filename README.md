# PathSelect

## Project Overview

PathSelect is a portable Windows desktop application for managing two configured Ethernet adapters from a single interface. It supports two ways of selecting a network path: enabling one adapter while disabling the other, or leaving both adapters enabled and changing interface metrics so Windows prefers one path.

The application presents the current state of both configured paths, including:

- Link and operational status
- IPv4 address and subnet mask
- Default gateway
- Interface and default-route metrics
- Adapter name, hardware description, MAC address, interface type, and link speed
- The active adapter or preferred route

PathSelect also provides a built-in Default theme, validated external UI themes, portable JSON configuration, and optional local logging.

## Why This Exists

Windows already provides the networking functions that PathSelect uses. Adapter state, route preference, and interface metrics can be managed through Network Connections, Windows Settings, administrative management interfaces, PowerShell, and other system tools. Those interfaces are general-purpose and distribute this particular workflow across several locations.

PathSelect provides one focused view for a recurring two-adapter task. It can simplify switching between physical network paths during troubleshooting, testing, networking experiments, router migration, ISP troubleshooting, and development work. It also keeps the relevant adapter and route information visible before and after a change.

The project also serves as a practical software-engineering exercise. Its implementation covers WPF interface design, MVVM application structure, Windows networking and management APIs, configuration persistence, validation, centralized theming, elevation, error handling, logging, and portable deployment.

## Features

- Configures two named Ethernet paths.
- Supports Adapter Control and Priority Routing modes.
- Clearly identifies the active, disabled, primary, and secondary paths.
- Displays address, gateway, link, hardware, and metric information for both adapters.
- Refreshes the displayed Windows network state on demand and after switching operations.
- Retains the configuration for an adapter that is temporarily unavailable.
- Supports optional gateway overrides.
- Stores settings in a portable JSON file.
- Provides an immutable built-in Default theme and four shipped external light and dark themes.
- Provides optional troubleshooting logging, disabled by default.
- Requests administrative elevation automatically.
- Requires no installer, registry entries, or user-profile application-data directories.

## Screenshots

### Adapter Control

Adapter Control enables one configured adapter while disabling the other.

![PathSelect in Adapter Control mode](docs/screenshots/AdapterControl_1.jpg)

### Priority Routing

Priority Routing leaves both adapters enabled while adjusting interface metrics to express route preference.

![PathSelect in Priority Routing mode](docs/screenshots/PriorityRouting.jpg)

### Settings

The Settings page configures adapters, diagnostics, routing metrics, logging, and themes.

![PathSelect Settings page](docs/screenshots/Settings.jpg)

## Operating Modes

### Adapter Control

Adapter Control keeps one configured adapter active and disables the other. When the user selects the inactive path, PathSelect:

1. Enables the destination adapter.
2. Waits for Windows to report that it is operational.
3. Disables the previously active adapter.
4. Refreshes the displayed network state.

The adapter currently in use is marked **ACTIVE.** The other adapter is marked **DISABLED.**

This mode is appropriate when only one of the two physical interfaces should be enabled at a time.

### Priority Routing

Priority Routing leaves both adapters enabled. PathSelect assigns the lower preferred interface metric to the primary path and the higher secondary metric to the other path. Windows can then prefer one route while the other interface remains available.

The preferred path is marked **PRIMARY** and the other path is marked **SECONDARY**. PathSelect displays interface, default-route, and effective route metrics so the resulting preference can be reviewed.

Windows remains responsible for final route selection. More-specific routes, application-level interface binding, existing connections, and other routing-table entries can take precedence over the configured interface preference.

## Configuration

PathSelect stores its settings in `PathSelect.json` beside the executable. The application reads this file during startup and writes changes when the Settings page is saved. If the file does not exist, PathSelect creates it with default values.

The configuration contains:

| Section | Purpose |
| --- | --- |
| `Paths` | Adapter GUIDs, display names, and optional gateway overrides for Path A and Path B. |
| `Diagnostics` | Internet ping and DNS lookup targets. |
| `Timeouts` | The time allowed for an enabled adapter to become operational. |
| `Switching` | Preferred and secondary metrics, the selected operating mode, and the last selected path. |
| `Appearance` | The selected UI theme. |
| `EnableLogging` | Enables or disables the portable troubleshooting log. The default is `false`. |

The default Internet ping target is `1.1.1.1`, and the default DNS lookup host is `google.com`.

Configuration saves use a temporary file and replacement operation to reduce the risk of leaving a partially written configuration. Manual editing is possible while PathSelect is closed, but the JSON structure and values must remain valid.

## Themes

PathSelect includes the following themes:

- Default
- Dracula
- Monokai
- Nord (Polar Night)
- Nord (Snow Storm)

Default is the application's built-in theme. It is compiled into `PathSelect.exe` as an intentional reliability feature, guaranteeing that PathSelect always has a complete, usable interface regardless of whether the external `Themes` directory is missing, inaccessible, or contains damaged files.

Dracula, Monokai, Nord (Polar Night), and Nord (Snow Storm) are shipped external themes. The `Themes` directory also accepts custom WPF resource dictionaries, allowing a new theme to be installed by placing its XAML file beside the shipped external dictionaries.

PathSelect validates every discovered external theme before allowing it to be selected. Validation checks the theme metadata, the complete set of required semantic resources, and the expected type of each resource. Invalid external or custom themes remain visible in Settings with an **(Invalid)** suffix, but they are disabled and cannot be applied. Validation failures are isolated, so one broken theme never prevents other themes from being discovered or PathSelect from starting.

If the theme named in `PathSelect.json` is missing, invalid, or cannot be loaded, PathSelect automatically switches to the embedded Default theme without a prompt or other user intervention.

`Themes\Default.xaml` is documentation, a complete reference implementation, and a template for creating custom themes. The application never loads this disk file, and editing, deleting, renaming, or corrupting it has no effect on the built-in Default appearance. To create a custom theme, copy `Default.xaml` to a new filename such as `MyTheme.xaml`, then edit the copy.

Built-in and external themes define semantic resources rather than control-specific colors. Windows, cards, controls, interaction states, text, validation states, and reusable warning or status notification banners obtain their appearance from resources describing their purpose. This keeps themes maintainable, allows new themed components to reuse existing visual roles, and makes status notifications adapt immediately when the active theme changes. `Themes\Common.xaml` supplies the shared styles and templates used by external themes.

### Built-in Themes

**Default**

![Default theme](docs/screenshots/Theme_Default.jpg)

**Dracula**

![Dracula theme](docs/screenshots/Theme_Dracula.jpg)

**Monokai**

![Monokai theme](docs/screenshots/Theme_Monokai.jpg)

**Nord (Polar Night)**

![Nord Polar Night theme](docs/screenshots/Theme_NordPolarNight.jpg)

**Nord (Snow Storm)**

![Nord Snow Storm theme](docs/screenshots/Theme_NordSnowStorm.jpg)

## Logging

Logging is intended primarily for troubleshooting and is disabled by default. It can be enabled from Settings.

When enabled, PathSelect appends timestamped informational, warning, and error entries to `PathSelect.log` beside the executable. When disabled, it does not create or write the log file. Logging failures are handled as non-fatal errors and do not prevent the application from continuing.

The log remains local to the application directory. PathSelect does not transmit it to an external service.

## Portable Operation

PathSelect is intentionally portable:

- No installer is required.
- It does not write to the Windows Registry.
- It does not use `%AppData%` or `%LocalAppData%`.
- Configuration is stored beside the executable.
- Shipped external themes and custom themes are stored beside the executable.
- The optional log is stored beside the executable.
- The application directory can be copied to another folder or compatible Windows computer.
- Removing the application directory removes the program and its stored data.

The destination directory must allow writes if PathSelect needs to create or update its configuration or log. Copy the complete `Themes` directory to preserve shipped external and custom themes; the executable can still start with its built-in Default theme if that directory is absent. Copy `PathSelect.json` as well when existing settings should move with the application.

## Requirements

To run PathSelect:

- A Windows version that supports WPF and .NET Framework 4.8
- .NET Framework 4.8
- Two Windows Ethernet adapters for the intended two-path workflow
- Permission to approve the Windows administrator elevation prompt

Administrative privileges are required because enabling or disabling adapters and changing interface metrics modify system-wide network configuration. PathSelect requests the required elevation when it starts.

To build PathSelect:

- .NET Framework 4.8 Developer Pack or Targeting Pack
- Visual Studio or another compatible MSBuild environment with WPF build support
- A compatible .NET SDK if using the `dotnet` command-line build

## Building

Open `PathSelect.sln` in a compatible Visual Studio or MSBuild environment, select the desired configuration, and build the solution.

From PowerShell, an equivalent Release build is:

```powershell
dotnet restore .\PathSelect.sln
dotnet build .\PathSelect.sln -c Release
```

The Release output directory is:

```text
bin\Release\net48\
```

## Release Output

A deployable application directory contains the following files:

```text
PathSelect.exe
Themes\
    Common.xaml
    Default.xaml
    Dracula.xaml
    Monokai.xaml
    Nord.xaml
    NordSnowStorm.xaml
PathSelect.json       created on first run if it does not already exist
PathSelect.log        created only when logging is enabled
```

| Item | Purpose |
| --- | --- |
| `PathSelect.exe` | The WPF application, application icon, and PathSelect managed code. |
| `Themes\Common.xaml` | Shared semantic resources, control templates, and reusable styles for external themes. |
| `Themes\Default.xaml` | Documentation and a complete template for custom themes; it is never loaded at runtime. |
| Other `Themes\*.xaml` files | Shipped external and custom color palettes validated and discovered by the application. |
| `PathSelect.json` | Portable user configuration read at startup and updated from Settings. |
| `PathSelect.log` | Optional local troubleshooting log. It is absent until logging is enabled. |

The shipped external theme dictionaries are intentional deployment files. The canonical Default theme and its shared styles are embedded in the executable as a guaranteed fallback and are never loaded from `Themes\Default.xaml`.

## Third-Party Libraries

PathSelect does not use NuGet packages or third-party libraries. No third-party DLLs are expected beside `PathSelect.exe`.

PathSelect's own managed code is compiled into `PathSelect.exe`. WPF, base class library components, networking APIs, serialization support, and `System.Management` are provided by .NET Framework and Windows at runtime; they are not bundled as application-local DLLs.

The project explicitly references `System.Management` to use Windows Management Instrumentation and CIM for adapter discovery, adapter state changes, route inspection, and interface metric management.

## Project Structure

| Path | Purpose |
| --- | --- |
| `PathSelect.sln` | Solution file. |
| `PathSelect.csproj` | WPF project and build configuration. |
| `App.xaml` / `App.xaml.cs` | Application startup and service composition. |
| `Application\` | Manifest and application-level definitions. |
| `Assets\` | Application icon and vector source. |
| `Configuration\` | JSON configuration model and persistence. |
| `Dialogs\` | Dialog service abstractions and implementation. |
| `Logging\` | Optional portable logging. |
| `Models\` | Adapter, route, configuration, and operation models. |
| `Services\` | Networking, switching, routing, and theme services. |
| `Themes\` | Shared styles and external theme palettes. |
| `Utilities\` | Commands, converters, paths, and shared helpers. |
| `ViewModels\` | Main, Settings, shell, and About presentation logic. |
| `Views\` | WPF windows and user controls. |

The application follows an MVVM structure. Views handle presentation, ViewModels expose state and commands, and focused services perform configuration, adapter, routing, theme, dialog, and logging work.

## Known Limitations

- PathSelect is designed for one specific two-Ethernet-adapter workflow; it is not a general network-profile or routing-table editor.
- It requires administrative privileges for all launches because its primary operations change system network configuration.
- Priority Routing expresses a preference through interface metrics. Windows routing rules, more-specific routes, existing connections, VPN software, and application-specific binding can produce a different result.
- An adapter that is disconnected, missing, administratively restricted, or unable to obtain valid network configuration may not become operational within the configured timeout.
- Shipped external and custom themes depend on valid XAML and `Themes\Common.xaml`. Invalid themes are shown as unavailable, and PathSelect falls back automatically to its embedded Default theme.
- The application does not replace full Windows networking diagnostics or vendor-specific adapter tools.

## License

PathSelect is licensed under the MIT License.

## Author

David Courtney

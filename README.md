# AzureVMControl

A Windows desktop application for managing Azure Virtual Machine power states.

## Features

- Connect to Azure using DefaultAzureCredential (Azure CLI, Visual Studio, Managed Identity) or Service Principal
- Browse all accessible tenants, resource groups, and virtual machines
- View real-time VM power state with colour-coded indicator
- Start or Shutdown VMs with confirmation dialog
- Timestamped execution log with auto-scroll
- Rolling log files in `%APPDATA%\AzureVMControl\Logs`

## Requirements

| Requirement | Version |
|-------------|---------|
| .NET SDK | 8.0+ |
| Windows | 10 / 11 |
| Visual Studio | 2022 (optional) |
| Azure CLI | Latest (for DefaultAzureCredential) |

## Authentication Setup

### Option 1 — Azure CLI (Recommended for development)

```powershell
az login
az account set --subscription <subscription-id>
```

### Option 2 — Service Principal

Edit `appsettings.json`:

```json
{
  "Azure": {
    "AuthenticationMode": "ServicePrincipal",
    "ServicePrincipal": {
      "TenantId": "<your-tenant-id>",
      "ClientId": "<your-app-registration-client-id>",
      "ClientSecret": "<your-client-secret>"
    }
  }
}
```

The Service Principal requires these RBAC roles on each subscription you want to manage:

- **Reader** — enumerate resource groups and VMs
- **Virtual Machine Contributor** — start/stop VMs

## Build & Run

```powershell
# Restore packages
dotnet restore

# Debug run
dotnet run

# Release build
dotnet publish -c Release -r win-x64 --self-contained true -o .\publish
```

## Project Structure

```
AzureVMControl/
├── AzureVMControl.csproj
├── AzureVMControl.sln
├── Program.cs                          # DI container setup, app entry point
├── appsettings.json
│
├── Configuration/
│   └── AppSettings.cs                  # Strongly-typed config classes
│
├── Models/
│   ├── TenantModel.cs
│   ├── ResourceGroupModel.cs
│   └── VMModel.cs                      # Includes VMPowerState constants
│
├── Helpers/
│   └── Logger.cs                       # UI console + rolling file logger
│
├── Services/
│   ├── AzureAuthenticationService.cs   # DefaultAzureCredential / SP factory
│   ├── AzureTenantService.cs           # List tenants
│   ├── AzureResourceGroupService.cs    # List resource groups per tenant
│   └── AzureVMService.cs               # List VMs, get status, start, shutdown
│
└── Forms/
    ├── MainForm.cs                     # Event handlers and business logic
    └── MainForm.Designer.cs            # Control layout (generated-style)
```

## NuGet Packages

| Package | Version | Purpose |
|---------|---------|---------|
| Azure.Identity | 1.12.1 | DefaultAzureCredential and SP auth |
| Azure.ResourceManager | 1.13.0 | ARM client base |
| Azure.ResourceManager.Compute | 1.6.0 | VM operations |
| Azure.ResourceManager.Resources | 1.9.1 | Subscriptions and resource groups |
| Microsoft.Extensions.Configuration | 8.0.0 | appsettings.json loading |
| Microsoft.Extensions.Configuration.Json | 8.0.0 | JSON config provider |
| Microsoft.Extensions.DependencyInjection | 8.0.1 | DI container |

## UI Layout

```
┌─────────────────────────────────────────────────────┐
│  Azure VM Control                                   │  ← Blue header
│  Virtual Machine Power Management                   │
├─────────────────────────────────────────────────────┤
│  Connection                                         │
│  Tenant:          [ ComboBox                    ▼ ] │
│  Resource Group:  [ ComboBox                    ▼ ] │
│  Virtual Machine: [ ComboBox                    ▼ ] │
├───────────────────────┬─────────────────────────────┤
│  Current VM Status    │  VM Action                  │
│  ● Running            │  ● Start VM                 │
│                       │  ○ Shutdown VM              │
├───────────────────────┴─────────────────────────────┤
│  [ Start VM ]  [ Refresh ]  [ Clear Log ]  [====]  │
├─────────────────────────────────────────────────────┤
│  Execution Log                                      │
│  [2026-06-24 10:00:01] [INFO ] Loading tenants...  │
│  [2026-06-24 10:00:03] [INFO ] Tenant selected...  │
│  ...                                                │
└─────────────────────────────────────────────────────┘
```

## Deployment

For a single-file self-contained executable:

```powershell
dotnet publish -c Release -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o .\publish
```

Copy `publish\AzureVMControl.exe` and `publish\appsettings.json` to the target machine.

## Licence

MIT

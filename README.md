<img src="docs/easyupdate.jpg" width="100%" alt="Illustration: backup, update and restore on a server">

# EasyUpdate

EasyUpdate installs application updates on a Windows server outside working hours. You plan an update in a web application, and a Windows Service runs it at the chosen time. The service backs up the current version first and restores it if the update fails.

> **Auf Deutsch:** EasyUpdate spielt Anwendungs-Updates außerhalb der Arbeitszeiten ein. Geplant wird im Browser, ausgeführt wird von einem Windows-Dienst. Er sichert vorher die aktuelle Version, stellt sie bei einem Fehler wieder her und informiert den Verantwortlichen per E-Mail.

**Built with:** C#, .NET 10, ASP.NET Core MVC, ASP.NET Core Identity, Entity Framework Core, SQL Server, Windows Service, MailKit, PowerShell

## What happens during an update

1. The service checks the database every two minutes for updates that are due.
2. It copies the application folder to a backup folder.
3. It runs the deploy script of that application.
4. **If the script succeeds**, the new version number is saved and the backup is deleted.
5. **If the script fails**, the service runs the rollback script with the backup and emails the person who planned the update.
6. If the rollback fails too, the backup is kept, and the email says where it is.

A script that runs longer than 30 minutes is stopped and counts as failed. The output of every script is saved and can be read in the web application.

## The web application

- Register applications with their folder, deploy script and rollback script
- Plan an update with a target version, package path and start time
- Cancel an update that has not started yet
- See planned updates, and the history with status, reason and log

All of these pages need a login. Users can change their password, and reset a forgotten one through a link sent by email.

## Projects in the solution

| Project | Task |
|:--|:--|
| `EasyUpdate` | Web application for planning updates |
| `EasyUpdate.UpdateService` | Windows Service that runs them |
| `EasyUpdate.Data` | Entities, database context and migrations, used by both |

The web application and the service do not call each other. They share only the database, so a planned update still runs when the website is stopped.

## Run it on your computer

You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download), SQL Server or LocalDB, and the EF Core tool (`dotnet tool install --global dotnet-ef`).

Run these commands in PowerShell, in the folder of the solution:

```powershell
$env:ConnectionStrings__MyConnection = "Server=(localdb)\MSSQLLocalDB;Database=EasyUpdate;Trusted_Connection=True;TrustServerCertificate=True"
dotnet ef database update --project EasyUpdate.Data --startup-project EasyUpdate
dotnet run --project EasyUpdate --launch-profile http
```

Open http://localhost:5109, register an account and log in.

Start the service in a second PowerShell window. Set the same connection string there first:

```powershell
$env:ConnectionStrings__MyConnection = "Server=(localdb)\MSSQLLocalDB;Database=EasyUpdate;Trusted_Connection=True;TrustServerCertificate=True"
dotnet run --project EasyUpdate.UpdateService
```

### Settings of the web application

| Setting | Meaning |
|:--|:--|
| `ConnectionStrings:MyConnection` | Database |
| `App:PublicUrl` | Address people use to open EasyUpdate, for example `https://easyupdate.example.com`. Links in password reset emails start with it. Without it, no reset emails are sent outside development. |
| `Smtp:Host`, `Port`, `From`, `User`, `Password` | Mail server for the password reset emails |
| `Smtp:Security` | `StartTls` by default, or `SslOnConnect` for port 465 |

### Settings of the service

| Setting | Meaning |
|:--|:--|
| `ConnectionStrings:MyConnection` | Database, the same one as for the web application |
| `Smtp:Host`, `Port`, `From`, `User`, `Password` | Mail server for the failure emails. Without it, updates still run, but no email is sent. |
| `Update:BackupRoot` | Folder for the backups. If empty, the temp folder is used. |

Keep passwords out of `appsettings.json`: use environment variables or user secrets.

## Deploy and rollback scripts

Each application has two PowerShell scripts (`.ps1`). An exit code other than 0 means that the script failed.

**Deploy script:** receives the package path and the application folder.

```powershell
param([string]$PackagePath, [string]$AppFolder)
$ErrorActionPreference = 'Stop'
# Stop your app here, for example: Stop-Service MyApp
Copy-Item "$PackagePath\*" $AppFolder -Recurse -Force
# Start it again: Start-Service MyApp
```

**Rollback script:** receives the backup folder and the application folder.

```powershell
param([string]$BackupFolder, [string]$AppFolder)
$ErrorActionPreference = 'Stop'
# Stop your app here, for example: Stop-Service MyApp
Get-ChildItem $AppFolder -Force | Remove-Item -Recurse -Force
Copy-Item "$BackupFolder\*" $AppFolder -Recurse -Force
# Start it again: Start-Service MyApp
```

## Known limits

- EasyUpdate is meant for an internal network, not for the open internet. Every user can plan updates for every application, and there are no roles yet.
- Anyone who can open the web application can register an account.
- There are no automated tests yet.

## Author

Houssem Farid, software developer for C# and .NET in Hamburg: [Portfolio](https://farid-dev.runasp.net) · [GitHub](https://github.com/houssem57)

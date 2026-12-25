# KeyVault

KeyVault is a local Windows Forms utility for saving LLM provider names, custom HTTP/HTTPS endpoints, and optional API keys, then copying them to the clipboard.

## Features

- Add, edit, and delete provider entries
- Search by provider name or endpoint
- Copy an endpoint or API key directly from each row
- Mask API keys by default
- Dark mode, with windows excluded from screen capture
- Encrypt stored data with Windows DPAPI for the current user

## Run on Windows

Install the .NET 10 Desktop Runtime, then run the published executable. To build from source, install the .NET 10 SDK and run:

```powershell
dotnet restore KeyVault.sln
dotnet build KeyVault.sln -c Release
dotnet run --project src/KeyVault -c Release
```

You can also open `KeyVault.sln` in Visual Studio 2026.

## Storage and security

- Data is stored at `%LocalAppData%\KeyVault\entries.kv`.
- The file is encrypted with Windows DPAPI using the current user account. Other Windows users and other machines cannot decrypt it.
- The app makes no network requests and does not transmit endpoints or API keys.
- API keys are copied to the Windows clipboard. Clear the clipboard after use when the PC is shared.

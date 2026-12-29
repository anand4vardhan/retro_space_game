# Space Impact 1108 — Single-File Windows Installer

Everything needed to run **Space Impact 1108** on any Windows 10/11 laptop is bundled inside **one standalone file**:

- **`SpaceImpact1108-Setup.exe`**

Your original game folder (`a:\Anti\screensaver`) was **not modified**.

## What `SpaceImpact1108-Setup.exe` Does
- Contains the complete game (`SpaceImpact1108.exe`, `index.html`, `styles.css`, `assets/icon-256.png`, and all `js/` modules) compressed inside the executable.
- Installs per-user to `%LOCALAPPDATA%\Programs\SpaceImpact1108` (**no Administrator rights required** — `asInvoker` manifest).
- Includes Zip-Slip path traversal protection while extracting.
- Optionally creates **Desktop** & **Start Menu** shortcuts with the game icon.
- Registers a clean uninstaller in **Windows Installed Apps** (`HKCU\...\Uninstall\SpaceImpact1108`).
- Supports silent install (`SpaceImpact1108-Setup.exe /S`) and uninstall (`SpaceImpact1108-Setup.exe /uninstall`).

## Important Note About Windows Security / SmartScreen on Other PCs
There is **no legitimate code, manifest, or bundler trick** that makes an **unsigned** `.exe` automatically skip Windows SmartScreen (*"Windows protected your PC"*) on someone else's desktop:
- **For zero SmartScreen warnings on any PC**, sign `SpaceImpact1108-Setup.exe` with a trusted **Authenticode Code Signing Certificate** (from DigiCert, Sectigo, SSL.com, or Microsoft Azure Trusted Signing) using:
  ```powershell
  .\Sign-Installer.ps1 -PfxPath C:\path\to\your-cert.pfx
  ```
- **When sharing unsigned** (friends/personal laptops):
  1. Copy `SpaceImpact1108-Setup.exe` (and optionally `checksums.sha256`).
  2. Recipients can verify integrity via:
     ```powershell
     Get-FileHash SpaceImpact1108-Setup.exe -Algorithm SHA256
     ```
  3. On Windows SmartScreen, click **More info → Run anyway** (or right-click `SpaceImpact1108-Setup.exe` → **Properties → check "Unblock"**).

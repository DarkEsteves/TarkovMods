# SPTMiniLauncher — Fixes aplicados na conversão para SPT 4.0.13

Registo de todas as alterações feitas em relação ao source original do autor
(pasta `SourceOrigin`), para adaptar o launcher ao layout de ficheiros e ao
comportamento do SPT 4.0.13.

---

## 1. Conversão de paths (`SPT_Runtime` → layout 4.0.13)

O source original usa a estrutura do SPT 4.1, onde o servidor vive numa
subpasta `SPT_Runtime`. No SPT 4.0.13 tudo vive directamente na pasta
`server_path` (ex: `J:\Jogos\SPT-4.0.13\SPT`).

**Ficheiros:** `Form1.cs`, `controlWindow.cs`, `optionsWindow.cs`,
`modExport.cs`, `outputWindow.cs`, `profileSelector.cs`, `Modlist.cs`,
`addThirdParty.cs`

Regras de conversão aplicadas:
- `server_path\SPT_Runtime\user` → `server_path\user`
- `server_path\SPT_Runtime\SPT_Data` → `server_path\SPT_Data`
- `server_path\SPT_Runtime\SPT.Server.exe` → `server_path\SPT.Server.exe`
- `server_path\SPT_Runtime\SPT.Launcher.exe` → `server_path\SPT.Launcher.exe`
- `SPT_Data\Server\database` → `SPT_Data\database` (a subpasta `Server` não
  existe no 4.0.13; verificado contra a instalação real)
- `SPT_Data\Server\configs` → `SPT_Data\configs`

## 2. `EscapeFromTarkov.exe` e `BepInEx` um nível acima

No SPT 4.0.13, o executável do jogo e o `BepInEx` ficam na pasta *root*
(ex: `J:\Jogos\SPT-4.0.13\`), um nível acima do `server_path`.

**Ficheiros:** `Form1.cs`, `optionsWindow.cs`, `modExport.cs`, `controlWindow.cs`

- `EscapeFromTarkov.exe`: em `Form1.cs` (bypass launcher, 2 ocorrências) e
  `optionsWindow.cs` (4 ocorrências) — `Path.Combine(server_path, "..", "EscapeFromTarkov.exe")`
- `BepInEx`: fallback adicionado — se `server_path\BepInEx` não existir, usa
  `server_path\..\BepInEx`:
  - `Form1.cs`: `fetchInstalledMods()`, "Open client mods", "Open client modlist"
  - `modExport.cs`: todas as verificações de `bepinFolder` (6 ocorrências)
  - `controlWindow.cs`: botões "BepInEx » config" e "BepInEx » plugins"

## 3. `addThirdParty.cs` — parser de paths de third-party tools

A versão original tinha código que não compila (`Array.IndexOf(parts)` sem o
segundo argumento) e usava `SPT_Runtime` no parser de paths. Substituído pelo
ficheiro equivalente da versão 4.0.13 que já funcionava: split por `\`,
procura `user\mods` no caminho, e grava o caminho relativo a partir de
`mods\`. O `runThirdPartyApp` no `Form1.cs` resolve esse caminho relativo
para `server_path\user\mods\...` — compatível.

## 4. Detecção da porta do servidor — multi-IP (`CheckPort`)

**Problema:** o `CheckPort` original tinha `client.Connect("127.0.0.1", port)`
hardcoded. Com o Fika (ou qualquer setup onde o servidor se liga a outro IP —
ex: Radmin VPN `26.x.x.x`), o check em loopback nunca responde, o estado fica
eternamente "Server: Loading" e o launcher nunca abre automaticamente.

**Fix (`Form1.cs` — `CheckPort` + novo `GetCandidateIPs`):**
- `CheckPort` tenta agora uma lista de IPs candidatos, cada um com timeout de
  700ms (`ConnectAsync` + `Wait(700)`):
  1. `127.0.0.1`
  2. IP de `SPT_Data\database\server.json` (campo `ip`)
  3. Host do URL que o próprio SPT.Launcher usa (`user\launcher\config.json`,
     campo `Server.Url`) — é este que apanha o IP da VPN
  4. IP local da LAN (`GetLocalIPAddress()`)
- Basta um responder para chamar `runLauncher()`.
- Consola escreve `Server detected on {ip}:{port}!` quando detecta.


## 5. Auto-launch of the launcher once the server is ready

**Problems fixed (`Form1.cs`):**
- **`isServerOnly` race:** the "Launch SPT" handler had
  `startLaunch(false); isServerOnly = false;` — the `BackgroundWorker` could
  read the field before the 2nd line ran. Order swapped. The `startLaunch`
  parameter was renamed to `serverOnly` (it shadowed the field of the same name).
- **Wrong thread:** `runLauncher()` was called directly on the
  `BackgroundWorker` thread (it touches the UI and does `Process.Start`).
  It is now invoked via `this.Invoke(...)` on the UI thread when the handle
  exists.
- **Silent errors:** if the auto-start fails, a MessageBox now appears with
  the reason (`"Server detected on {ip}:{port}, but failed to auto-start
  the SPT Launcher: ..."`) instead of an invisible `Debug.WriteLine`.

## 6. Internal server without a window (Timed Launcher / Internal SPT Server)

**Problem:** the original started the server with `RedirectStandardOutput=true`
to embed the output in the "Server Output" window. In SPT 4.0.13 the server
requires a real console on startup (`SPTarkov.Server.Program.SetConsoleOutputMode`)
and crashes with **"Unable to get console mode"** when stdout is redirected.

**Fix (`Form1.cs` — `runServer`, `timedLauncherToggle` branch):**
```csharp
akiServer.StartInfo.UseShellExecute = false;
akiServer.StartInfo.RedirectStandardOutput = false;
akiServer.StartInfo.CreateNoWindow = !serverOutputting;
```
- Without redirection, Windows creates a real hidden console → the server
  does not crash.
- With `Display server output: Disabled` → server 100% internal, no window.
- With `Display server output: Enabled` → visible external console (the only
  way to see the output; embedding it is not possible — see point 7).

## 7. "Display server output on start" option disabled

**File:** `optionsWindow.cs` — `bEnableServerOutput_Click` + settings loading.

The option is now locked to `Disabled`:
- When clicked, a MessageBox explains it is not available in this version
  (the SPT 4.0.13 server requires a real console and crashes if its stdout is
  redirected to the launcher's embedded window).
- If the setting was saved as `true` in old sessions, it is corrected to
  `false` when the options window opens.

Reason: the limitation is in the SPT 4.0.13 server executable — there is no
way to embed the output in the launcher without the crash above. The output
is always visible in the external `SPT.Server.exe` console.

## 8. Game launch arguments (bypass launcher)

**File:** `Form1.cs` — `runLauncher`

The `EscapeFromTarkov.exe` launch arguments ("Bypass Launcher" mode) were
updated to the format required by SPT 4.0.13 (inherited from the author's
updated source):
- `-force-gfx-jobs native` prefix
- `BackendUrl` using `https://` (not `http://`)
- extra `"MatchingVersion":"live"` field

## 9. Build

`dotnet build SPTMiniLauncher.csproj -c Release` → **0 Errors** (only
pre-existing warnings from the original code). Output:
`bin\Release\net48\SPT Launcher.exe`

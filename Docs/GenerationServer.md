# Generation server

ImmortalClerk doesn't make its pictures and stories itself. Every game instance asks the **generation server**
for them over the network. The server runs on one Windows computer with an NVIDIA GPU, next to two programs it
starts and drives:

- **Forge** (Stable Diffusion WebUI Forge) with the **SD-Turbo** model, for the pictures;
- **Ollama** with **Gemma 3 4B**, for the stories and the image descriptions.

```
 game (player 1) ─┐                      ┌─ Forge  127.0.0.1:7860   (pictures)
 game (player 2) ─┼─ HTTPS :8790 ─ server┤
 game (Editor)   ─┘   key + pinned cert  └─ Ollama 127.0.0.1:11435  (stories)
```

Only the server can be reached from outside. Forge and Ollama accept connections only from that computer.

This page has four parts:

1. [Hosting a server](#1-hosting-a-server): for whoever runs the GPU computer.
2. [Connecting as a player](#2-connecting-as-a-player).
3. [Security](#3-security).
4. [Developer reference](#4-developer-reference): API, settings, files, building the installer.

---

## 1. Hosting a server

### Requirements

- Windows 10 or 11, with an NVIDIA GPU that has 6 GB of video memory or more.
- About 25 GB of free disk space.
- A router where you can forward a port, to be reachable from the internet.

### Install

1. Get the installer: `Server/Installer/Output/ImmortalClerkServer-Installer.zip`. To make it yourself, see
   [Building the installer](#building-the-installer).
2. Unzip it where the server should stay (a short path such as `D:\Clerk` is best): it is installed in
   `ImmortalClerkServer`, next to `Install.bat`. Double-click **`Install.bat`**. Accept the administrator prompt.
3. Wait. The first time, it downloads Forge, Ollama and their models (about 12 GB). An interrupted download
   resumes where it stopped. Models already on the computer aren't downloaded again: see
   [Models and graphics card](#models-and-graphics-card).

   Afterwards, the server starts and Forge installs its own Python packages, which takes 10 to 20 minutes.
   Follow it in `ImmortalClerkServer\Server\logs\server.log`.
4. Open **`ImmortalClerkServer\connection.txt`**. It has the server's address, its certificate fingerprint
   and, for each player, a key and the exact settings to give them.

**From the game's project**, run `Server\Installer\Install.bat` directly. Nothing is copied: it uses the
project's own `Server`, `forge` and `ollama` folders (and downloads Forge and Ollama there if they are missing).
The differences from the tables below:

- `connection.txt` is at the project root, and `New-PlayerKey.ps1` stays in `Server\Installer`.
- The settings and keys are in `Server\server_config.local.json`, ignored by git, like the certificate.
  `Server\server_config.json` stays the development settings.
- `Uninstall.bat -DeleteFiles` deletes nothing there.

Options go after `Install.bat` in a command prompt, for example `Install.bat -Players 4 -PublicHost clerk.example.org`:

| Option | Default | What it does |
| --- | --- | --- |
| `-Players N` | 1 | How many access keys to make, one per player or group. Only used on the first install. |
| `-PublicHost name` | none | The address players use from the internet: a domain name or your public IP. Used in `connection.txt` and in the certificate. |
| `-Port N` | 8790 | The TCP port players connect to. |
| `-InstallDir path` | `ImmortalClerkServer`, next to `Install.bat`; from the game's project, the project itself | Where everything goes. This and the other folder options accept relative paths, which start from the folder of `Install.bat`. |
| `-BehindProxy` | off | For a web server or tunnel on the same computer that does the HTTPS (Apache, cloudflared): listen on 127.0.0.1 only, in HTTP, without a firewall rule. Remembered the next times; to go back, set `host` to `0.0.0.0` in the settings file and run the installer again. |
| `-AtStartup` | off | Start the server with Windows, even when nobody is logged on. By default it only starts by hand. |
| `-Source folder` | none | Copy `forge` and `ollama` from this folder instead of downloading them. An offline package is found automatically. |
| `-ForgeFolder` / `-OllamaFolder` | none | Use an existing Forge or Ollama where it is, without copying it. |
| `-SearchMinutes N` | 3 | How long to look on the drives for models already there. `0` checks only the usual folders. |
| `-StoriesOn` | Auto | `GPU` or `CPU`: where the story model runs. Auto decides from the card's memory. |
| `-ShareOllama` | off | Take the stories from the Ollama already running on the computer: see [Sharing Ollama](#sharing-ollama-with-other-projects). Updates remember it. |
| `-OwnOllama` | off | Go back to the server's own Ollama. |
| `-SharedOllamaPort N` | 11434 | The port of the shared Ollama. |
| `-StoryModel name` | `gemma3:4b` | Another story model from Ollama's library. Updates keep the one in use, except the old default, `llama3.2:3b`: they replace it unless you name it here. |
| `-NoSystemChanges` | off | Skip the firewall rule and the scheduled task. For a test install without administrator rights. |
| `-NoStart` | off | Don't start the server at the end. |

What the installer sets up:

| What | Where |
| --- | --- |
| Server, settings, certificate, logs | `ImmortalClerkServer\Server\` |
| Forge and its model | `ImmortalClerkServer\forge\` |
| Ollama and its model | `ImmortalClerkServer\ollama\` |
| Players' connection details | `ImmortalClerkServer\connection.txt` |
| Firewall rule (inbound TCP 8790) | Windows Firewall, "ImmortalClerk Generation Server" |
| Task that runs the server, and restarts it if it stops | Task Scheduler, "ImmortalClerk Generation Server" |

### Models and graphics card

Before downloading a model, the installer looks for it on the computer:

1. in the install folder and `-Source`;
2. where other programs keep it: Ollama's `models` folder, Hugging Face's cache and `Downloads`, for every user;
3. on every local drive, for up to 3 minutes. Windows' own folders, links and cloud folders are skipped.

The image model is stored at half its size, `sd_turbo_fp16.safetensors`, which the installer makes from the published
`sd_turbo.safetensors`. The pictures are practically the same, with half the disk space and half the memory while
loading. Either file is recognised. A downloaded model is checked the same way before it is used.

A copy is used only if its size and SHA-256 are right, so a damaged or different file is never taken. The
original isn't touched.

The installer then reads the NVIDIA card's memory to decide where the models run:

| Card's memory | Pictures | Stories |
| --- | --- | --- |
| 8 GB or more | GPU | GPU |
| Less than 8 GB | GPU | Processor (slower) |
| No NVIDIA card | Not supported: very slow, or fails | Processor |

It also warns when the card has less than 4 GB, or when its driver is too old for Forge. `-StoriesOn GPU` or
`-StoriesOn CPU` overrides the choice, which is saved as `ollama.run_on_cpu` in `server_config.json` and kept by later
updates.

### Sharing Ollama with other projects

If the computer already runs Ollama for another project, `Install.bat -ShareOllama` uses that one instead of installing a
second. Both projects then share one loaded model, `gemma3:4b`, which takes about 4 GB of the card's memory once instead of
twice. With the pictures, count on an 8 GB card being nearly full.

- The installer asks that Ollama for the model, and downloads it only if it isn't there.
- That Ollama must be running during the install. Afterwards, if it is closed when the game asks for a story, the server
  opens the Ollama app of the Windows user it runs as (`ollama.app` below). The first story then waits a few seconds more.
- The model is shared only if the other project uses the same one (or one made from it), with the same length of text:
  `num_ctx` 8192 there, `ollama.context_tokens` here.

### Making it reachable from the internet

1. **Fixed local address.** In your router, reserve an address for the server computer (a "DHCP reservation"),
   so it keeps the same one.
2. **Port forwarding.** Forward TCP port 8790 to that address. `connection.txt` lists the computer's local
   addresses.
3. **Public address.** Players need your public address, shown on the router's status page.

   If it changes from time to time, use a free dynamic DNS service, which gives you a name like
   `clerk.duckdns.org` that follows your address. Then run `Install.bat -PublicHost clerk.duckdns.org` again.
   The keys and certificate are kept.
4. **Check from outside.** From another network, for example a phone's connection, start the game with the
   player settings and look for `[GenerationServer]` lines in its log.

Some internet providers put customers behind a shared address ("CGNAT"), where port forwarding can't work. If
forwarding is set up and still nothing gets through, ask your provider for a public IPv4 address. You can also
rent a GPU machine in the cloud and install the server there.

### Managing the server

| Task | How |
| --- | --- |
| Add a player | `powershell -ExecutionPolicy Bypass -File ImmortalClerkServer\Server\New-PlayerKey.ps1 -PublicHost <name>`, then restart the server. It prints the new player's settings. |
| Remove a player | Delete their key from `"keys"` in `Server\server_config.json`, then restart the server. |
| Start (it doesn't start with Windows, unless installed with `-AtStartup`) | Task Scheduler › "ImmortalClerk Generation Server" › Run, or `Start-ScheduledTask -TaskName "ImmortalClerk Generation Server"` |
| Restart | Task Scheduler › "ImmortalClerk Generation Server" › End, then Run. |
| See what it does | `Server\logs\server.log`: one line per picture and story, plus blocked addresses. |
| Update | Unzip the newer installer over the old one and run `Install.bat`; from another folder, add `-InstallDir <the installed folder>`. Keys, certificate and hand-edited settings are kept. |
| Uninstall | `Uninstall.bat` removes the task and the firewall rule. `Uninstall.bat -DeleteFiles` also deletes the install folder. |
| Move it | End the task, move the whole folder, then run `Install.bat` again from its new place. |
| New certificate | Delete `Server\cert.pem` and `Server\key.pem`, run `Install.bat` again, and send every player the new fingerprint. |

---

## 2. Connecting as a player

The host sends you three things: the server's **address**, your **key**, and the server's **certificate
fingerprint** (64 letters and digits). Give them to the game in one of these ways:

**A settings file next to the game.** Create `generationServer.json` in the folder that holds `ImmortalClerk.exe`:

```json
{"url": "https://clerk.example.org:8790", "key": "your-key", "cert": "AB12...64 characters...EF"}
```

**Or the command line**, for example in a shortcut:

```
ImmortalClerk.exe -server https://clerk.example.org:8790 -server-key your-key -server-cert AB12...EF
```

**Or environment variables:** `IMMORTALCLERK_SERVER`, `IMMORTALCLERK_SERVER_KEY` and `IMMORTALCLERK_SERVER_CERT`.

When nothing is set, the game looks for a server on its own computer (`http://127.0.0.1:8790`).

Keep your key private. Anyone who has it can use the host's GPU in your name.

### The browser (WebGL) version

A browser only lets a page call the server if the server accepts the page's address:

- A page served from your own computer (`http://localhost:...` or `http://127.0.0.1:...`) is always accepted.
- For a game published on a site, the host adds the site's address to `server_config.json` and restarts the
  server: `"web_origins": ["https://clerk.example.org"]`. Use the scheme and host only (and the port, if it isn't
  the usual one), without a path.

Two things differ from the desktop version:

- **Settings are built in.** There's no file next to the game and no command line, so set the address in
  `Assets/Resources/generationServer.json` before building. A key put there can be read by anyone who opens the
  page: use a separate key, which you can remove.
- **The certificate must be a public one.** Browsers can't pin a fingerprint and refuse the installer's
  self-signed certificate. A page served over `https` also can't call a plain `http` server, except one on the
  player's own computer. Give the server a certificate from a public authority in `"tls"`, or put it behind a proxy
  that has one.

### When it doesn't work

The game's log (`Player.log`, or the Console in the Editor) explains what went wrong:

| Message | Meaning |
| --- | --- |
| `Wrong or missing X-ImmortalClerk-Key (HTTP 401)` | The key is wrong or missing. Copy it again, without spaces. |
| `Too many wrong keys from this address (HTTP 403)` | Too many wrong keys were sent from your address. Wait 15 minutes, then try with the right key. |
| `Too many requests for this key (HTTP 429)` / `Too many ... requests waiting` | You hit your limit. The game catches up by itself, so wait a little. |
| `The server's certificate isn't the expected one` | The fingerprint doesn't match. Either it was mistyped, the host made a new certificate, or something between you and the server is posing as it. Ask the host. |
| `This web page's address isn't in "web_origins"`, or "blocked by CORS policy" in the browser's console | The host must add the site's address to `"web_origins"` and restart the server. |
| `Cannot connect to destination host` / timeout | The server is off, the port isn't forwarded, or the address is wrong. |
| `... isn't HTTPS` warning | The address starts with `http://`, so your key would cross the internet unencrypted. Use `https://`. |

If the server can't be reached, the game keeps working with its shared default images and uses the words alone
for the stories.

---

## 3. Security

What protects the server when it's on the internet:

- **Keys.** Every request needs a key from `"keys"`, compared in constant time. A server listening beyond its
  own computer **refuses to start** without at least one key. It can't detect a tunnel: see
  [Running it during development](#running-it-during-development).
- **HTTPS only.** TLS 1.2 or later. Plain HTTP connections to the port are dropped.
- **Pinned certificate.** The certificate is self-signed, so no certificate authority vouches for it. Instead,
  the game is given its SHA-256 fingerprint and refuses any server whose certificate doesn't match, so nobody
  can pose as your server or read the traffic. Without a fingerprint, an `https` server must have a certificate
  from a public authority.
- **Web pages.** A page in a browser can only use the server from an address in `"web_origins"`, or from the
  computer it runs on. Other sites are refused, even on a server without keys.
- **Blocking.** An address that sends 10 wrong keys within 10 minutes is refused for 15 minutes. Visitors coming through a tunnel or a proxy are told apart, and programs on the server's own computer are never blocked.
- **Limits per key.**
  - At most 96 pictures and 24 stories waiting at once, and 240 requests a minute.
  - At most 64 connections in all.
  - A connection gets 60 seconds to send its request.
  - Bodies are capped at 16 MB and texts at 8000 characters.
- **Fair turns.** Game instances are served in turns, so one game generating its start images doesn't starve
  the others.
- **Backends stay private.** Forge and Ollama listen only on `127.0.0.1`. Players can't reach them, so they
  can't change Forge's settings or models.
- **Secret files.** `server_config.json` or `server_config.local.json` (the keys), `key.pem` (the certificate's private key) and
  `connection.txt` can be read only by administrators, SYSTEM and the user who installed.

What it doesn't do:

- **Per-player secrecy within a key.** Everyone who shares a key shares its limits, and can't be told apart in
  the logs.
- **Content filtering.** A player with a key can send any prompt to the image and story models.
- **Updates to Forge and Ollama.** Run their own updates from time to time.
- **Protection from large floods.** A real denial-of-service attack has to be stopped upstream, by your
  provider or a proxy.

---

## 4. Developer reference

### Files

| File | Role |
| --- | --- |
| `Server/generation_server.py` | The server, run by Forge's bundled Python. Needs only the standard library, plus Pillow (from Forge) to shrink pictures. |
| `Server/halve_model.py` | Makes the half-size copy of the image model. The server runs it by itself when only the full model is there. |
| `Server/server_config.json` | Settings for running the server on the development computer: it listens on 127.0.0.1, with no key. |
| `Server/start_server.bat` | Starts it by hand, with Forge's Python. |
| `Server/Installer/` | Installer scripts: `Install.bat`, `Install-Server.ps1`, `New-PlayerKey.ps1`, `Uninstall*`, `Build-Installer.ps1`, `README.txt`. |
| `Assets/Scripts/GenerationServer.cs` | The game's client: address, key, pinned certificate, requests. |
| `Assets/Scripts/TechImageGenerator.cs` | Asks for pictures (technologies, words, the sentence's influence). |
| `Assets/Scripts/StoryInterpreter.cs` | Asks for stories and image descriptions. |
| `Assets/Scripts/Editor/ImageServerLauncher.cs` | The Editor's **Tools › Generation Server** menu: Start Server, Check Server, Open Server Settings, Launch On Play. |

### Running it during development

On the development computer, Forge and Ollama are in `forge/` and `ollama/` at the project root (both ignored
by git). **Tools › Generation Server › Start Server** runs `Server/start_server.bat`. With **Launch On Play**
ticked, the server starts when you press Play and isn't running yet.

The development settings listen on `127.0.0.1` without a key, so only this computer can use them. They take
the stories from the computer's own Ollama (port 11434, `"start": false`) with `gemma3:4b`, to share one loaded model with
another project. Ollama loads it only once if both ask for the same `context_tokens` (8192) and both leave it on the GPU.
That Ollama must have the model (`ollama pull gemma3:4b`); if it is closed, the server opens its app at the next story. To use the game's own instead, remove `"port"`,
`"start"` and `"context_tokens"`; its `ollama/` folder needs the model too. To test from another machine, install
the server with the installer, or add `"host": "0.0.0.0"`, a key and `"tls"` to `server_config.json`.

**Tunnels need a key too.** A tunnel such as Cloudflare's reaches the server through `127.0.0.1`, so the server can't tell
that it is open to the internet, and starts without a key. Add one to `"keys"` before opening a tunnel, or anyone with its
address can use the GPU. `server_config.json` is tracked by git: don't commit a real key.

### Starting it silently at logon

The server can run with no window at all. It uses Forge's windowless Python (`pythonw.exe`), and Forge and
Ollama start hidden too. Everything they print goes to `Server\logs`:
- `server.log`; past 5 MB, the previous one is kept as `server.log.old`,
- `forge.log`,
- `ollama.log`.

To start it silently every time you log on, and right away, run this from the project folder:

```powershell
powershell -ExecutionPolicy Bypass -File Server\Register-Autostart.ps1 -StartNow
```

This registers the Windows task "ImmortalClerk Generation Server". If Windows refuses to register it, run the
same command from an administrator PowerShell.

| Task | Command |
| --- | --- |
| Register without starting now | `powershell -ExecutionPolicy Bypass -File Server\Register-Autostart.ps1` |
| Stop it until the next logon | `Stop-ScheduledTask -TaskName "ImmortalClerk Generation Server"` |
| Remove it | `powershell -ExecutionPolicy Bypass -File Server\Register-Autostart.ps1 -Remove` |
| Start silently once, without a task | `forge\system\python\pythonw.exe Server\generation_server.py --silent` |
| Use another Python | add `-Python <path to pythonw.exe>` to the register command |

Stopping or removing the task stops the server itself. Forge and Ollama keep running until you close them or
log off.

The task restarts the server within a minute if it stops. Starting a second copy is harmless: when the port is
already taken, it writes that to `server.log` and exits.

The installer has its own task, with the same name, started by hand, which runs the server with a console window. Use
one or the other on a given computer.

### Which pictures the game asks for

Each people paints in the manner of a real civilisation (Maya, Inca, Egyptian...: `Assets/Scripts/ArtCultures.cs`). The
pictures of the first technologies (general, farming, written, oral) and of their words ship with the game in every
manner, in `Assets/Resources/SharedPictures/Cultures`, and are never asked of the server. Everything discovered later is
painted by the server, in the people's own manner; its card shows a turning wreath until it arrives.

`Assets/Resources/SharedPictures/Techs` and `Words` hold the plain versions, shown when a manner has no picture. The rest
of this section is about them.

After changing the pictures' style, untick **Use Built In Pictures** on the Civilisation prefab's image generator
and play once: the server paints them again in the player's `TechImages/_start` and `_words` folders. To ship the
new ones, copy them over the old ones under the same names (without the `_1a2b3c4d` ending), then tick it again.

### How the game finds the server

`GenerationServer.cs` reads its settings in this order. A later source overrides an earlier one, value by value:

1. `Assets/Resources/generationServer.json`, built into the game. It sets the defaults of a build you
   distribute.
2. `generationServer.json` next to the executable. In the Editor, that's the project root, which is ignored by
   git because it holds a key.
3. Environment variables `IMMORTALCLERK_SERVER`, `IMMORTALCLERK_SERVER_KEY` and `IMMORTALCLERK_SERVER_CERT`.
4. Command-line options `-server`, `-server-key` and `-server-cert`.

With none of them, the default is `http://127.0.0.1:8790`. The fingerprint may contain colons or spaces and is
compared without them, case ignored.

Each game instance sends an `X-Client-Id` header (the computer's name plus a random suffix). The server uses it
to take turns.

### API

Every request needs the `X-ImmortalClerk-Key` header (when the server has keys) and should send `X-Client-Id`.
A key with characters other than letters, digits, `-`, `_` and `.` can be sent as `utf8-hex-` followed by its UTF-8
bytes in hexadecimal; the game does this, because Unity refuses some characters in headers.
Bodies are JSON. Errors come back as `{"error": "..."}` with an HTTP status.

**`GET /v1/health`**

```json
{"ok": true, "images": true, "stories": true, "queue": {"images": 0, "stories": 0}, "clients": 2}
```

`images` and `stories` say whether Forge and Ollama answer. `clients` counts instances seen in the last
10 minutes.

**`POST /v1/image`**

```json
{"label": "farming", "prompt": "art nouveau illustration of ...", "width": 512, "height": 512,
 "init_image": "<base64 JPEG or PNG, optional>", "denoising_strength": 0.6}
```

Returns `{"image": "<base64 JPEG>", "seconds": 1.2, "waited": 0.4}`.

- With `init_image`, Forge's img2img is used, with `denoising_strength` between 0 and 1; otherwise txt2img.
- Sizes are rounded down to a multiple of 8, then clamped between 64 and `forge.max_size`.
- The picture is painted at that size, then shrunk to `forge.send_size` before it is sent. SD-Turbo needs 512 to
  paint well: asked for 256 or less, it loses the subject.
- `label` only appears in the log.

**`POST /v1/chat`**

```json
{"what": "story of farming", "system": "You are ...", "user": "...", "format": "json", "temperature": 0.9}
```

Returns `{"content": "<the model's answer>"}`.

- `format` is optional: `"json"` or a JSON schema, passed to Ollama.
- `temperature` is clamped between 0 and 2.

**Status codes**

| Code | Meaning |
| --- | --- |
| 400 | The request is malformed. |
| 401 | The key is wrong or missing. |
| 403 | The address is blocked, or the web page's address isn't accepted. |
| 404 | Unknown path. |
| 413 | The body is too large. |
| 429 | A limit was reached. |
| 502 | Forge or Ollama refused the request. |
| 503 | Forge or Ollama isn't answering. |
| 504 | The request waited longer than `request_timeout_seconds`. |

### `server_config.json`

Every setting is optional. Defaults are in `DEFAULT_CONFIG` in `generation_server.py`. You can give another
file as the first argument: `python generation_server.py other.json`.

| Setting | Default | Meaning |
| --- | --- | --- |
| `host` | `127.0.0.1` | Where to listen. `0.0.0.0` means every network; that requires keys. |
| `port` | 8790 | Port. |
| `keys` | `[]` | Accepted keys. `key` (a single string) is still read, for older files. |
| `tls` | none | `{"cert": "cert.pem", "key": "key.pem"}`, paths relative to the server's folder: HTTPS only. |
| `web_origins` | `[]` | Addresses of the sites that serve the browser version. Pages from localhost are always accepted. |
| `limits.max_connections` | 64 | Connections at once. Past it, new ones are dropped. |
| `limits.queued_images_per_key` | 96 | Pictures waiting per key. |
| `limits.queued_stories_per_key` | 24 | Stories waiting per key. |
| `limits.requests_per_minute_per_key` | 240 | Requests per key per minute. |
| `limits.failed_keys_before_block` | 10 | Wrong keys (within 10 minutes) before an address is blocked. |
| `limits.block_minutes` | 15 | How long it stays blocked. |
| `start_backends` | true | Start Forge and Ollama if they aren't running. |
| `backend_startup_seconds` | 600 | How long to wait for them to answer. |
| `request_timeout_seconds` | 1800 | How long a request may wait in the queue and run. |
| `forge.folder` | `../forge` | Forge's folder, relative to the server's folder. |
| `forge.url` | `http://127.0.0.1:7860` | Where Forge answers. |
| `forge.checkpoint` | `sd_turbo_fp16.safetensors` | Model file in `webui/models/Stable-diffusion`. A missing `..._fp16` file is made from the full one next to it. |
| `forge.modules` | `[]` | Extra VAE or text-encoder files, for models that need them. |
| `forge.steps`, `sampler`, `scheduler`, `cfg_scale` | 4, Euler a, SGM Uniform, 1.0 | Generation settings, tuned for SD-Turbo. |
| `forge.gpu_reserve_mb` | 1024 | GPU memory Forge leaves free. |
| `forge.eight_bits` | true | Keeps the painter in 8 bits instead of 16: about 850 MB less video memory for practically the same pictures. Not used with a `.gguf` model, already compressed. |
| `forge.max_size` | 1024 | Largest side a picture is painted at. |
| `forge.send_size` | 256 | Largest side of the pictures sent to the game. `0` sends them as painted. |
| `ollama.folder` | `../ollama` | Ollama's folder; its models are in `models/`. |
| `ollama.port` | 11435 | Ollama's port. Not the usual 11434, so it doesn't clash with a system-wide Ollama. |
| `ollama.start` | true | `false`: use the Ollama already running on that port, and never start another there. |
| `ollama.app` | the Ollama app in `%LOCALAPPDATA%` | With `ollama.start` false: the app to open when a story is asked for and that Ollama is closed. `""`: never open it. |
| `ollama.model` | `gemma3:4b` | Story model. |
| `ollama.run_on_cpu` | false | Run the stories on the processor and keep the GPU for Forge. The installer sets it from the card's memory. |
| `ollama.keep_alive` | `30m` | How long Ollama keeps the model loaded. |
| `ollama.context_tokens` | 2048 | The most text the story model can hold, question and answer. 4096 takes about 650 MB more. |
| `ollama.max_tokens` | `400` | The longest answer, in tokens (about 3/4 of a word each). A longer one is cut and asked for once more, then given up: the game does without it. `0` for no limit. |
| `ollama.strict_json` | by the model | Whether Ollama forces the answer's JSON. Gemma models then often never stop, so by default they are asked in words and the server checks the answer. |

At startup the server prints its addresses, how many keys it has and the certificate fingerprint.

### Building the installer

```powershell
powershell -ExecutionPolicy Bypass -File Server\Installer\Build-Installer.ps1
```

This makes `Server/Installer/Output/ImmortalClerkServer-Installer.zip`, a few dozen KB. It holds the
installer scripts, the server, `README.txt` and this page, and downloads everything else on the server
computer:

| What | From |
| --- | --- |
| Forge (CUDA 12.1, Torch 2.3.1 package) | github.com/lllyasviel/stable-diffusion-webui-forge |
| 7-Zip extractor, to unpack Forge (if 7-Zip isn't installed) | 7-zip.org |
| Ollama for Windows | github.com/ollama/ollama |
| SD-Turbo | huggingface.co/stabilityai/sd-turbo |
| Gemma 3 4B | Ollama's library, via `ollama pull` |

With `-WithComponents`, the build also copies this project's `forge/` and `ollama/` folders next to the
installer, without Forge's outputs and caches, and downloads the story model into the package if `ollama/` doesn't have it.
The result is an offline package: copy the whole folder to the server computer and run `Install.bat`.

There's no Inno Setup, NSIS or WiX installer, because none of them is installed on the development computer.
The PowerShell installer needs nothing beyond Windows 10 or 11.

### Licences

| Component | Licence |
| --- | --- |
| SD-Turbo | Stability AI Non-Commercial Research Community licence. Selling the game with it needs a Stability AI membership or another model. |
| Gemma 3 | Gemma terms of use. |
| Forge | AGPL-3.0. |
| Ollama | MIT. |

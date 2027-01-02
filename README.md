# ImmortalClerk

You are the immortal clerk. You never rule the civilisations of the world: you speak to them, and your words shape
what they believe, discover and become.

ImmortalClerk is a 2D strategy game made with Unity, for desktop and browser (WebGL). Its pictures and stories are
generated while you play, by AI models running on a server you host yourself.

## How it plays

- **Explore the planet.** Drag it to turn it, and use the mouse wheel to come closer.
- **Speak.** Click a civilisation's name, then build a sentence from a subject, a verb and an object. Each word
  pulls the civilisation towards religion, social life, science or conquest.
- **Watch it change.** Combined words lead to discoveries, which bring new words. Trust decides how much a
  civilisation listens to you.
- **Turn words into laws.** War, hunger, plague, crowded lands, an ally or its sliders can call for a law, and the right word
  makes one. Civilisations with a strong social life vote on it first.
- **Live with the consequences.** Populations grow and shrink. Civilisations wear out their land, move, ally, go to war,
  and dig up the ruins of those that came before them.
- **Watch them travel.** Expeditions cross the planet on foot, by sea or by air. They can swap words or quarrel when they
  meet, and nomads carry words from one civilisation to another.
- **Reach an ending.** There are six ways to win, from space flight to a lasting peace, and three ways to lose.

A short tutorial guides the first game, and can be played again from the start menu. The full rules are in the game, under **How to play** in the start menu. The game saves itself, and a world can be
shared by its seed.

## Getting started

You need **Unity 6000.3.13f1**.

1. Clone the repository and open the folder in Unity.
2. Open `Assets/Scenes/Start.unity` and press Play.

The game runs without a generation server: it uses its built-in pictures, and tells stories from the words alone.

## Generated pictures and stories

The generation server (`Server/`) runs on a Windows computer with an NVIDIA GPU. It drives Forge with SD-Turbo for the
pictures, and Ollama with Gemma 3 4B for the stories.

To run it from the project, put Forge in `forge/` and Ollama in `ollama/` at the root, with their models. Neither is in
the repository. Then, in the Unity Editor, choose **Tools › Generation Server › Start Server**, or run
`Server\start_server.bat`.

To point the game at your server, create `generationServer.json` at the project root, or next to the executable for a
desktop build:

```json
{"url": "http://127.0.0.1:8790", "key": "your-key"}
```

The key must be one of the `"keys"` in `Server/server_config.json`. When that list is empty, the server needs no key: don't
expose it through a tunnel like that, or anyone with the address can use your GPU.

The root file is ignored by git: keep real keys there, not in `Assets/Resources/generationServer.json`, which is built
into the game.

### Install the server on another computer

The installer sets up everything on a Windows 10 or 11 computer: the server, Forge, Ollama, their models, the access keys
and an HTTPS certificate. It needs an NVIDIA GPU with 6 GB of video memory or more, and about 25 GB of free disk space.

1. Build the installer from the project folder:

   ```powershell
   powershell -ExecutionPolicy Bypass -File Server\Installer\Build-Installer.ps1
   ```

   This makes `Server\Installer\Output\ImmortalClerkServer-Installer.zip`.
2. Unzip it on the server computer, double-click **`Install.bat`** and accept the administrator prompt. It first looks for
   the two models on the computer (SD-Turbo and Gemma 3 4B) and copies them if they are there. It downloads the rest,
   up to about 12 GB, and an interrupted download resumes.
3. Let Forge finish its own installation, which takes 10 to 20 minutes after the server starts. Follow it in
   `Server\logs\server.log`.
4. Open `connection.txt` in the install folder. It has the address, the certificate fingerprint and one key per player.
   Send each player only their own key.

For players outside your network, forward TCP port 8790 on your router to the server computer.

Options go after `Install.bat` in a command prompt, for example `Install.bat -Players 4 -PublicHost clerk.example.org`:

| Option | Default | What it does |
| --- | --- | --- |
| `-Players N` | 1 | How many access keys to make. Only used on the first install. |
| `-PublicHost name` | none | The address players use from the internet: a domain name or your public IP. |
| `-Port N` | 8790 | The port players connect to. |
| `-InstallDir path` | `ImmortalClerkServer`, next to `Install.bat`; from the game's project, the project itself | Where everything goes. |
| `-StoriesOn` | Auto | `GPU` or `CPU`: where the story model runs. Auto uses the GPU from 8 GB of video memory, else the processor. Pictures always use the GPU. |
| `-ShareOllama` | off | Take the stories from the Ollama already running on the computer (`gemma3:4b`, downloaded only if missing), to share one loaded model with other projects. `-OwnOllama` goes back. |
| `-SearchMinutes N` | 3 | How long to look for the models on the drives. `0` checks only the usual folders. |
| `-AtStartup` | off | Start with Windows, even when nobody is logged on. By default, you start the server by hand. |

To update, run `Install.bat` from a newer installer: keys, certificate and settings are kept. `Uninstall.bat` removes the
scheduled task and the firewall rule, and `Uninstall.bat -DeleteFiles` also deletes the files.

### Start the server silently at logon

This is for a server run from the project folder. The installer registers its own task, started by hand, which has the same
name and shows a console window, so use only one of the two on a computer.

Run this from the project folder. It starts the server now and at every logon, without a window, and restarts it if it
stops:

```powershell
powershell -ExecutionPolicy Bypass -File Server\Register-Autostart.ps1 -StartNow
```

If Windows refuses, run it again from an administrator PowerShell. Forge takes a minute or two before it can make pictures.

| Task | Command |
| --- | --- |
| Register it without starting it now | `powershell -ExecutionPolicy Bypass -File Server\Register-Autostart.ps1` |
| Start it again | `Start-ScheduledTask -TaskName "ImmortalClerk Generation Server"` |
| Stop it until the next logon | `Stop-ScheduledTask -TaskName "ImmortalClerk Generation Server"` |
| Remove it | `powershell -ExecutionPolicy Bypass -File Server\Register-Autostart.ps1 -Remove` |
| Start silently once, without a task | `forge\system\python\pythonw.exe Server\generation_server.py --silent` |

Stopping or removing the task leaves Forge and Ollama running until you close them or log off. The logs are in
`Server\logs`: `server.log`, `forge.log` and `ollama.log`.

### More about the server

[Docs/GenerationServer.md](Docs/GenerationServer.md) covers the rest: all the installer options, adding and removing
players, internet access, the browser version, security, and the API.

## Project layout

| Path | Contents |
| --- | --- |
| `Assets/Scenes/` | `Start` (menu), `Main` (the game), `Finish` and `Fail` (endings) |
| `Assets/Scripts/` | Game code |
| `Assets/Resources/` | Technology tree, words, events, scene descriptions, shared pictures, fonts |
| `Server/` | Generation server, its settings and its Windows installer |
| `Docs/` | Generation server documentation |

## Licences

This repository has no licence file yet. The AI models and tools have their own licences. In particular, SD-Turbo's
is non-commercial: see [Licences](Docs/GenerationServer.md#licences) before selling the game.

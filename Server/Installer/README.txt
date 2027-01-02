ImmortalClerk generation server - installer
===========================================

The generation server makes the game's pictures (with Forge, SD-Turbo) and stories (with Ollama,
Gemma 3 4B) for every player, over the internet. It runs on one Windows computer with an NVIDIA GPU
(6 GB of video memory or more) and about 25 GB of free disk space.

Install
-------
1. Unzip this folder where the server should stay, on a drive with enough space: it is installed in
   ImmortalClerkServer, next to Install.bat. A short path such as D:\Clerk is best.
2. Double-click Install.bat and accept the administrator prompt.
   It looks for the models on this computer first, and copies them if they are there. It downloads
   Forge, Ollama and what is missing (about 12 GB in all; resumes if interrupted), makes the keys
   and the HTTPS certificate, opens the port in Windows Firewall and starts the server.
   Options (add them after Install.bat in a command prompt):
     -Players 4                    make 4 access keys (one per player or group); default 1
     -PublicHost name.example.org  the address players use from the internet
     -Port 8790                    the port; default 8790
     -InstallDir <folder>          where to install; default ImmortalClerkServer, next to Install.bat
                                   (relative paths start from the folder of Install.bat)
     -AtStartup                    start with Windows even when nobody is logged on
                                   (default: you start it by hand, see Start below)
     -StoriesOn GPU (or CPU)       where the story model runs; default: the GPU from 8 GB of video
                                   memory, else the processor (pictures always use the GPU)
     -ShareOllama                  take the stories from the Ollama already running on this computer
                                   (port 11434): several projects then share one loaded
                                   model. It is downloaded only if that Ollama doesn't have it.
     -OwnOllama                    go back to the server's own Ollama
     -StoryModel llama3.2:3b       another story model from Ollama's library; default gemma3:4b
     -SearchMinutes 3              how long to look for the models on the drives; 0: usual folders only
     -Source <folder>              copy forge and ollama from a folder instead of downloading
3. Open ImmortalClerkServer\connection.txt: it has each player's key and the exact line to start
   the game with, or the generationServer.json file they can save next to ImmortalClerk.exe
   instead. Send each player only their own key. Full documentation: Docs/GenerationServer.md in
   the game's repository (also in this folder as GenerationServer.md).

Reach it from the internet
--------------------------
- On your router, forward TCP port 8790 to this computer, and give the computer a fixed address on
  your network (a DHCP reservation).
- Players use your public address. If it changes, use a free dynamic DNS name and run Install.bat
  again with -PublicHost <name> (keys and certificate are kept).

Security
--------
- Every request needs a key; an address that sends 10 wrong keys is blocked for 15 minutes.
- Traffic is HTTPS. The certificate is self-signed: the game trusts it because it is given the
  certificate's fingerprint (-server-cert), so nobody can impersonate the server.
- Each key may queue 96 pictures and 24 stories and send 240 requests a minute; at most 64
  connections at once. Change "limits" in Server\server_config.json.
- Forge and Ollama listen only on this computer; only the generation server is reachable.
- Keep connection.txt and server_config.json private: anyone with a key can use your GPU.

Manage
------
- Add a player:     powershell -ExecutionPolicy Bypass -File Server\New-PlayerKey.ps1 -PublicHost <name>
                    then restart the server.
- Remove a player:  delete their key from "keys" in Server\server_config.json, restart the server.
- Start:            Task Scheduler > "ImmortalClerk Generation Server" > Run (not started with Windows)
- Restart:          Task Scheduler > "ImmortalClerk Generation Server" > End, then Run
- Logs:             Server\logs\server.log
- Update:           unzip the new installer over this folder and run Install.bat (keys, certificate and
                    settings are kept). From another folder, add -InstallDir <the installed folder>.
                    Stories made with the old Llama 3.2 3B move to Gemma 3 4B.
- Move:             end the task, move this whole folder, then run Install.bat again from its new place.
- Uninstall:        Uninstall.bat (add -DeleteFiles to delete everything; add -InstallDir <folder> if it
                    isn't next to Uninstall.bat).

Licences: SD-Turbo is under the Stability AI Non-Commercial Research Community licence;
Gemma 3 under the Gemma terms of use; Forge (AGPL-3.0) and Ollama (MIT) under theirs.

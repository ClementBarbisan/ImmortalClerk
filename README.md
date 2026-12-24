# ImmortalClerk

You are the immortal clerk. You never rule the civilisations of the world: you speak to them, and your words shape
what they believe, discover and become.

ImmortalClerk is a 2D strategy game made with Unity. Its pictures and stories are generated while you play,
by AI models running on a server you host yourself.

## How it plays

- **Speak.** Click a civilisation on the map, then build a sentence from a subject, a verb and an object. Each word
  pulls the civilisation towards religion, social life, science or conquest.
- **Watch it change.** Combined words lead to discoveries, which bring new words. Trust decides how much a
  civilisation listens to you.
- **Live with the consequences.** Civilisations conquer or convert neighbouring lands, send expeditions, make
  alliances and go to war.
- **Aim for the stars.** The goal is to bring a civilisation to space flight. You lose if they all stop listening to you.

## Getting started

You need **Unity 6000.3.13f1**.

1. Clone the repository and open the folder in Unity.
2. Open `Assets/Scenes/Start.unity` and press Play.

The game runs without a generation server: it uses its built-in pictures, and tells stories from the words alone.

## Generated pictures and stories

The generation server (`Server/`) runs on a Windows computer with an NVIDIA GPU. It drives Forge with SD-Turbo for the
pictures, and Ollama with Llama 3.2 3B for the stories.

To run it from the project, put Forge in `forge/` and Ollama in `ollama/` at the root, with their models. Neither is in
the repository. Then, in the Unity Editor, choose **Tools › Generation Server › Start Server**, or run
`Server\start_server.bat`.

By default, the game looks for the server on its own computer, without a key. To use another server,
create `generationServer.json` at the project root, or next to the executable for a desktop build:

```json
{"url": "https://clerk.example.org:8790", "key": "your-key", "cert": "the certificate's fingerprint"}
```

That file is ignored by git: keep real keys there, not in `Assets/Resources/generationServer.json`, which is built into
the game.

[Docs/GenerationServer.md](Docs/GenerationServer.md) covers the rest: the installer, hosting for other players, security,
and the API.

## Project layout

| Path | Contents |
| --- | --- |
| `Assets/Scenes/` | `Start` (menu), `Main` (the game), `Finish` and `Fail` (endings) |
| `Assets/Scripts/` | Game code |
| `Assets/Resources/` | Technology tree, events, scene descriptions, built-in pictures, fonts |
| `Server/` | Generation server, its settings and its Windows installer |
| `Docs/` | Generation server documentation |

## Licences

This repository has no licence file yet. The AI models and tools have their own licences. In particular, SD-Turbo's
is non-commercial: see [Licences](Docs/GenerationServer.md#licences) before selling the game.

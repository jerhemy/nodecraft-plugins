# Nodecraft plugins

Plugins for [Nodecraft](https://github.com/jerhemy/nodecraft). Each folder is one plugin: a single `.cs` file that Nodecraft builds itself, and a `README.md` that says what it does.

| Plugin | Nodes | Needs |
|---|---|---|
| [file-read](file-read) | Read File | nothing |
| [file-write](file-write) | Write File | nothing |
| [llm](llm) | LLM Chat (OpenAI-compatible endpoints) | nothing |
| [slack](slack) | Slack Message (trigger), Slack Send Message (with files), Slack Post as Me (user token) | nothing |
| [ssh](ssh) | SSH Command | NuGet: SSH.NET |
| [yt-dlp](yt-dlp) | Download Video, Video Info | programs: yt-dlp, ffmpeg, Deno |

## Installing

In Nodecraft, open **Plugins → Browse**, search, and choose *Install*. Nodecraft copies the plugin's `.cs` file into its plugins folder and builds it. A plugin that downloads NuGet packages or programs (its `#:package` and `#:tool` lines) waits until you approve them with *Approve & build*. When the file here changes, Browse offers *Update*.

Nodecraft reads this repository by default. To use other repositories (forks, your own, or a branch), set `Nodecraft:Plugins:Repositories`, e.g. `Nodecraft__Plugins__Repositories__0=you/your-plugins@main`.

You can also copy a `.cs` file into the plugins folder by hand.

## Layout

```
<name>/
  <name>.cs     the plugin; its file name is the plugin's name
  README.md     shown in Browse; its first paragraph is the plugin's summary
```

Browse finds every top-level folder with one `.cs` file (or one named after the folder). Folders starting with `.` are skipped. Give each plugin a `#:property Title=` line, the readable name Nodecraft lists it by (such as `SSH Command`), and keep its `#:property Version=` and `#:property Description=` lines current: Browse shows them. The file name is the plugin's id, so don't rename it once people have installed it.

## Developing

Clone this repository next to Nodecraft's, so the two folders sit side by side:

```
github/
  nodecraft/
  nodecraft-plugins/
```

Open `Nodecraft.Plugins.slnx` in Rider or Visual Studio (or the folder in VS Code). `Nodecraft.Plugins.csproj` compiles every plugin against `nodecraft/src/Nodecraft.Abstractions` and its node source generator, and restores the packages their `#:package` lines ask for, so the editor resolves everything. If Nodecraft is somewhere else, set `NodecraftRoot` (see `Directory.Build.props`).

```powershell
dotnet build    # checks that every plugin compiles
```

The project is only for the IDE: Nodecraft builds each plugin on its own. To try a change, save the file into a Nodecraft plugins folder (or edit it in Nodecraft's own plugin editor); Nodecraft rebuilds it straight away. Nodecraft's own tests load these plugins from this checkout when it's next to Nodecraft's.

See *Plugins* in Nodecraft's README for the directives (`#:package`, `#:tool`, `#:property`), approvals, tools and how plugins are isolated.

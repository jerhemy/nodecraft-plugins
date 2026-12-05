# Read File

Reads files from the server's filesystem as text, JSON, JSON Lines, a list of lines, or base64.

**Node:** Read File (`file.read`, under *Files*). **Needs:** nothing, so it loads without approval.

- **Path** is an input, e.g. `data/leases.json` or `~/exports/report.json`, so it can come from an expression.
- **Format:** *Auto* (JSON for `.json`, JSON Lines for `.jsonl`/`.ndjson`, text otherwise), *Text*, *JSON*, *JSON Lines*, *Lines* or *Base64* (for images and archives).
- **Base folder:** relative paths start here, and reads outside it are refused. When it's empty, relative paths start at the server's files folder (the `Nodecraft__FilesPath` environment variable; `/data/files` in Nodecraft's Docker image) or, without one, its working folder.
- **Max size (MB)** refuses files larger than this, so a wrong path can't load gigabytes into a run.
- **Fail if missing:** when off, a missing file goes to the *Missing* output instead of failing the node.
- **Outputs:** *Data* (the contents), *File* (facts about the file that was read) and *Missing*.

Pair it with **Write File** and the built-in JSON nodes to load a file, trim it and save the result.

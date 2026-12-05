# Write File

Saves the incoming data to a file on the server's filesystem: as text, indented JSON, or raw bytes from base64.

**Node:** Write File (`file.write`, under *Files*). **Needs:** nothing, so it loads without approval.

- **Path** is an input, e.g. `out/report.json` or `{{ 'out/' + $json.id + '.json' }}`.
- **Data:** what to write. Connect it, or use `{{ $json }}` for the whole incoming item.
- **Format:** *Auto* (strings as text, anything else as indented JSON), *Text*, *JSON* or *Base64* (decoded and written as bytes).
- **If the file exists:** *Overwrite*, *Append* (with *Add newline when appending*, so each item gets its own line for JSON Lines and logs) or *Fail*.
- **Create folders** makes missing parent folders.
- **Base folder:** relative paths start here, and writes outside it are refused. When it's empty, relative paths start at the server's files folder (the `Nodecraft__FilesPath` environment variable; `/data/files` in Nodecraft's Docker image) or, without one, its working folder.
- **Result:** what each write did: `{ path, bytes, mode, created, durationMs }`.

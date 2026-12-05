# SSH Command

Runs shell commands on remote machines over SSH, such as a fleet of Raspberry Pis, and returns what they printed.

**Node:** SSH Command (`ssh.command`, under *Network*). **Needs:** the NuGet package SSH.NET, which you approve on the Plugins page before it's downloaded.

It connects to a host, runs a command, and returns `{ host, port, username, command, exitCode, stdout, stderr, data, durationMs }`.

- **Host and Command** are inputs, so they can come from earlier nodes or expressions. Feed it a list of hostnames and it runs once per host, reusing one connection per host within a run.
- **Output format** sets what `data` holds: the text, a list of lines, or parsed JSON, so `{{ $json.data }}` is usable downstream.
- **Fail on non-zero exit:** when it's on, a non-zero exit fails the node and the error shows the first line of stderr. When it's off, the result carries the exit code instead.
- **Host key fingerprint:** when empty, any host key is accepted and its fingerprint is logged, so you can copy it into the field. Once set, a different key is refused. On the machine itself, `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub` prints the same `SHA256:…` value.
- **Login:** an *SSH login* credential, with a private key, a password, or both. Without one, the node tries your account's unencrypted keys in `~/.ssh` (`id_ed25519`, `id_ecdsa`, `id_rsa`), the way the `ssh` command does.

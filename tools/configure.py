"""Render local server templates. Never connects to or deploys a server."""
import argparse
import ipaddress
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def tailnet(value):
    ip = ipaddress.IPv4Address(value)
    if ip not in ipaddress.ip_network("100.64.0.0/10"):
        raise ValueError("Expected a Tailscale IPv4 address")
    return str(ip)


def configure(root, host, replace=False):
    ip = tailnet(host)
    files = {root / ".local/server-ip.txt": (ip + "\n").encode()}
    for filename in ("compose.yaml", "gateway.conf"):
        template = (root / (filename + ".in")).read_text(encoding="utf-8")
        if "__TAILSCALE_IP__" not in template:
            raise ValueError(filename)
        files[root / filename] = template.replace("__TAILSCALE_IP__", ip).encode()
    changed = [p for p, content in files.items() if p.exists() and
               p.read_bytes().replace(b"\r\n", b"\n") != content]
    if changed and not replace:
        raise SystemExit("Review existing files before using --replace: " +
                         ", ".join(p.name for p in changed))
    for path, content in files.items():
        if path.exists() and path not in changed:
            continue
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)
    print("Local configuration ready. No server changes.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("server_ip", help="Tailscale IPv4 of your server")
    parser.add_argument("--replace", action="store_true", help="Overwrite changed local generated files")
    args = parser.parse_args()
    configure(ROOT, args.server_ip, args.replace)

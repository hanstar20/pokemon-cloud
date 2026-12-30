"""Update the gateway only from explicitly selected owner devices on the configured server."""
import ipaddress
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parent
RULES = ROOT / "private" / "allow.conf"
TAILNET = ipaddress.ip_network("100.64.0.0/10")


def candidates(status, server_ip=None):
    if server_ip is None:
        server_ip = (ROOT / ".local/server-ip.txt").read_text().strip()
    owner = status["Self"]
    if not owner.get("UserID") or server_ip not in owner["TailscaleIPs"]:
        raise ValueError("Run this on the configured server")
    return {
        ip: peer["HostName"]
        for peer in status["Peer"].values()
        if peer.get("UserID") == owner["UserID"] and not peer.get("Tags")
        for ip in peer["TailscaleIPs"]
        if ipaddress.ip_address(ip) in TAILNET
    }


def rules(peers, selected):
    if not selected or not set(selected).issubset(peers):
        raise ValueError("Choose at least one exact IP from the owner device list")
    return "".join(f"allow {ip};\n" for ip in sorted(set(selected)))


def main():
    os.chdir(ROOT)
    os.umask(0o077)
    peers = candidates(json.loads(subprocess.check_output(["tailscale", "status", "--json"])))
    if len(sys.argv) == 1:
        for ip, name in peers.items():
            print(ip, name)
        print(RULES.read_text() if RULES.exists() else "No devices selected")
        return
    if sys.argv[1] != "set":
        raise SystemExit("devices.py set PC_IP [PHONE_IP TABLET_IP]")
    content = rules(peers, sys.argv[2:])
    RULES.parent.mkdir(exist_ok=True)
    temp = RULES.with_suffix(".tmp")
    temp.write_text(content)
    temp.replace(RULES)
    if subprocess.check_output(["docker", "compose", "ps", "-q", "gate"]).strip():
        for flag in (["-t"], ["-s", "reload"]):
            subprocess.run(["docker", "compose", "exec", "-T", "gate", "nginx", *flag], check=True)
    print(content)


if __name__ == "__main__":
    main()

import unittest
from devices import candidates, rules


class DevicesTest(unittest.TestCase):
    def setUp(self):
        self.status = {
            "Self": {"UserID": 13, "TailscaleIPs": ["100.64.0.10"]},
            "Peer": {
                "pc": {"UserID": 13, "HostName": "pc", "TailscaleIPs": ["100.64.0.11", "fd00::1"]},
                "shared": {"UserID": 42, "HostName": "friend", "TailscaleIPs": ["100.70.1.1"]},
                "tagged": {"UserID": 13, "Tags": ["tag:server"], "TailscaleIPs": ["100.80.1.1"]},
            },
        }

    def test_owner_ipv4_only(self):
        peers = candidates(self.status, "100.64.0.10")
        self.assertEqual(peers, {"100.64.0.11": "pc"})
        self.assertEqual(rules(peers, ["100.64.0.11"]), "allow 100.64.0.11;\n")

    def test_reject_non_owner_and_wildcard(self):
        for addresses in [[], ["100.70.1.1"], ["100.80.1.1"], ["0.0.0.0/0"], ["100.64.0.11", "all"]]:
            with self.assertRaises(ValueError):
                rules(candidates(self.status, "100.64.0.10"), addresses)

    def test_wrong_server(self):
        self.status["Self"]["TailscaleIPs"] = ["100.64.0.1"]
        with self.assertRaises(ValueError):
            candidates(self.status, "100.64.0.10")

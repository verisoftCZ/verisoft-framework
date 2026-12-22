"""Disposable Docker integration: python deploy/keycloak/test_live_service.py.

Uses unique project volumes and an ephemeral loopback port; always removes them.
Never prints assertions, tokens, or private keys.
"""
import base64
import json
import subprocess
import time
import uuid
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import Request, urlopen

ROOT = Path(__file__).resolve().parents[2]


def docker(*args, data=None):
    result = subprocess.run(["docker", *args], input=data, capture_output=True, cwd=ROOT)
    if result.returncode:
        raise RuntimeError(result.stderr.decode())
    return result.stdout


def b64(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=")


def main():
    project = "infra-service-test-" + uuid.uuid4().hex[:10]
    config = json.loads(docker("compose", "config", "--format", "json"))
    config["services"] = {k: v for k, v in config["services"].items()
                          if k in ("keycloak", "service-key-init", "service-key-register")}
    config["services"]["keycloak"]["ports"] = ["127.0.0.1::8080"]
    config["volumes"] = {k: {} for k in ("service-private-key", "service-public-key")}
    # Resolved Compose output contains explicit project resource names.
    # Remove them so the disposable project cannot share the active network.
    config["networks"] = {"default": {}}
    payload = json.dumps(config).encode()

    def compose(*args):
        return docker("compose", "-p", project, "-f", "-", *args, data=payload)

    try:
        compose("up", "-d", "keycloak", "service-key-init")
        compose("run", "--rm", "service-key-register")
        # A second registration verifies the existing-realm update path.
        compose("run", "--rm", "service-key-register")
        address = compose("port", "keycloak", "8080").decode().strip()
        now = int(time.time())
        header = b64(json.dumps({"alg": "RS256", "kid": "demo-import-key"}).encode())
        claims = b64(json.dumps({"iss": "demo-import-service", "sub": "demo-import-service",
                                "aud": "http://localhost:8080/realms/verisoft",
                                "iat": now, "exp": now + 60, "jti": uuid.uuid4().hex}).encode())
        unsigned = header + b"." + claims
        signature = docker("run", "--rm", "-i", "-v", project + "_service-private-key:/keys:ro",
                           "alpine:3.20", "sh", "-ec",
                           "apk add --no-cache openssl >/dev/null 2>&1; openssl dgst -sha256 -sign /keys/private.pem",
                           data=unsigned)
        assertion = (unsigned + b"." + b64(signature)).decode()
        form = urlencode({"grant_type": "client_credentials", "client_id": "demo-import-service",
                          "client_assertion_type": "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
                          "client_assertion": assertion}).encode()
        with urlopen(Request("http://" + address + "/realms/verisoft/protocol/openid-connect/token",
                             data=form), timeout=30) as response:
            token = json.load(response)["access_token"]
        part = token.split(".")[1]
        result = json.loads(base64.urlsafe_b64decode(part + "=" * (-len(part) % 4)))
        assert result["actor_type"] == "service"
        assert result["azp"] == "demo-import-service"
        assert "demo-api" in ([result["aud"]] if isinstance(result["aud"], str) else result["aud"])
        assert set(result["permission"]) == {"ReadClient", "UpdateClient"}
        assert result["iss"] == "http://localhost:8080/realms/verisoft"
        print("PASS: private_key_jwt issuance, issuer/audience/actor/azp/exact permissions; repeat registration")
    finally:
        compose("down", "--volumes", "--remove-orphans")


if __name__ == "__main__":
    main()

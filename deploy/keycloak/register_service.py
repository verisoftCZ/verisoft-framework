"""Idempotently register the service client and update demo URLs, including on existing realms."""
import json
import os
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import Request, urlopen

BASE = os.environ.get("KEYCLOAK_URL", "http://keycloak:8080")


def request(path, data=None, method=None, token=None, form=False):
    headers = {}
    if token:
        headers["Authorization"] = "Bearer " + token
    if data is not None:
        headers["Content-Type"] = "application/x-www-form-urlencoded" if form else "application/json"
        data = (urlencode(data) if form else json.dumps(data)).encode()
    with urlopen(Request(BASE + path, data=data, headers=headers, method=method), timeout=30) as response:
        body = response.read()
        return json.loads(body) if body else None


def main():
    token = request("/realms/master/protocol/openid-connect/token", {
        "grant_type": "password", "client_id": "admin-cli",
        "username": os.environ["KEYCLOAK_ADMIN"],
        "password": os.environ["KEYCLOAK_ADMIN_PASSWORD"],
    }, form=True)["access_token"]
    realm = json.loads(Path(__file__).with_name("verisoft-realm.json").read_text())
    client = next(c for c in realm["clients"] if c["clientId"] == "demo-import-service")
    public = Path("/public/public.pem").read_text()
    client["attributes"]["jwt.credential.kid"] = "demo-import-key"
    client["attributes"]["jwt.credential.public.key"] = "".join(public.splitlines()[1:-1])
    path = "/admin/realms/verisoft/clients"
    # Realm import skips existing realms. Preserve local settings and add missing URLs.
    frontend = next(c for c in realm["clients"] if c["clientId"] == "demo-frontend")
    current, = request(path + "?clientId=demo-frontend", token=token)
    updates = {}
    for field in ("webOrigins", "redirectUris"):
        values = current.get(field, [])
        if not set(frontend[field]).issubset(values):
            updates[field] = sorted(set(values).union(frontend[field]))
    logout = "post.logout.redirect.uris"
    attrs = current.get("attributes", {})
    urls = set(attrs.get(logout, "").split("##")) - {""}
    required = set(frontend["attributes"][logout].split("##"))
    if not required.issubset(urls):
        updates["attributes"] = {**attrs, logout: "##".join(sorted(urls | required))}
    if updates:
        request(path + "/" + current["id"], updates, "PUT", token)

    existing = request(path + "?clientId=demo-import-service", token=token)
    if existing:
        request(path + "/" + existing[0]["id"], client, "PUT", token)
    else:
        request(path, client, "POST", token)
    print("Service public key registered")


if __name__ == "__main__":
    main()

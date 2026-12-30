"""Offline contract checks. Run with python deploy/keycloak/test_realm_contract.py."""

import json
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
DEMO = ROOT / "src/Verisoft.DemoApi"
HOST = DEMO / "Verisoft.DemoApi.Host"
AUTH = ROOT / "src/Verisoft.Core/Verisoft.Core.Authentication.Permissions"
REALM = json.loads(Path(__file__).with_name("verisoft-realm.json").read_bytes())
CLIENTS = {c["clientId"]: c for c in REALM["clients"]}
FRONTEND = CLIENTS["demo-frontend"]
USERS = {u["username"]: u for u in REALM["users"]}


class RealmContract(unittest.TestCase):
    def test_service_client(self):
        client = CLIENTS["demo-import-service"]
        self.assertEqual(client["clientAuthenticatorType"], "client-jwt")
        self.assertEqual(client["attributes"]["token.endpoint.auth.signing.alg"], "RS256")
        self.assertTrue(client["serviceAccountsEnabled"])
        for flag in ("publicClient", "standardFlowEnabled", "implicitFlowEnabled",
                     "directAccessGrantsEnabled", "fullScopeAllowed"):
            self.assertFalse(client[flag])
        self.assertNotIn("secret", client)
        claims = {m["config"].get("claim.name"): m["config"]
                  for m in client["protocolMappers"]}
        self.assertEqual(claims["actor_type"]["claim.value"], "service")
        self.assertCountEqual(json.loads(claims["permission"]["claim.value"]),
                              ["ReadClient", "UpdateClient"])
        audience, = [m for m in client["protocolMappers"]
                     if m["protocolMapper"] == "oidc-audience-mapper"]
        self.assertEqual(audience["config"]["included.custom.audience"], "demo-api")

    def test_seed(self):
        seed = (HOST / "InstallExtensions/SeedDataExtensions.cs").read_text("utf-8")
        loop = re.search(
            r'foreach\s*\(var username in new\[\]\s*{([^}]+)}\)\s*{\s*'
            r'var email\s*=\s*\$"{username}([^"]+)"', seed
        )
        self.assertIsNotNone(loop)
        self.assertCountEqual(re.findall(r'"([^"]+)"', loop[1]), USERS.keys())
        roles = {"admin": ["Admin", "Demo_Edit", "Demo_Delete"],
                 "editor": ["Demo_Edit"], "reader": []}
        self.assertCountEqual([r["name"] for r in REALM["roles"]["realm"]], roles["admin"])
        for name, expected in roles.items():
            user = USERS[name]
            self.assertEqual(user["email"], name + loop[2])
            self.assertTrue(user["enabled"] and user["emailVerified"])
            self.assertCountEqual(user["realmRoles"], expected)

    def test_permissions(self):
        controller = (HOST / "Controllers/V1/ClientController.cs").read_text("utf-8")
        policies = set(re.findall(r"HasPermission\(DemoApiPermissions\.(\w+)\)", controller))
        enum = (DEMO / "Verisoft.DemoApi.Common/Enums/DemoApiPermissions.cs").read_text("utf-8")
        self.assertEqual(policies, {"ReadClient", "UpdateClient", "DeleteClient"})
        self.assertTrue(policies <= set(re.findall(r"(\w+)\s*=", enum)))
        self.assertIn("permission.ToString()", (AUTH / "HasPermissionAttribute.cs").read_text("utf-8"))
        claims = (AUTH / "VerisoftClaims.cs").read_text("utf-8")
        claim = re.search(r'const string Permission\s*=\s*"([^"]+)"', claims)[1]
        mapper, = [m for m in FRONTEND["protocolMappers"] if m["config"].get("claim.name") == claim]
        self.assertEqual(mapper["protocolMapper"], "oidc-usermodel-client-role-mapper")
        config = mapper["config"]
        self.assertEqual(config["access.token.claim"], "true")
        self.assertEqual(config["multivalued"], "true")
        self.assertFalse(config.get("usermodel.clientRoleMapping.rolePrefix"))
        api = config["usermodel.clientRoleMapping.clientId"]
        self.assertEqual(api, "demo-api")
        self.assertTrue(CLIENTS[api]["bearerOnly"] and FRONTEND["fullScopeAllowed"])
        self.assertCountEqual([r["name"] for r in REALM["roles"]["client"][api]], policies)
        for name, expected in {"admin": policies, "editor": {"ReadClient", "UpdateClient"},
                               "reader": {"ReadClient"}}.items():
            self.assertCountEqual(USERS[name]["clientRoles"][api], expected)

    def test_frontend_client(self):
        self.assertTrue(FRONTEND["publicClient"] and FRONTEND["standardFlowEnabled"])
        self.assertNotIn("secret", FRONTEND)
        self.assertEqual(FRONTEND["attributes"]["pkce.code.challenge.method"], "S256")
        for origin in ("http://localhost:4200", "http://127.0.0.1:4200"):
            self.assertIn(origin, FRONTEND["webOrigins"])
            self.assertIn(origin + "/*", FRONTEND["redirectUris"])
        for origin in ("http://localhost", "http://127.0.0.1"):
            self.assertIn(origin, FRONTEND["webOrigins"])
            self.assertIn(origin + "/demo/*", FRONTEND["redirectUris"])
            self.assertNotIn(origin + "/*", FRONTEND["redirectUris"])
            self.assertIn(origin + "/demo/*", FRONTEND["attributes"]["post.logout.redirect.uris"].split("##"))
        audience, = [m for m in FRONTEND["protocolMappers"]
                     if m["protocolMapper"] == "oidc-audience-mapper"]
        self.assertEqual(audience["config"]["included.custom.audience"], "demo-api")
        self.assertEqual(audience["config"]["access.token.claim"], "true")


if __name__ == "__main__":
    unittest.main()

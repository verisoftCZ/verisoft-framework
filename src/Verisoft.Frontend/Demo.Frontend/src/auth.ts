import type Keycloak from 'keycloak-js';

export function isApi(url: string): boolean {
  return (
    url.startsWith('/api/') &&
    new URL(url, 'http://localhost').pathname.startsWith('/api/')
  );
}

export async function freshToken(
  session: Pick<Keycloak, 'authenticated' | 'token' | 'updateToken'>,
) {
  if (!session.authenticated) throw Error('Chybí přihlášení.');
  await session.updateToken(30);
  if (!session.token) throw Error('Chybí přístupový token.');
  return session.token;
}

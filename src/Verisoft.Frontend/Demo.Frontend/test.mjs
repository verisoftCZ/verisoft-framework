import test from 'node:test';
import assert from 'node:assert/strict';
import { freshToken, isApi } from './src/auth.ts';
test('only local API requests receive credentials', () => {
  assert.equal(isApi('/api/v1/Client'), true);
  for (const path of [
    '/assets/logo.svg',
    'https://example.test/api/',
    '//example.test/api/',
    '/api/../outside',
  ])
    assert.equal(isApi(path), false);
});
test('refresh precedes token access', async () => {
  const session = {
    authenticated: true,
    token: 'old',
    async updateToken(seconds) {
      assert.equal(seconds, 30);
      this.token = 'new';
    },
  };
  assert.equal(await freshToken(session), 'new');
});
test('missing session, rejected refresh or absent token cannot authorize requests', async () => {
  await assert.rejects(freshToken({ authenticated: false }), /přihlášení/);
  await assert.rejects(
    freshToken({
      authenticated: true,
      token: 'old',
      async updateToken() {
        throw Error('expired');
      },
    }),
    /expired/,
  );
  await assert.rejects(
    freshToken({ authenticated: true, async updateToken() {} }),
    /token/,
  );
});
import { pages, allowed, requestFor } from './src/actions.ts';

test('controller coverage and API paths', () => {
  assert.deepEqual(
    pages.map((p) => p.route),
    [
      'Client',
      'User',
      'Document',
      'File',
      'CodebookParent',
      'component-configurations',
      'Pdf',
      'MassTransit',
      'ExceptionTest',
    ],
  );
  for (const page of pages)
    for (const v of page.versions) {
      const actions = page.actions(v);
      assert.ok(actions.length);
      for (const action of actions) {
        const data = new FormData();
        for (const [name, , type, value] of action.fields ?? [])
          data.append(name, value ?? (type === 'number' ? '1' : 'a'));
        const { url } = requestFor(page, v, action, data);
        assert.ok(url.startsWith('/api/v' + v + '/' + page.route));
        assert.ok(!url.includes('{'));
      }
    }
});
test('realm role permissions', () => {
  const users = pages[1].actions(2);
  assert.equal(allowed(users[0], []), false);
  assert.equal(allowed(users[0], ['Demo_Edit']), true);
  assert.equal(allowed(users.at(-1), ['Demo_Edit']), false);
  assert.equal(allowed(users.at(-1), ['Demo_Delete']), true);
  assert.ok(users.every((a) => allowed(a, ['Admin'])));
  assert.equal(allowed(pages[5].actions(2).at(-1), ['Demo_Edit']), false);
});
test('versioned bulk and query requests', () => {
  const client = pages[0];
  const data = new FormData();
  data.set('payload', '[3,4]');
  assert.deepEqual(requestFor(client, 2, client.actions(2).at(-1), data), {
    url: '/api/v2/Client/DeleteBulk',
    method: 'POST',
    body: [3, 4],
  });
  data.set('pdfData', 'A & B');
  assert.equal(
    requestFor(pages[6], 1, pages[6].actions(1)[0], data).url,
    '/api/v1/Pdf?pdfData=A+%26+B',
  );
});
test('multipart document update keeps ID in path', () => {
  const data = new FormData();
  data.set('id', '9');
  data.set('document', new File(['test'], 'test.txt'));
  const { url, method, body } = requestFor(
    pages[2],
    1,
    pages[2].actions(1)[4],
    data,
  );
  assert.equal(method, 'PUT');
  assert.equal(url, '/api/v1/Document/9');
  assert.equal(body.has('id'), false);
  assert.equal(body.get('document').name, 'test.txt');
});
test('file names stay within the file endpoint', () => {
  const data = new FormData();
  data.set('fileName', '..');
  assert.throws(() => requestFor(pages[3], 2, pages[3].actions(2)[2], data));
});

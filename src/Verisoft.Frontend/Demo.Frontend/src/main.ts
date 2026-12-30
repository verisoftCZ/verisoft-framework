import { Component, inject, signal } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import {
  ActivatedRoute,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
  provideRouter,
} from '@angular/router';
import {
  HttpClient,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { firstValueFrom, from, switchMap } from 'rxjs';
import Keycloak from 'keycloak-js';
import { freshToken, isApi } from './auth';
import { providePrimeNG } from 'primeng/config';
import { ButtonComponent, VerisoftTheme } from '@verisoft/ui-primeng';
import {
  Action,
  allowed,
  clientEdit,
  pages,
  requestFor,
  Version,
} from './actions';

const session = new Keycloak({
  url: 'http://localhost:8080',
  realm: 'verisoft',
  clientId: 'demo-frontend',
});
const home = document.baseURI;
const loginError = signal('');
async function token() {
  try {
    return await freshToken(session);
  } catch {
    session.clearToken();
    location.replace(home);
    throw Error('Relace vypršela.');
  }
}

@Component({
  selector: 'demo-root',
  imports: [RouterOutlet],
  template: '<router-outlet />',
})
class Root {}

@Component({
  imports: [ButtonComponent],
  template: ` <main class="welcome">
    <section>
      <img src="v-logo.svg" alt="" width="62" />
      <h1>Verisoft Demo</h1>
      <p>Pro přístup k ukázkám API se přihlaste pomocí účtu Keycloak.</p>
      @if (error()) {
        <p role="alert">{{ error() }}</p>
      }
      <v-button
        label="Přihlásit se"
        icon="pi pi-arrow-right"
        (click)="login()"
      />
    </section>
  </main>`,
})
class Login {
  error = loginError;
  async login() {
    try {
      await session.login({ redirectUri: home + 'Client' });
    } catch {
      loginError.set(
        'Přihlášení se nezdařilo. Obnovte stránku a zkuste to znovu.',
      );
    }
  }
}

@Component({
  imports: [RouterLink, RouterLinkActive, ButtonComponent],
  templateUrl: './screen.html',
})
class Screen {
  private http = inject(HttpClient);
  private route = inject(ActivatedRoute);
  pages = pages;
  page = pages[0];
  version: Version = 2;
  actions: Action[] = [];
  action!: Action;
  roles = session.realmAccess?.roles ?? [];
  username = session.tokenParsed?.['preferred_username'];
  busy = signal(false);
  error = signal('');
  result = signal('');
  rows = signal<Record<string, unknown>[]>([]);
  columns: string[] = [];
  status = signal('');
  allowed = allowed;
  sequence = 0;
  constructor() {
    this.route.params.subscribe((params) => {
      this.page = pages.find((p) => p.route === params['page']) ?? pages[0];
      this.selectVersion(this.page.versions[0]);
    });
  }
  selectVersion(version: Version) {
    this.version = version;
    this.actions = this.page.actions(version);
    this.select(
      this.actions.find((a) => allowed(a, this.roles)) ?? this.actions[0],
    );
  }
  select(action: Action) {
    this.sequence++;
    this.busy.set(false);
    this.action = action;
    this.reset();
  }
  reset() {
    this.error.set('');
    this.rows.set([]);
    this.result.set('');
    this.status.set('');
  }
  logout() {
    void session.logout({ redirectUri: home });
  }
  display(value: unknown) {
    return typeof value === 'object'
      ? JSON.stringify(value)
      : String(value ?? '');
  }
  show(text: string) {
    if (!text) return;
    let parsed;
    try {
      parsed = JSON.parse(text);
    } catch {
      this.result.set(text);
      return;
    }
    const items = Array.isArray(parsed) ? parsed : parsed?.data;
    if (Array.isArray(items)) {
      if (!items.length) {
        this.result.set('Žádné záznamy.');
        return;
      }
      const rows = items.map((item) =>
        item && typeof item === 'object' ? item : { Hodnota: item },
      );
      this.columns = Object.keys(rows[0]);
      this.rows.set(rows);
    } else this.result.set(JSON.stringify(parsed, null, 2));
  }
  async submit(form: HTMLFormElement) {
    if (
      this.busy() ||
      !allowed(this.action, this.roles) ||
      !form.reportValidity()
    )
      return;
    if (
      (this.action.method === 'DELETE' || this.action.destructive) &&
      !confirm('Opravdu chcete smazat vybraná data?')
    )
      return;
    const seq = ++this.sequence;
    this.reset();
    this.busy.set(true);
    try {
      const data = new FormData(form);
      const {
        method,
        url,
        body: input,
      } = requestFor(this.page, this.version, this.action, data);
      let body = input;
      if (this.page.route === 'Client' && method === 'PUT') {
        const current = await firstValueFrom(
          this.http.get<Record<string, unknown>>(url, { timeout: 60000 }),
        );
        if (seq !== this.sequence) return;
        body = clientEdit(current, input as object);
      }
      const response = await firstValueFrom(
        this.http.request(method, url, {
          body,
          responseType: 'blob',
          observe: 'response',
          timeout: 60000,
        }),
      );
      if (seq !== this.sequence) return;
      const blob = response.body;
      if (this.action.download && blob) {
        const link = document.createElement('a');
        link.href = URL.createObjectURL(blob);
        const filename = response.headers
          .get('content-disposition')
          ?.match(/filename="?([^";]+)/i)?.[1];
        link.download =
          filename || String(data.get('fileName') || this.action.download);
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 30000);
      } else if (blob) {
        const text = await blob.text();
        if (seq !== this.sequence) return;
        this.show(text);
      }
      this.status.set('Hotovo · HTTP ' + response.status);
    } catch (e) {
      if (e instanceof HttpErrorResponse) {
        const detail = e.error instanceof Blob ? await e.error.text() : '';
        if (seq !== this.sequence) return;
        const message =
          e.status === 403
            ? 'Nemáte oprávnění k této akci.'
            : e.status === 401
              ? 'Přihlaste se znovu.'
              : detail || 'API není dostupné.';
        this.error.set((e.status ? 'HTTP ' + e.status + ' · ' : '') + message);
      } else if (seq === this.sequence)
        this.error.set(
          e instanceof SyntaxError ? 'Neplatný formát JSON.' : String(e),
        );
    } finally {
      if (seq === this.sequence) this.busy.set(false);
    }
  }
}

async function start() {
  try {
    await session.init({
      flow: 'standard',
      pkceMethod: 'S256',
      checkLoginIframe: false,
      onLoad: location.pathname === new URL(home).pathname ? undefined : 'check-sso',
    });
  } catch {
    loginError.set('Ověření pomocí Keycloak se nezdařilo.');
  }
  await bootstrapApplication(Root, {
    providers: [
      providePrimeNG({
        theme: { preset: VerisoftTheme, options: { darkModeSelector: false } },
      }),
      provideHttpClient(
        withInterceptors([
          (req, next) =>
            isApi(req.url)
              ? from(token()).pipe(
                  switchMap((value) =>
                    next(
                      req.clone({
                        setHeaders: { Authorization: 'Bearer ' + value },
                      }),
                    ),
                  ),
                )
              : next(req),
        ]),
      ),
      provideRouter([
        {
          path: '',
          pathMatch: 'full',
          component: Login,
          canActivate: [
            () => !session.authenticated || inject(Router).parseUrl('/Client'),
          ],
        },
        {
          path: ':page',
          component: Screen,
          canActivate: [
            () => !!session.authenticated || inject(Router).parseUrl('/'),
          ],
        },
        { path: '**', redirectTo: '' },
      ]),
    ],
  });
}
void start();

export type Version = 1 | 2;
export type Field = [
  name: string,
  label: string,
  type?: string,
  value?: string,
  optional?: boolean,
];
export interface Action {
  label: string;
  method?: 'POST' | 'PUT' | 'DELETE';
  path?: string;
  fields?: Field[];
  download?: string;
  role?: 'Demo_Edit' | 'Demo_Delete' | 'Admin';
  query?: boolean;
  destructive?: boolean;
}
export interface Page {
  title: string;
  icon: string;
  route: string;
  versions: Version[];
  actions: (version: Version) => Action[];
}
const id: Field = ['id', 'ID', 'number'];
const list: Action = {
  label: 'Seznam',
  query: true,
  fields: [
    ['offset', 'Od záznamu', 'number', '0'],
    ['limit', 'Počet', 'number', '25'],
  ],
};
const detail: Action = { label: 'Detail', path: '/{id}', fields: [id] };
const remove: Action = { ...detail, label: 'Smazat', method: 'DELETE' };
const create: Action = { label: 'Přidat', method: 'POST' };
const update: Action = { ...detail, label: 'Upravit', method: 'PUT' };
const client: Field[] = [
  ['name', 'Název'],
  ['tradeId', 'IČO'],
  ['representative', 'Zástupce'],
  ['taxDomicile', 'Daňový domicil (ISO)', 'number', '203'],
  ['vatId', 'DIČ', 'optional'],
  ['numberOfEmployees', 'Počet zaměstnanců', 'number', '0'],
];
const person: Field[] = [
  ['firstName', 'Jméno'],
  ['surname', 'Příjmení'],
];
const documentFields: Field[] = [
  ['description', 'Popis'],
  ['document', 'Dokument', 'file'],
];
const json = (value: unknown): Field => [
  'payload',
  'Data (JSON)',
  'json',
  JSON.stringify(value, null, 2),
];
const exportList: Action = {
  label: 'Export',
  method: 'POST',
  path: '/export',
  fields: [json({ columnsToExport: [{ name: 'Name', header: 'Název' }] })],
  download: 'export.xlsx',
};
const config: Field[] = [
  ['componentId', 'Komponenta', 'text', 'clients'],
  ['configurationType', 'Typ', 'text', 'table'],
];
const configPath = '/{componentId}/{configurationType}';
const settings = (level: 'user' | 'admin'): Action[] => {
  const role = level === 'admin' ? 'Admin' : undefined;
  const path = configPath + '/' + level;
  const suffix = role ? ' výchozí' : ' vlastní';
  return [
    {
      role,
      label: 'Uložit' + suffix,
      method: 'PUT',
      path,
      fields: [...config, json({ data: { pageSize: 25 }, schemaVersion: 1 })],
    },
    { role, label: 'Smazat' + suffix, method: 'DELETE', path, fields: config },
  ];
};
export const pages: Page[] = [
  {
    title: 'Klienti',
    route: 'Client',
    icon: 'building',
    versions: [2, 1],
    actions: (v) => [
      {
        ...list,
        fields: [
          ['filter.searchField', 'Název nebo IČO', 'optional'],
          ...list.fields!,
        ],
      },
      detail,
      { ...create, fields: client },
      {
        ...update,
        fields: [
          id,
          ...client.map<Field>(([name, label, type]) => [
            name,
            label,
            type,
            undefined,
            true,
          ]),
        ],
      },
      remove,
      ...(v === 1
        ? [
            {
              ...list,
              label: 'Historie',
              path: '/history',
              fields: [
                [
                  'filter.historyQueryType',
                  'Typ (AsOf, Between, ContainedIn)',
                  'text',
                  'AsOf',
                ],
                [
                  'filter.periodStart',
                  'Od (UTC)',
                  'text',
                  new Date().toISOString(),
                ],
                ['filter.periodEnd', 'Do (UTC)', 'optional'],
                ...list.fields!,
              ] satisfies Field[],
            },
            {
              label: 'Export',
              path: '/export?columnsToExport[0].name=Name&columnsToExport[0].header=Name',
              download: 'klienti.xlsx',
            },
          ]
        : [
            { ...list, label: 'Projekce', path: '/GetProjectedExample' },
            {
              ...detail,
              label: 'Detail projekce',
              path: '/GetOneProjectedExample',
              query: true,
            },
            exportList,
            {
              ...create,
              label: 'Hromadně přidat',
              path: '/AddBulk',
              fields: [
                json([
                  {
                    name: '',
                    tradeId: '',
                    representative: '',
                    taxDomicile: 203,
                  },
                ]),
              ],
            },
            {
              ...create,
              label: 'Hromadně smazat',
              path: '/DeleteBulk',
              fields: [json([])],
              destructive: true,
            },
          ]),
    ],
  },
  {
    title: 'Uživatelé',
    route: 'User',
    icon: 'users',
    versions: [2, 1],
    actions: () => [
      {
        ...list,
        path: '/list',
        role: 'Demo_Edit',
      },
      { ...detail, role: 'Demo_Edit' },
      {
        ...create,
        role: 'Demo_Edit',
        fields: [
          ...person,
          ['email', 'E-mail', 'email'],
          ['password', 'Heslo', 'password'],
        ],
      },
      { ...update, role: 'Demo_Edit', fields: [id, ...person] },
      { ...remove, role: 'Demo_Delete' },
    ],
  },
  {
    title: 'Dokumenty',
    route: 'Document',
    icon: 'file',
    versions: [2, 1],
    actions: () => [
      { ...list, role: 'Demo_Edit' },
      { ...detail, role: 'Demo_Edit' },
      {
        ...detail,
        label: 'Stáhnout',
        path: '/{id}/download',
        download: 'dokument',
        role: 'Demo_Edit',
      },
      {
        ...create,
        role: 'Demo_Edit',
        fields: [
          ['clientId', 'ID klienta', 'number'],
          ['contractId', 'ID smlouvy', 'number'],
          ...documentFields,
        ],
      },
      { ...update, fields: [id, ...documentFields], role: 'Demo_Edit' },
      { ...remove, role: 'Demo_Delete' },
    ],
  },
  {
    title: 'Soubory',
    route: 'File',
    icon: 'folder',
    versions: [2],
    actions: () => [
      { label: 'Seznam' },
      { ...create, label: 'Nahrát', fields: [['file', 'Soubor', 'file']] },
      {
        label: 'Stáhnout',
        path: '/{fileName}',
        fields: [['fileName', 'Název souboru']],
        download: 'soubor',
      },
      {
        ...remove,
        path: '/{fileName}',
        fields: [['fileName', 'Název souboru']],
      },
    ],
  },
  {
    title: 'Číselníky',
    route: 'CodebookParent',
    icon: 'book',
    versions: [2],
    actions: () => [
      list,
      detail,
      {
        ...create,
        fields: [
          json({
            code: '',
            name: '',
            accessibility: 'Public',
            clientId: null,
          }),
        ],
      },
      {
        label: 'Existence pro klienta',
        path: '/exists-for-client/{clientId}',
        fields: [['clientId', 'ID klienta', 'number']],
      },
      exportList,
    ],
  },
  {
    title: 'Konfigurace',
    route: 'component-configurations',
    icon: 'sliders-h',
    versions: [2],
    actions: () => [
      { label: 'Načíst', path: configPath, fields: config },
      {
        ...create,
        label: 'Hromadný dotaz',
        path: '/query',
        fields: [
          json({
            configurations: [
              { componentId: 'clients', configurationType: 'table' },
            ],
          }),
        ],
      },
      ...settings('user'),
      ...settings('admin'),
    ],
  },
  {
    title: 'Generování PDF',
    route: 'Pdf',
    icon: 'file-pdf',
    versions: [1],
    actions: () => [
      {
        label: 'Vytvořit PDF',
        query: true,
        fields: [['pdfData', 'Nadpis']],
        download: 'demo.pdf',
      },
    ],
  },
  {
    title: 'MassTransit',
    route: 'MassTransit',
    icon: 'send',
    versions: [1],
    actions: () => [
      { ...create, label: 'Odeslat zprávu', path: '/publish/Consumer' },
      { ...create, label: 'Spustit ságu', path: '/publish/Saga/Start' },
      {
        ...create,
        label: 'Dokončit ságu',
        path: '/publish/Saga/Complete',
        query: true,
        fields: [['documentId', 'ID dokumentu (GUID)']],
      },
    ],
  },
  {
    title: 'Test výjimek',
    route: 'ExceptionTest',
    icon: 'exclamation-triangle',
    versions: [2],
    actions: () => [
      { label: 'Výjimka aplikace', path: '/demo' },
      { label: 'Neošetřená výjimka', path: '/exception' },
    ],
  },
];

export function allowed(action: Action, roles: string[]) {
  return !action.role || roles.includes('Admin') || roles.includes(action.role);
}

export function clientEdit(current: Record<string, unknown>, changes: object) {
  if (!current?.['id']) throw Error('Detail klienta není dostupný.');
  const fields = [
    ...client.map(([name]) => name),
    'tradeRegisterEntry',
    'description',
    'contactNote',
    'accountingSystemClientId',
    'websiteUrl',
    'recruitmentUrl',
    'companyActivity',
    'parentClientId',
  ];
  return {
    ...Object.fromEntries(fields.map((key) => [key, current[key]])),
    ...changes,
  };
}

export function requestFor(
  page: Page,
  version: Version,
  action: Action,
  data: FormData,
) {
  let path = action.path ?? '';
  const params = new URLSearchParams();
  const fields: Record<string, unknown> = {};
  const multipart = new FormData();
  let upload = false;
  for (const [name, , type] of action.fields ?? []) {
    const value = data.get(name);
    if (value === null || value === '') continue;
    if (path.includes('{' + name + '}')) {
      if (/[/\\]|^\.{1,2}$/.test(String(value))) throw Error('Neplatná cesta.');
      path = path.replace('{' + name + '}', encodeURIComponent(String(value)));
    } else if (action.query) params.set(name, String(value));
    else {
      multipart.append(name, value);
      if (type === 'file') upload = true;
      fields[name] =
        type === 'number'
          ? Number(value)
          : type === 'json'
            ? JSON.parse(String(value))
            : value;
    }
  }
  const url =
    '/api/v' +
    version +
    '/' +
    page.route +
    path +
    (params.size ? '?' + params : '');
  const body = upload
    ? multipart
    : (fields['payload'] ?? (Object.keys(fields).length ? fields : undefined));
  return { url, method: action.method ?? 'GET', body };
}

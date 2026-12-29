import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { beforeEach, expect, test, vi } from 'vitest';
import { api, readSession, saveSession, type Dashboard } from './api';
import { App } from './App';

const dashboard: Dashboard = {
  students: 2, teachers: 1, parents: 0, admins: 1, classes: 1, subjects: 1, lessons: 0, deletionRequests: 1, blockedStudents: 0,
  studentsWithoutClass: [{ id: 's2', username: 'ilyas.k', fullName: 'Ilyas Kadiri' }],
  parentsWithoutChildren: [],
  groupsWithoutTeacher: [{ allocationId: 'g1', classId: 'c1', className: 'Class A', subjectId: 'j1', subjectName: 'Arabic' }],
};
/** Invented people. */
const decision = { id: null, studentId: null, childName: null, parentId: 'p1', parentName: 'Karim Bensalem', status: 'Waiting', decidedAt: null };
const agreed = { ...decision, id: 'g1', childName: 'Hana Belkacem', status: 'Agreed', decidedAt: '2026-12-28T10:00:00Z' };
const nadia = { ...decision, parentId: 'p2', parentName: 'Nadia Haddad' };
const person = { id: 's1', username: 'amine.h', fullName: 'Amine Haddad', role: 'Student', classes: ['Class A'], subjects: [], childrenCount: 0 };

type Answer = { status?: number; body?: unknown };
let answers: Record<string, Answer | ((body: unknown) => Answer)>;
let sent: { request: string; body: unknown }[];

beforeEach(() => {
  sent = [];
  answers = {
    'GET /dashboard': { body: dashboard },
    'GET /lessons': { body: [] },
    'GET /classes': { body: [{ id: 'c1', name: 'Class A' }] },
    'GET /agreements': { body: [agreed, nadia] },
    'GET /users': { body: { items: [person], page: 1, pageSize: 8, totalCount: 1 } },
    'GET /users/deletion-requests': { body: [{ ...person, userId: 's1', requestedAt: '2026-12-26T10:00:00Z' }] },
  };
  vi.stubGlobal('fetch', async (url: string, options: RequestInit) => {
    const request = `${options.method} ${url.replace('/api', '').split('?')[0]}`;
    const body = options.body ? JSON.parse(options.body as string) : undefined;
    sent.push({ request, body });
    const answer = answers[request];
    const { status = 200, body: result } = typeof answer === 'function' ? answer(body) : (answer ?? { status: 404, body: {} });
    return new Response(result === undefined ? null : JSON.stringify(result), { status });
  });
});

const logIn = () => saveSession({ token: 'token', username: 'admin', fullName: 'Admin', role: 'Admin' });
const open = (path: string) =>
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <MemoryRouter initialEntries={[path]}><App /></MemoryRouter>
    </QueryClientProvider>,
  );
const requests = (request: string) => sent.filter((item) => item.request === request);

test('only admins can log in', async () => {
  const user = userEvent.setup();
  const session = { token: 't', username: 'karim', fullName: 'Karim', role: 'Teacher' };
  answers['POST /auth/login'] = () => ({ body: session });
  open('/');
  await user.type(screen.getByLabelText('Username'), 'karim');
  await user.type(screen.getByLabelText('Password'), 'secret1');
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  expect((await screen.findByRole('alert')).textContent).toContain('only for administrators');

  session.role = 'Admin';
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  await screen.findByRole('heading', { name: 'Home' });
});

test('home shows what needs attention', async () => {
  logIn();
  open('/');
  await screen.findByText('1 student has no class');
  screen.getByText('Class A has no Arabic teacher');
  screen.getByText('4 people');
  expect(screen.queryByText(/no child linked/)).toBeNull();
});

test('an old session goes back to the login', async () => {
  logIn();
  answers['GET /dashboard'] = { status: 401 };
  open('/');
  await screen.findByText('Your session has ended. Log in again.');
  expect(sessionStorage.length).toBe(0);
});

test('trying again does not add a person twice', async () => {
  const user = userEvent.setup();
  logIn();
  answers['POST /users/register'] = { body: 'new' };
  answers['POST /enrollments'] = { status: 500, body: {} };
  open('/people?add');
  const dialog = within(await screen.findByRole('dialog'));
  await user.selectOptions(await dialog.findByLabelText('Parent'), await dialog.findByRole('option', { name: 'Karim Bensalem' }));
  await user.type(dialog.getByLabelText('Username'), 'hana.b');
  await user.type(dialog.getByLabelText('Password'), 'sample123');
  await dialog.findByRole('option', { name: 'Class A' });
  await user.selectOptions(dialog.getByLabelText('Class'), 'Class A');
  await user.click(dialog.getByRole('button', { name: 'Add person' }));
  await dialog.findByRole('alert');

  // The agreement is used now, and only the class is still missing.
  answers['GET /agreements'] = { body: [{ ...agreed, studentId: 'new' }, nadia] };
  answers['POST /enrollments'] = { body: 'enrollment' };
  await user.click(dialog.getByRole('button', { name: 'Add person' }));
  await vi.waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  expect(requests('POST /users/register').map((item) => item.body)).toEqual([
    { username: 'hana.b', password: 'sample123', fullName: 'Hana Belkacem', role: 2, agreementId: 'g1' },
  ]);
  expect(requests('POST /enrollments').at(-1)?.body).toEqual({ studentId: 'new', classId: 'c1' });
});

test('an account is only deleted after a confirmation', async () => {
  const user = userEvent.setup();
  logIn();
  answers['POST /users/s1/deletion-request/accept'] = {};
  open('/requests');
  await user.click(await screen.findByRole('button', { name: 'Delete the account of Amine Haddad' }));
  const dialog = within(screen.getByRole('dialog'));
  await user.click(dialog.getByRole('button', { name: 'Cancel' }));
  expect(requests('POST /users/s1/deletion-request/accept')).toHaveLength(0);

  await user.click(screen.getByRole('button', { name: 'Delete the account of Amine Haddad' }));
  screen.getByText(/After 30 days, everything about this student is deleted for good/);
  await user.click(screen.getByRole('button', { name: 'Delete account' }));
  await vi.waitFor(() => expect(requests('POST /users/s1/deletion-request/accept')).toHaveLength(1));
});

test('admins change contact details, and only what they changed is sent', async () => {
  const user = userEvent.setup();
  logIn();
  answers['GET /users/s1'] = {
    body: {
      ...person, email: 'amine@example.com', phoneNumber: null, address: '1 Main St', photoId: null,
      classes: [], groups: [], parents: [], children: [], agreements: [],
    },
  };
  answers['PUT /users/s1'] = {};
  open('/people/s1');
  const form = within(await screen.findByRole('form', { name: 'Contact details' }));
  await user.type(form.getByLabelText('Phone'), '+1 555');
  await user.clear(form.getByLabelText('Address'));
  await user.click(form.getByRole('button', { name: 'Save changes' }));
  await form.findByText('The contact details were saved.');
  expect(requests('PUT /users/s1').at(-1)?.body).toEqual({ fullName: 'Amine Haddad', phoneNumber: '+1 555', address: '' });

  // The second time, only the new change.
  await user.clear(form.getByLabelText('Email'));
  await user.click(form.getByRole('button', { name: 'Save changes' }));
  await form.findByText('The contact details were saved.');
  expect(requests('PUT /users/s1').at(-1)?.body).toEqual({ fullName: 'Amine Haddad', email: '' });
});

test('admins see whether the password of a person was changed', async () => {
  const user = userEvent.setup();
  logIn();
  answers['GET /users/s1'] = {
    body: { ...person, email: null, phoneNumber: null, address: null, photoId: null, classes: [], groups: [], parents: [], children: [], agreements: [] },
  };
  open('/people/s1');
  const password = await screen.findByLabelText('New password');
  const save = screen.getAllByRole('button', { name: 'Save changes' })[0];

  await user.click(save);
  await screen.findByText(/^Nothing was changed/);
  expect(requests('PUT /users/s1')).toHaveLength(0);

  answers['PUT /users/s1'] = { status: 400, body: { detail: 'The password needs at least 8 characters.' } };
  await user.type(password, 'abc');
  await user.click(save);
  await screen.findByText('The password needs at least 8 characters.');
  screen.getByText('The password was not changed.');

  answers['PUT /users/s1'] = {};
  await user.type(password, ' river 72');
  await user.click(save);
  await screen.findByText('The password was changed.');
  expect(requests('PUT /users/s1').at(-1)?.body).toEqual({ fullName: 'Amine Haddad', password: 'abc river 72' });

  await user.type(screen.getByLabelText('Full name'), 'i');
  await user.click(save);
  await screen.findByText('The name was saved. The password was not changed.');
});

test('admins cannot delete their own account', async () => {
  logIn();
  answers['GET /users'] = {
    body: { items: [person, { ...person, id: 'a1', username: 'admin', fullName: 'Admin', role: 'Admin' }], page: 1, pageSize: 8, totalCount: 2 },
  };
  open('/people');
  await screen.findByRole('button', { name: 'Delete Amine Haddad' });
  expect(screen.queryByRole('button', { name: 'Delete Admin' })).toBeNull();
});

test('the language and the dark mode change at once and are kept', async () => {
  const user = userEvent.setup();
  logIn();
  open('/');
  await screen.findByText('1 student has no class');
  await user.click(screen.getByRole('button', { name: 'Français' }));
  screen.getByRole('heading', { name: 'Accueil' });
  screen.getByText('1 élève n’a pas de classe');
  screen.getByRole('link', { name: 'Emploi du temps' });
  screen.getByText('LES COMPAGNONS');
  expect(document.title).toBe('Accueil | Administration de l’école');
  expect(document.documentElement.lang).toBe('fr');

  await user.click(screen.getByRole('button', { name: 'Mode sombre' }));
  screen.getByRole('button', { name: 'Mode clair' });
  expect(document.documentElement.dataset.theme).toBe('dark');
  expect({ ...localStorage }).toEqual({ 'assahaba-admin-language': 'fr', 'assahaba-admin-theme': 'dark' });
});

test('errors of the backend are translated', async () => {
  const user = userEvent.setup();
  answers['POST /auth/login'] = { status: 401, body: { detail: 'Invalid username or password.' } };
  open('/');
  await user.click(screen.getByRole('button', { name: 'Français' }));
  await user.type(screen.getByLabelText('Nom d’utilisateur'), 'karim');
  await user.type(screen.getByLabelText('Mot de passe'), 'secret1');
  await user.click(screen.getByRole('button', { name: 'Se connecter' }));
  expect((await screen.findByRole('alert')).textContent).toBe('Nom d’utilisateur ou mot de passe incorrect.');
});

test('admins change their own password with the current one', async () => {
  const user = userEvent.setup();
  logIn();
  answers['PUT /profile/password'] = { status: 400, body: { detail: 'The current password is wrong.' } };
  open('/');
  await user.click(screen.getByRole('button', { name: 'Change password' }));
  const dialog = within(screen.getByRole('dialog'));
  await user.type(dialog.getByLabelText('Current password'), 'wrong');
  await user.type(dialog.getByLabelText('New password'), 'blue river 72');
  await user.click(dialog.getByRole('button', { name: 'Save' }));
  expect((await dialog.findByRole('alert')).textContent).toBe('The current password is wrong.');

  answers['PUT /profile/password'] = { body: { token: 'new', username: 'admin', fullName: 'Admin', role: 'Admin' } };
  await user.clear(dialog.getByLabelText('Current password'));
  await user.type(dialog.getByLabelText('Current password'), 'admin123');
  await user.click(dialog.getByRole('button', { name: 'Save' }));
  await screen.findByText('Your password was changed.');
  expect(requests('PUT /profile/password').at(-1)?.body).toEqual({ currentPassword: 'admin123', newPassword: 'blue river 72' });
});

test('admins need a longer password than the others', async () => {
  const user = userEvent.setup();
  logIn();
  open('/people?add');
  const dialog = within(await screen.findByRole('dialog'));
  await user.click(dialog.getByRole('radio', { name: /^Teacher/ }));
  dialog.getByText('At least 8 characters');
  await user.click(dialog.getByRole('radio', { name: /^Admin/ }));
  dialog.getByText('At least 12 characters');
});

test('the activity shows who changed what, and page by page', async () => {
  const user = userEvent.setup();
  logIn();
  const entry = { id: 21, at: '2026-12-26T10:00:00Z', adminName: 'Admin One', action: 'Changed', kind: 'Person', itemId: 's1', name: 'Amine Haddad', fields: ['Password', 'PhoneNumber'] };
  answers['GET /activity'] = { body: { items: [entry], page: 1, pageSize: 20, totalCount: 21 } };
  open('/activity');
  const row = within(await screen.findByRole('row', { name: /Amine Haddad/ }));
  row.getByText('Admin One');
  row.getByText('Changed');
  row.getByText('Person · Password and Phone');
  screen.getByText('21 changes');

  answers['GET /activity'] = {
    body: { items: [{ ...entry, id: 1, action: 'Deleted', kind: 'ParentLink', name: 'Nadia · Amine', fields: [] }], page: 2, pageSize: 20, totalCount: 21 },
  };
  await user.click(screen.getByRole('button', { name: 'Next' }));
  await screen.findByText('Parent and child');
  expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Next' }).disabled).toBe(true);
});

test('the activity hides the name of a student who was erased', async () => {
  logIn();
  answers['GET /activity'] = {
    body: { items: [{ id: 1, at: '2026-12-26T10:00:00Z', adminName: 'Admin One', action: 'Added', kind: 'Person', itemId: '0', name: '', fields: [] }], page: 1, pageSize: 20, totalCount: 1 },
  };
  open('/activity');
  await screen.findByText('Deleted student');
});

test('a new password continues with the new session', async () => {
  const user = userEvent.setup();
  logIn();
  answers['PUT /profile/password'] = { body: { token: 'new', username: 'admin', fullName: 'Admin', role: 'Admin' } };
  await api.changePassword('old password', 'new password');
  expect(readSession()?.token).toBe('new');

  open('/');
  await user.click(await screen.findByRole('link', { name: 'People' }));
  await screen.findByText('Amine Haddad');
});

test('too many wrong passwords are explained at once', async () => {
  const user = userEvent.setup();
  answers['POST /auth/login'] = {
    status: 429,
    body: { type: 'Auth.TooManyAttempts', detail: 'Too many wrong passwords. Wait 15 minutes and try again.' },
  };
  open('/');
  await user.type(screen.getByLabelText('Username'), 'admin');
  await user.type(screen.getByLabelText('Password'), 'secret1');
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  expect((await screen.findByRole('alert')).textContent).toContain('Wait 15 minutes');
  expect(requests('POST /auth/login')).toHaveLength(1);
});

test('the form never changes to another child by itself', async () => {
  const user = userEvent.setup();
  logIn();
  const child = { studentId: null, parentId: 'p9', parentName: 'Lina Saidi', status: 'Agreed', decidedAt: '2026-12-28T10:00:00Z', textVersion: 1, language: 'en', mustAnswer: false };
  const amine = { ...child, id: 'g1', childName: 'Amine Saidi' };
  const sara = { ...child, id: 'g2', childName: 'Sara Saidi' };
  answers['GET /agreements'] = { body: [amine, sara] };
  open('/people?add&agreement=g2');
  const dialog = within(await screen.findByRole('dialog'));
  await dialog.findByRole('option', { name: 'Sara Saidi' });
  expect(dialog.getByLabelText<HTMLSelectElement>('Child').value).toBe('g2');
  const add = dialog.getByRole<HTMLButtonElement>('button', { name: 'Add person' });
  expect(add.disabled).toBe(false);

  // Meanwhile the parent took back the agreement for Sara.
  answers['GET /agreements'] = { body: [amine, { ...sara, status: 'Withdrawn' }] };
  window.dispatchEvent(new Event('visibilitychange'));
  await vi.waitFor(() => expect(add.disabled).toBe(true));
  expect(dialog.getByLabelText<HTMLSelectElement>('Child').value).toBe('');
  await user.selectOptions(dialog.getByLabelText('Child'), 'Amine Saidi');
  expect(add.disabled).toBe(false);
});

test('a student needs the agreement of a parent', async () => {
  const user = userEvent.setup();
  logIn();
  open('/people?add');
  const dialog = within(await screen.findByRole('dialog'));
  const add = dialog.getByRole<HTMLButtonElement>('button', { name: 'Add person' });
  expect(add.disabled).toBe(true);

  await user.selectOptions(dialog.getByLabelText('Parent'), await dialog.findByRole('option', { name: 'Nadia Haddad' }));
  dialog.getByText('You cannot create this student yet');
  dialog.getByText(/^Nadia Haddad has not answered yet/);
  expect(dialog.queryByLabelText('Username')).toBeNull();
  expect(add.disabled).toBe(true);

  await user.selectOptions(dialog.getByLabelText('Parent'), 'Karim Bensalem');
  dialog.getByText('Karim Bensalem agreed on December 28.');
  dialog.getByRole('option', { name: 'Hana Belkacem' });
  expect(add.disabled).toBe(false);
  // The others need no agreement.
  await user.selectOptions(dialog.getByLabelText('Parent'), 'Nadia Haddad');
  await user.click(dialog.getByRole('radio', { name: /Teacher/ }));
  expect(add.disabled).toBe(false);
});

test('admins see what every parent decided, in their language', async () => {
  const user = userEvent.setup();
  logIn();
  const sara = { ...agreed, id: 'g2', studentId: 's9', childName: 'Sara Bensalem', status: 'Withdrawn' };
  answers['GET /agreements'] = {
    body: [agreed, sara, nadia, { ...nadia, parentId: 'p3', parentName: 'Omar Alaoui', status: 'Refused', decidedAt: agreed.decidedAt }],
  };
  answers['GET /dashboard'] = { body: { ...dashboard, blockedStudents: 1 } };
  open('/agreements');
  await screen.findByText('An agreement was withdrawn');
  screen.getByLabelText('1 student cannot log in');
  const rows = within(screen.getByRole('table')).getAllByRole('row').slice(1).map((row) => row.textContent);
  expect(rows).toEqual([
    'HBHana BelkacemKarim BensalemAgreedDecember 28Create account',
    'SBSara BensalemKarim BensalemWithdrawnDecember 28Login blocked',
    'No name yetNadia HaddadWaiting–Not possible yet',
    'Name not keptOmar AlaouiRefusedDecember 28Not allowed',
  ]);

  await user.click(screen.getByRole('button', { name: 'Refused' }));
  expect(screen.getAllByRole('row')).toHaveLength(2);
  await user.click(screen.getByRole('button', { name: 'Français' }));
  screen.getByRole('heading', { name: 'Accords' });
  screen.getByText('Karim Bensalem a retiré l’accord pour Sara Bensalem le 28 décembre. Sara Bensalem ne peut plus se connecter.');
  await user.click(screen.getByRole('button', { name: 'Tous' }));
  await user.click(screen.getByRole('link', { name: 'Créer le compte de Hana Belkacem' }));
  const dialog = within(await screen.findByRole('dialog'));
  dialog.getByText('Karim Bensalem a accepté le 28 décembre.');
});

test('a blocked student shows why, with the whole history', async () => {
  logIn();
  const decisions = [
    { answer: 'Withdrawn', parentName: 'Karim Bensalem', at: '2026-12-28T10:00:00Z', textVersion: 1, language: 'fr' },
    { answer: 'Agreed', parentName: 'Karim Bensalem', at: '2026-12-20T10:00:00Z', textVersion: 1, language: 'fr' },
  ];
  answers['GET /users/s1'] = {
    body: { ...person, email: null, phoneNumber: null, address: null, photoId: null, classes: [], groups: [], parents: [], children: [], agreements: decisions },
  };
  open('/people/s1');
  await screen.findByText('This student can no longer log in');
  screen.getByText('Login blocked');
  const history = within(screen.getByRole('table', { name: 'Agreements for Amine Haddad' }));
  expect(history.getAllByRole('rowheader').map((cell) => cell.textContent)).toEqual(['Withdrawn', 'Agreed']);
  expect(history.getAllByText('Version 1, French')).toHaveLength(2);
});

test('the schedule shows all seven days, also without lessons', async () => {
  logIn();
  open('/schedule');
  await screen.findByRole('region', { name: 'Sunday' });
  screen.getByRole('region', { name: 'Friday' });
  screen.getByRole('region', { name: 'Saturday' });
  expect(screen.getAllByRole('region')).toHaveLength(7);
});

test('a lesson shows its details in a card under the mouse', async () => {
  logIn();
  const lesson = {
    id: 'l1', allocationId: 'g1', classId: 'c1', className: 'Class A', subjectName: 'Islamic studies', teacherName: 'Karim Exemple',
    day: 6, startTime: '10:30:00', endTime: '11:00:00',
  };
  answers['GET /classes'] = { body: [{ id: 'c1', name: 'Class A' }] };
  answers['GET /lessons'] = { body: [lesson] };
  open('/schedule');
  const button = await screen.findByRole('button', { name: /^Islamic studies/ });
  expect(screen.queryByText('Karim Exemple')).toBeNull();
  await userEvent.hover(button);
  screen.getByText('Karim Exemple');
  screen.getByText('10:30 – 11:00');
  await userEvent.unhover(button);
  expect(screen.queryByText('Karim Exemple')).toBeNull();
});

test('everybody can read the privacy policy without logging in', async () => {
  open('/privacy');
  screen.getByRole('heading', { name: 'Privacy policy' });
  screen.getByRole('heading', { name: 'How long it is kept' });
  expect(sent).toHaveLength(0);
});

test('people can ask to delete their account on the website, and cancel it', async () => {
  const user = userEvent.setup();
  logIn();
  const tokens: (string | undefined)[] = [];
  const answer = fetch;
  vi.stubGlobal('fetch', (url: string, options: RequestInit) => {
    tokens.push((options.headers as Record<string, string>).Authorization);
    return answer(url, options);
  });
  answers['POST /auth/login'] = { status: 401, body: { detail: 'Invalid username or password.' } };
  answers['GET /profile'] = { body: { deletionRequestedAt: null } };
  answers['POST /profile/deletion-request'] = {};
  answers['DELETE /profile/deletion-request'] = {};
  open('/delete-account');
  await user.type(screen.getByLabelText('Username'), 'samira');
  await user.type(screen.getByLabelText('Password'), 'secret12');
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  expect((await screen.findByRole('alert')).textContent).toBe('Invalid username or password.');

  answers['POST /auth/login'] = { body: { token: 'own', username: 'samira', fullName: 'Samira Exemple', role: 'Parent' } };
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  await user.click(await screen.findByRole('button', { name: 'Ask to delete my account' }));
  expect(requests('POST /profile/deletion-request')).toHaveLength(0);
  await user.click(screen.getByRole('button', { name: 'Send request' }));
  await screen.findByText('Your request was sent');
  await user.click(screen.getByRole('button', { name: 'Cancel request' }));
  await screen.findByText('Your request was canceled. Your account stays as it is.');

  // Never with the session of the admin, which also survives the wrong password.
  expect(tokens).toEqual([undefined, undefined, 'Bearer own', 'Bearer own', 'Bearer own']);
  expect(readSession()?.token).toBe('token');
});

test('an admin cannot ask to delete their account on the website', async () => {
  const user = userEvent.setup();
  answers['POST /auth/login'] = { body: { token: 'own', username: 'admin', fullName: 'Admin', role: 'Admin' } };
  open('/delete-account');
  await user.type(screen.getByLabelText('Username'), 'admin');
  await user.type(screen.getByLabelText('Password'), 'secret12');
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  expect((await screen.findByRole('alert')).textContent).toContain('Ask another administrator');
  expect(readSession()).toBeNull();
});

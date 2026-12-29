import { serverError, t } from './settings';

export type Role = 'Admin' | 'Teacher' | 'Student' | 'Parent';

/** The shortest new password of each role. The backend checks it too: see PasswordPolicy.cs. */
export const minPassword = (role: Role) => (role === 'Admin' ? 12 : 8);

/** The numbers the backend uses for the roles when it registers a person. */
const roleNumbers: Record<Role, number> = { Admin: 0, Teacher: 1, Student: 2, Parent: 3 };

export interface Session {
  token: string;
  username: string;
  fullName: string;
  role: Role;
}
export interface Person {
  id: string;
  username: string;
  fullName: string;
}
export interface PersonRow extends Person {
  role: Role;
  classes: string[];
  subjects: string[];
  childrenCount: number;
}
export interface Contact {
  email: string;
  phoneNumber: string;
  address: string;
}
export type AgreementStatus = 'Waiting' | 'Agreed' | 'Refused' | 'Withdrawn';
/** A child, and the newest decision of a parent about it. */
export interface Agreement {
  /** Missing when no parent answered yet. */
  id: string | null;
  /** Missing when the child has no account. */
  studentId: string | null;
  /** Missing when no parent agreed yet: the school does not know the name. */
  childName: string | null;
  /** Missing for a student without a parent. */
  parentId: string | null;
  parentName: string | null;
  status: AgreementStatus;
  decidedAt: string | null;
}
export interface Decision {
  answer: Exclude<AgreementStatus, 'Waiting'>;
  parentName: string;
  at: string;
  textVersion: number;
  language: string;
}
export interface PersonDetails extends Person {
  role: Role;
  email: string | null;
  phoneNumber: string | null;
  address: string | null;
  photoId: string | null;
  classes: { enrollmentId: string; classId: string; className: string; subjects: string[] }[];
  groups: { allocationId: string; classId: string; className: string; subjectName: string }[];
  parents: Person[];
  children: (Person & { classes: string[] })[];
  /** What parents decided about a student, the newest first. */
  agreements: Decision[];
}
export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}
export interface SchoolClass {
  id: string;
  name: string;
}
export interface Subject {
  id: string;
  name: string;
  description: string | null;
}
/** A subject that a teacher gives to a class. The backend calls it an allocation. */
export interface Group {
  id: string;
  teacherId: string;
  teacherName: string;
  classId: string;
  className: string;
  subjectId: string;
  subjectName: string;
}
export interface Enrollment {
  id: string;
  classId: string;
  studentId: string;
  username: string;
  fullName: string;
}
export interface LessonInput {
  allocationId: string;
  /** 0 is Sunday, 6 is Saturday. */
  day: number;
  /** For example 08:00:00. */
  startTime: string;
  endTime: string;
}
export interface Lesson extends LessonInput {
  id: string;
  classId: string;
  className: string;
  subjectName: string;
  teacherName: string;
}
export interface NewsInput {
  title: string;
  content: string;
  imageId: string | null;
}
export interface News extends NewsInput {
  id: string;
  createdAt: string;
}
export interface DeletionRequest {
  userId: string;
  username: string;
  fullName: string;
  role: Role;
  requestedAt: string;
}
export interface ActivityEntry {
  id: number;
  at: string;
  adminName: string;
  action: 'Added' | 'Changed' | 'Deleted';
  kind: string;
  itemId: string;
  name: string;
  /** The names of the changed fields, without their values. */
  fields: string[];
}
export interface Dashboard {
  students: number;
  teachers: number;
  parents: number;
  admins: number;
  classes: number;
  subjects: number;
  lessons: number;
  deletionRequests: number;
  /** Students who cannot log in, because a parent does not agree. */
  blockedStudents: number;
  studentsWithoutClass: Person[];
  parentsWithoutChildren: Person[];
  groupsWithoutTeacher: {
    allocationId: string;
    classId: string;
    className: string;
    subjectId: string;
    subjectName: string;
  }[];
}

export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
  ) {
    super(message);
  }
}

const sessionKey = 'assahaba-admin-session';

/** The session lasts until the tab is closed, or until the backend refuses it. */
export function readSession(): Session | null {
  try {
    return JSON.parse(sessionStorage.getItem(sessionKey) ?? 'null') as Session | null;
  } catch {
    return null;
  }
}

export function saveSession(session: Session | null) {
  if (session) sessionStorage.setItem(sessionKey, JSON.stringify(session));
  else sessionStorage.removeItem(sessionKey);
}

let onExpired = () => {};
/** Called when the backend no longer accepts the session. */
export function setOnExpired(callback: () => void) {
  onExpired = callback;
}

/** How often, and after how many milliseconds, a request is sent again when there were too many. */
const limitRetries = 4;
const limitDelay = 3000;

async function send(method: string, path: string, body?: unknown, token = readSession()?.token, attempt = 0): Promise<Response> {
  const headers: Record<string, string> = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  const isFile = body instanceof FormData;
  if (body !== undefined && !isFile) headers['Content-Type'] = 'application/json';

  let response: Response;
  try {
    response = await fetch(`/api${path}`, {
      method,
      headers,
      body: isFile ? body : body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new ApiError(t('The school server cannot be reached. Check your connection and try again.'), 0);
  }
  if (response.ok) return response;

  // The backend did nothing with this request, so it is safe to send it again.
  const error = await readError(response);
  if (response.status === 429 && !error.isFinal && attempt < limitRetries) {
    await new Promise((resolve) => setTimeout(resolve, limitDelay));
    return send(method, path, body, token, attempt + 1);
  }
  // A new password replaces the session, so a late answer to the old one does not count.
  if (response.status === 401 && token && token === readSession()?.token) onExpired();
  throw new ApiError(error.message, response.status);
}

/** `isFinal` is true when sending the request again soon cannot help. */
async function readError(response: Response): Promise<{ message: string; isFinal: boolean }> {
  const problem = await response.json().catch(() => null);
  // The backend stops people who guess passwords. Its text says how long to wait.
  const isFinal = problem?.type === 'Auth.TooManyAttempts';
  return { message: isFinal ? serverError(problem.detail) : describe(response.status, problem), isFinal };
}

function describe(status: number, problem: { errors?: unknown; detail?: string } | null): string {
  if (status === 429) return t('Too many requests. Wait a few seconds and try again.');
  if (status === 403) return t('Your account is not allowed to do this.');
  const details = Array.isArray(problem?.errors)
    ? problem.errors.flatMap((e: { description?: string }) => e.description ?? [])
    : [];
  if (details.length > 0) return details.map(serverError).join(' ');
  if (status < 500 && problem?.detail) return serverError(problem.detail);
  return t('Something went wrong on the school server. Try again.');
}

async function json<T>(method: string, path: string, body?: unknown, token?: string): Promise<T> {
  const text = await (await send(method, path, body, token)).text();
  return (text ? JSON.parse(text) : undefined) as T;
}
const get = <T>(path: string) => json<T>('GET', path);
const post = <T = void>(path: string, body?: unknown) => json<T>('POST', path, body);
const put = (path: string, body: unknown) => json<void>('PUT', path, body);
const remove = (path: string) => json<void>('DELETE', path);

export const api = {
  /** Without the session of an admin who is already logged in: a wrong password must not end it. */
  login: (username: string, password: string) => json<Session>('POST', '/auth/login', { username, password }, ''),
  /** For the page where people ask to delete their own account. They never get a session on this website. */
  hasAskedDeletion: async (token: string) =>
    (await json<{ deletionRequestedAt: string | null }>('GET', '/profile', undefined, token)).deletionRequestedAt !== null,
  askDeletion: (token: string) => json<void>('POST', '/profile/deletion-request', undefined, token),
  cancelDeletion: (token: string) => json<void>('DELETE', '/profile/deletion-request', undefined, token),
  dashboard: () => get<Dashboard>('/dashboard'),
  activity: (page: number) => get<Page<ActivityEntry>>(`/activity?page=${page}&pageSize=20`),

  people: (options: { role?: Role; search?: string; page?: number; pageSize?: number }) => {
    const query = new URLSearchParams({
      page: String(options.page ?? 1),
      pageSize: String(options.pageSize ?? 8),
    });
    if (options.role) query.set('role', options.role);
    if (options.search) query.set('searchTerm', options.search);
    return get<Page<PersonRow>>(`/users?${query}`);
  },
  /** Of the admin who is logged in. It ends all their sessions, so this one continues with a new one. */
  changePassword: async (currentPassword: string, newPassword: string) =>
    saveSession(await json<Session>('PUT', '/profile/password', { currentPassword, newPassword })),
  person: (id: string) => get<PersonDetails>(`/users/${id}`),
  /** A student needs the agreement of a parent. */
  addPerson: (person: { username: string; password: string; fullName: string; role: Role; agreementId?: string }) =>
    post<string>('/users/register', { ...person, role: roleNumbers[person.role] }),
  /** An empty password keeps the current one. */
  updatePerson: (id: string, fullName: string, password: string) =>
    put(`/users/${id}`, { fullName, password: password || null }),
  /** A detail that is missing keeps its value, and an empty one is removed. */
  updateContact: (id: string, fullName: string, contact: Partial<Contact>) => put(`/users/${id}`, { fullName, ...contact }),
  deletePerson: (id: string) => remove(`/users/${id}`),
  linkChild: (parentId: string, studentId: string) => post(`/users/${parentId}/students`, studentId),
  unlinkChild: (parentId: string, studentId: string) => remove(`/users/${parentId}/students/${studentId}`),

  agreements: () => get<Agreement[]>('/agreements'),

  deletionRequests: () => get<DeletionRequest[]>('/users/deletion-requests'),
  acceptDeletion: (userId: string) => post(`/users/${userId}/deletion-request/accept`),
  rejectDeletion: (userId: string) => post(`/users/${userId}/deletion-request/reject`),

  classes: async () => (await get<SchoolClass[]>('/classes')).sort((a, b) => a.name.localeCompare(b.name)),
  addClass: (name: string) => post<string>('/classes', { name }),
  renameClass: (id: string, name: string) => put(`/classes/${id}`, { name }),
  deleteClass: (id: string) => remove(`/classes/${id}`),

  subjects: async () => (await get<Subject[]>('/subjects')).sort((a, b) => a.name.localeCompare(b.name)),
  addSubject: (name: string, description: string) => post<string>('/subjects', { name, description: description || null }),
  updateSubject: (id: string, name: string, description: string) =>
    put(`/subjects/${id}`, { name, description: description || null }),
  deleteSubject: (id: string) => remove(`/subjects/${id}`),

  groups: async () =>
    (await get<Group[]>('/allocations')).sort((a, b) => a.subjectName.localeCompare(b.subjectName)),
  addGroup: (group: { teacherId: string; classId: string; subjectId: string }) => post<string>('/allocations', group),
  updateGroup: (id: string, group: { teacherId: string; classId: string; subjectId: string }) =>
    put(`/allocations/${id}`, group),
  deleteGroup: (id: string) => remove(`/allocations/${id}`),

  enrollments: () => get<Enrollment[]>('/enrollments'),
  enroll: (studentId: string, classId: string) => post<string>('/enrollments', { studentId, classId }),
  unenroll: (enrollmentId: string) => remove(`/enrollments/${enrollmentId}`),

  lessons: () => get<Lesson[]>('/lessons'),
  addLesson: (lesson: LessonInput) => post<string>('/lessons', lesson),
  updateLesson: (id: string, lesson: LessonInput) => put(`/lessons/${id}`, lesson),
  deleteLesson: (id: string) => remove(`/lessons/${id}`),

  news: () => get<News[]>('/news'),
  addNews: (news: NewsInput) => post<string>('/news', news),
  updateNews: (id: string, news: NewsInput) => put(`/news/${id}`, news),
  deleteNews: (id: string) => remove(`/news/${id}`),

  uploadFile: async (file: File) => {
    const form = new FormData();
    form.append('file', file);
    return (await json<{ id: string }>('POST', '/files/upload', form)).id;
  },
  /** Files need the login, so an image cannot simply use the address. */
  file: async (id: string) => (await send('GET', `/files/${id}`)).blob(),
};

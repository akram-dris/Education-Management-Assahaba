import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { api, minPassword, type Agreement, type PersonRow, type Role, type Session } from '../api';
import { Icon } from '../components/Icon';
import {
  Chips, ConfirmDialog, FormDialog, IconButton, Loaded, PageHeader, PersonCell, SelectField, Tag, TextField, useChange,
  useDelayed,
} from '../components/ui';
import { date } from '../format';
import { plural, t, type Text } from '../settings';

const filters: { value: Role | 'All'; label: Text }[] = [
  { value: 'All', label: 'All' },
  { value: 'Student', label: 'Students' },
  { value: 'Teacher', label: 'Teachers' },
  { value: 'Parent', label: 'Parents' },
  { value: 'Admin', label: 'Admins' },
];
export const roleColors: Record<Role, string> = { Student: 'blue', Teacher: 'purple', Parent: 'red', Admin: 'green' };

export function People({ session }: { session: Session }) {
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const role = filters.find((filter) => filter.value === params.get('role'))?.value ?? 'All';
  const [text, setText] = useState('');
  const search = useDelayed(text.trim());
  // The page belongs to one filter and search: with another one, it starts at 1 again.
  const [position, setPosition] = useState({ list: '', page: 1 });
  const list = `${role} ${search}`;
  const page = position.list === list ? position.page : 1;
  const setPage = (next: number) => setPosition({ list, page: next });
  const [deleted, setDeleted] = useState<PersonRow>();

  const people = useQuery({
    queryKey: ['people', role, search, page],
    queryFn: () => api.people({ role: role === 'All' ? undefined : role, search, page }),
    placeholderData: keepPreviousData,
  });
  const closeAdd = () => setParams(role === 'All' ? {} : { role }, { replace: true });

  return (
    <>
      <PageHeader title={t('People')} text={t('Everyone who can log in to the app')}>
        <button className="button" onClick={() => setParams(role === 'All' ? { add: '' } : { role, add: '' })}>
          <Icon name="add" size={18} />{t('Add person')}
        </button>
      </PageHeader>
      <div className="toolbar">
        <Chips
          label={t('Role')}
          options={filters.map(({ value, label }) => ({ value, label: t(label) }))}
          value={role}
          onChange={(value) => setParams(value === 'All' ? {} : { role: value })}
        />
        <div className="search">
          <Icon name="search" />
          <input
            type="search"
            aria-label={t('Search by name or username')}
            placeholder={t('Search by name or username')}
            value={text}
            onChange={(event) => setText(event.target.value)}
          />
        </div>
      </div>
      <Loaded queries={[people]}>
        {() => {
          const { items, totalCount, pageSize } = people.data!;
          if (totalCount === 0) {
            return <p className="subtitle" role="status">{search ? t('Nobody found for “{search}”.', { search }) : t('Nobody here yet.')}</p>;
          }
          return (
            <>
              <div className="table">
                <table aria-label={t('People')}>
                  <thead>
                    <tr>
                      <th style={{ width: '30%' }}>{t('Name')}</th>
                      <th style={{ width: '18%' }}>{t('Username')}</th>
                      <th style={{ width: '16%' }}>{t('Role')}</th>
                      <th style={{ width: '20%' }}>{t('Class or subject')}</th>
                      <th style={{ width: '16%' }} className="end">{t('Actions')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {items.map((person) => (
                      <tr key={person.id}>
                        <th scope="row"><PersonCell person={person} to={`/people/${person.id}`} /></th>
                        <td className="muted">{person.username}</td>
                        <td><Tag color={roleColors[person.role]}>{t(person.role)}</Tag></td>
                        <td><Belonging person={person} /></td>
                        <td className="end">
                          <span className="icon-buttons">
                            <IconButton icon="edit" green label={t('Edit {name}', { name: person.fullName })} onClick={() => navigate(`/people/${person.id}`)} />
                            {/* An admin who deletes their own account could lock the school out. */}
                            {person.username !== session.username && (
                              <IconButton icon="trash" label={t('Delete {name}', { name: person.fullName })} onClick={() => setDeleted(person)} />
                            )}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <div className="toolbar">
                <span className="text" role="status">
                  {items.length === 0
                    ? t('Nobody on this page')
                    : plural(totalCount, '{from} to {to} of {count} person', '{from} to {to} of {count} people', {
                      from: (page - 1) * pageSize + 1,
                      to: (page - 1) * pageSize + items.length,
                    })}
                </span>
                <div className="chips">
                  <button className="button grey" disabled={page === 1} onClick={() => setPage(page - 1)}>{t('Previous')}</button>
                  <button className="button grey" disabled={page * pageSize >= totalCount} onClick={() => setPage(page + 1)}>{t('Next')}</button>
                </div>
              </div>
            </>
          );
        }}
      </Loaded>
      {params.has('add') && <AddPerson onClose={closeAdd} />}
      {deleted && <DeletePerson person={deleted} onClose={() => setDeleted(undefined)} />}
    </>
  );
}

function Belonging({ person }: { person: PersonRow }) {
  if (person.role === 'Student') return person.classes.join(', ') || <span className="warning">{t('No class')}</span>;
  if (person.role === 'Teacher') return person.subjects.join(', ') || <span className="warning">{t('No subject')}</span>;
  if (person.role === 'Parent') {
    return person.childrenCount > 0
      ? plural(person.childrenCount, '{count} child', '{count} children')
      : <span className="warning">{t('No child linked')}</span>;
  }
  return <span className="muted">–</span>;
}

/** What happens to an account that an admin deletes. */
export const deletionText = (role: Role) => t(role === 'Student'
  ? 'They will no longer be able to log in. After 30 days, everything about this student is deleted for good: attendance, homework, grades and files. You cannot undo this.'
  : 'They will no longer be able to log in. You cannot undo this.');

export function DeletePerson({ person, onClose, onDeleted }: {
  person: { id: string; fullName: string; role: Role };
  onClose: () => void;
  onDeleted?: () => void;
}) {
  return (
    <ConfirmDialog
      title={t('Delete {name}?', { name: person.fullName })}
      text={deletionText(person.role)}
      keep={t('Keep account')}
      action={t('Delete account')}
      onConfirm={() => api.deletePerson(person.id)}
      onClose={onClose}
      onDone={onDeleted}
    />
  );
}

const roles: { value: Role; text: Text }[] = [
  { value: 'Student', text: 'Homework and grades' },
  { value: 'Teacher', text: 'Classes and grading' },
  { value: 'Parent', text: 'Follows a child' },
  { value: 'Admin', text: 'Manages the school' },
];

/** Why there is no child of this parent to open an account for. */
function whyNot(agreements: Agreement[]): Text {
  if (agreements.every((item) => item.status === 'Waiting')) {
    return '{name} has not answered yet. The parent must agree in the app first. Then you can add the child here.';
  }
  if (agreements.some((item) => item.status === 'Refused' && !item.studentId)) {
    return '{name} did not agree. The parent can still agree in the app. Then you can add the child here.';
  }
  return '{name} has no other child waiting for an account. The parent can agree for another child in the app: Profile, My agreements.';
}

function AddPerson({ onClose }: { onClose: () => void }) {
  const navigate = useNavigate();
  const classes = useQuery({ queryKey: ['classes'], queryFn: api.classes });
  const [role, setRole] = useState<Role>('Student');
  const [fullName, setFullName] = useState('');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [classId, setClassId] = useState('');
  const [params] = useSearchParams();
  const agreements = useQuery({ queryKey: ['agreements'], queryFn: api.agreements });
  // The Agreements page opens this dialog for one child.
  const wanted = agreements.data?.find((item) => item.id !== null && item.id === params.get('agreement'));
  const [chosenParentId, setParentId] = useState<string>();
  const [chosenAgreementId, setAgreementId] = useState<string>();
  const parentId = chosenParentId ?? wanted?.parentId ?? '';
  const ofParent = agreements.data?.filter((item) => item.parentId === parentId) ?? [];
  const parents = [...new Map(agreements.data?.map((item) => [item.parentId, item.parentName])).entries()]
    .filter((entry): entry is [string, string] => entry[0] !== null);
  const children = ofParent.filter((item) => item.status === 'Agreed' && !item.studentId);
  // Never another child by itself: the admin may have typed the username and password already.
  const childId = chosenAgreementId ?? (chosenParentId === undefined ? wanted?.id : undefined);
  const agreement = childId ? children.find((item) => item.id === childId) : children.length === 1 ? children[0] : undefined;
  // Kept when the account was added but the class was not, so trying again does not add it twice.
  const addedId = useRef<string>(undefined);
  // The child of that account, because its agreement is then no longer free.
  const addedChild = useRef<Agreement>(undefined);

  const add = useChange(
    async () => {
      const person = { username: username.trim(), password, role };
      if (!addedId.current) {
        addedId.current = await api.addPerson(role === 'Student'
          ? { ...person, fullName: agreement!.childName!, agreementId: agreement!.id! }
          : { ...person, fullName: fullName.trim() });
        addedChild.current = agreement;
      }
      if (role === 'Student' && classId) await api.enroll(addedId.current, classId);
      return addedId.current;
    },
    (id) => {
      // A parent still needs a child, and that is done on their page.
      if (role === 'Parent') navigate(`/people/${id}`);
      else onClose();
    },
  );

  const shown = addedChild.current ?? agreement;
  const needsAgreement = role === 'Student' && !shown;

  return (
    <FormDialog
      title={t('Add person')}
      text={t('They log in with this username and password.')}
      width={600}
      action={t('Add person')}
      isBusy={add.isPending}
      canSubmit={!needsAgreement}
      error={add.error ?? (role === 'Student' ? agreements.error : null)}
      onSubmit={() => add.mutate()}
      onClose={onClose}
    >
      <fieldset>
        <legend>{t('Role')}</legend>
        <div className="row">
          {roles.map((option) => (
            <label key={option.value} className="role">
              <input type="radio" name="role" checked={role === option.value} onChange={() => setRole(option.value)} />
              <span>
                <strong>{t(option.value)}</strong>
                <span className="small">{t(option.text)}</span>
              </span>
            </label>
          ))}
        </div>
      </fieldset>
      {role === 'Student' ? (
        <>
          <SelectField
            label={t('Parent')} value={parentId} disabled={addedId.current !== undefined}
            onChange={(e) => {
              setParentId(e.target.value);
              setAgreementId(undefined);
            }}
          >
            <option value="">{t('Choose a parent')}</option>
            {parents.map(([id, name]) => <option key={id} value={id}>{name}</option>)}
          </SelectField>
          {(shown || children.length > 0) && (
            <SelectField
              label={t('Child')} value={shown?.id ?? ''} disabled={addedId.current !== undefined}
              onChange={(e) => setAgreementId(e.target.value)}
            >
              {!shown && <option value="">{t('Choose a child')}</option>}
              {(addedChild.current ? [addedChild.current] : children).map((item) => <option key={item.id} value={item.id!}>{item.childName}</option>)}
            </SelectField>
          )}
          {shown && (
            <p className="notice">{t('{name} agreed on {date}.', { name: shown.parentName!, date: date(shown.decidedAt!) })}</p>
          )}
          {!shown && children.length === 0 && ofParent.length > 0 && (
            <p className="notice red" role="status">
              <strong>{t('You cannot create this student yet')}</strong>
              {t(whyNot(ofParent), { name: ofParent[0].parentName! })}
            </p>
          )}
        </>
      ) : (
        <TextField label={t('Full name')} icon="person" required maxLength={100} value={fullName} onChange={(e) => setFullName(e.target.value)} />
      )}
      {!needsAgreement && <div className="fields">
        <TextField
          label={t('Username')} required maxLength={50} autoComplete="off" autoCapitalize="none"
          value={username} onChange={(e) => setUsername(e.target.value)}
        />
        <TextField
          label={t('Password')} icon="lock" type="password" hint={t('At least {count} characters', { count: minPassword(role) })} required
          autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)}
        />
      </div>}
      {role === 'Student' && !needsAgreement && (
        <SelectField label={t('Class')} hint={t('You can change it later.')} value={classId} onChange={(e) => setClassId(e.target.value)}>
          <option value="">{t('No class yet')}</option>
          {classes.data?.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
        </SelectField>
      )}
    </FormDialog>
  );
}

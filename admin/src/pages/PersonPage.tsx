import { useQuery } from '@tanstack/react-query';
import { useState, type ChangeEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { api, minPassword, type Contact, type Person, type PersonDetails, type Session } from '../api';
import { AddToClass } from '../components/AddToClass';
import { Icon } from '../components/Icon';
import { PersonPicker } from '../components/PersonPicker';
import {
  Avatar, ConfirmDialog, ErrorText, FormDialog, IconButton, Loaded, PageHeader, PersonCell, SectionTitle, SubjectTag, submit,
  Tag, TextField, useChange,
} from '../components/ui';
import { classList, date, dateTime, list } from '../format';
import { StatusTag } from './Agreements';
import { DeletePerson, roleColors } from './People';
import { plural, t, type Text } from '../settings';

export function PersonPage({ session }: { session: Session }) {
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const person = useQuery({ queryKey: ['person', id], queryFn: () => api.person(id) });
  const [isDeleting, setIsDeleting] = useState(false);
  const data = person.data;

  return (
    <>
      <PageHeader title={data?.fullName ?? t('Person')} text={data && describe(data)} back={{ to: '/people', label: t('People') }}>
        {data && data.username !== session.username && (
          <button className="button danger-outline" onClick={() => setIsDeleting(true)}>
            <Icon name="trash" size={18} />{t('Delete account')}
          </button>
        )}
      </PageHeader>
      <Loaded queries={[person]}>
        {() => (
          <>
          {isBlocked(data!) && <BlockedNotice student={data!} />}
          <div className="details">
            <AccountForm key={data!.id} person={data!} isOwn={data!.username === session.username} />
            <div className="details-main">
              {data!.role === 'Student' && <Decisions student={data!} />}
              {data!.role === 'Student' && <StudentClasses student={data!} />}
              {data!.role === 'Student' && <StudentParents student={data!} />}
              {data!.role === 'Parent' && <Children parent={data!} />}
              {data!.role === 'Teacher' && <TeacherGroups teacher={data!} />}
              <SectionTitle title={t('Contact details')} />
              <ContactForm key={data!.id} person={data!} />
            </div>
          </div>
          </>
        )}
      </Loaded>
      {isDeleting && data && (
        <DeletePerson person={data} onClose={() => setIsDeleting(false)} onDeleted={() => navigate('/people')} />
      )}
    </>
  );
}

function describe(person: PersonDetails): string {
  switch (person.role) {
    case 'Student':
      return person.classes.length > 0
        ? t('Student in {classes}', { classes: list(person.classes.map((c) => c.className)) })
        : t('Student without a class');
    case 'Teacher':
      return person.groups.length > 0
        ? t('Teaches {subjects}', { subjects: list([...new Set(person.groups.map((g) => g.subjectName))]) })
        : t('Teacher without a subject');
    case 'Parent':
      return person.children.length > 0
        ? plural(person.children.length, 'Parent of {count} student', 'Parent of {count} students')
        : t('Parent without a child linked');
    default:
      return t('Manages the school');
  }
}

/** The newest decision counts. A student whose parents were never asked can log in. */
const isBlocked = (person: PersonDetails) => person.agreements.length > 0 && person.agreements[0].answer !== 'Agreed';

function BlockedNotice({ student }: { student: PersonDetails }) {
  const { answer, parentName, at } = student.agreements[0];
  return (
    <p className="notice red">
      <strong>{t('This student can no longer log in')}</strong>
      {t(answer === 'Withdrawn'
        ? '{parent} withdrew the agreement on {date}. {name} can log in again only if a parent agrees again.'
        : '{parent} did not agree on {date}. {name} can log in again only if a parent agrees.',
      { parent: parentName, date: date(at), name: student.fullName })}
    </p>
  );
}

function Decisions({ student }: { student: PersonDetails }) {
  return (
    <>
      <SectionTitle title={t('Parent’s agreement')} />
      {student.agreements.length === 0 ? (
        <p className="text">{t('No parent has answered yet. The student can log in as before, and a linked parent is asked in the app.')}</p>
      ) : (
        <>
          <div className="table">
            <table className="small-table" aria-label={t('Agreements for {name}', { name: student.fullName })}>
              <thead><tr><th>{t('Decision')}</th><th>{t('Parent')}</th><th>{t('Date and time')}</th><th>{t('Text')}</th></tr></thead>
              <tbody>
                {student.agreements.map((item) => (
                  <tr key={item.at}>
                    <th scope="row"><StatusTag status={item.answer} /></th>
                    <td>{item.parentName}</td>
                    <td className="muted">{dateTime(item.at)}</td>
                    <td className="muted">
                      {t('Version {version}, {language}', { version: item.textVersion, language: t(item.language === 'fr' ? 'French' : 'English') })}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <p className="small">{t('The history cannot be changed or deleted here.')}</p>
        </>
      )}
    </>
  );
}

function AccountForm({ person, isOwn }: { person: PersonDetails; isOwn: boolean }) {
  const [fullName, setFullName] = useState(person.fullName);
  const [password, setPassword] = useState('');
  const save = useChange(async (): Promise<Text> => {
    const isNewName = fullName.trim() !== person.fullName;
    if (!isNewName && !password) throw new Error(t('Nothing was changed. Type a new password or another name first.'));
    await api.updatePerson(person.id, fullName.trim(), password);
    if (!password) return 'The name was saved. The password was not changed.';
    return isNewName ? 'The name was saved and the password was changed.' : 'The password was changed.';
  }, () => setPassword(''));
  const edit = (change: () => void) => {
    change();
    save.reset();
  };
  return (
    <form className="card tinted account-form" onSubmit={submit(() => save.mutate())}>
      <div className="account-photo">
        <Avatar name={person.fullName} size={96} />
        <strong>{person.fullName}</strong>
        <Tag color={roleColors[person.role]}>{t(person.role)}</Tag>
        {isBlocked(person) && <Tag color="red">{t('Login blocked')}</Tag>}
      </div>
      <TextField label={t('Full name')} required maxLength={100} value={fullName} onChange={(e) => edit(() => setFullName(e.target.value))} />
      <div className="stack-2">
        <strong className="label">{t('Username')}</strong>
        <span className="subtitle">{person.username}</span>
      </div>
      {/* Admins change their own password in the menu, with the current one. */}
      {!isOwn && <TextField
        label={t('New password')} type="password" placeholder={t('Leave empty to keep it')} hint={t('At least {count} characters', { count: minPassword(person.role) })}
        autoComplete="new-password" value={password} onChange={(e) => edit(() => setPassword(e.target.value))}
      />}
      <ErrorText error={save.error} />
      {save.isError && password && <p className="error">{t('The password was not changed.')}</p>}
      {save.isSuccess && <p className="success" role="status">{t(save.data)}</p>}
      <button className="button" disabled={save.isPending}>{t('Save changes')}</button>
    </form>
  );
}

function ContactForm({ person }: { person: PersonDetails }) {
  const [saved, setSaved] = useState<Contact>({
    email: person.email ?? '', phoneNumber: person.phoneNumber ?? '', address: person.address ?? '',
  });
  const [contact, setContact] = useState(saved);
  const save = useChange(async (input: Contact) => {
    // Only what the admin changed, because the person can change their details in the app at the same time.
    const changed = Object.entries(input).filter(([key, value]) => value !== saved[key as keyof Contact]);
    if (changed.length === 0) throw new Error(t('Nothing was changed.'));
    return api.updateContact(person.id, person.fullName, Object.fromEntries(changed));
  }, () => setSaved(contact));
  const field = (key: keyof Contact) => ({
    value: contact[key],
    placeholder: t('Not added'),
    autoComplete: 'off',
    disabled: save.isPending,
    onChange: (event: ChangeEvent<HTMLInputElement>) => {
      setContact({ ...contact, [key]: event.target.value });
      save.reset();
    },
  });
  return (
    <form className="card" aria-label={t('Contact details')} onSubmit={submit(() => save.mutate(contact))}>
      <TextField label={t('Email')} type="email" maxLength={254} {...field('email')} />
      <TextField label={t('Phone')} type="tel" maxLength={30} {...field('phoneNumber')} />
      <TextField label={t('Address')} maxLength={200} {...field('address')} />
      <ErrorText error={save.error} />
      {save.isSuccess && <p className="success" role="status">{t('The contact details were saved.')}</p>}
      <button className="button" disabled={save.isPending}>{t('Save changes')}</button>
    </form>
  );
}

function StudentClasses({ student }: { student: PersonDetails }) {
  const [isAdding, setIsAdding] = useState(false);
  const [removed, setRemoved] = useState<PersonDetails['classes'][number]>();
  return (
    <>
      <SectionTitle title={t('Classes')}>
        <button className="button outline" onClick={() => setIsAdding(true)}><Icon name="add" size={18} />{t('Add to a class')}</button>
      </SectionTitle>
      {student.classes.length === 0 ? (
        <p className="warning">{t('They see no lessons or homework until you add them to a class.')}</p>
      ) : (
        <div className="table">
          <table className="small-table" aria-label={t('Classes of {name}', { name: student.fullName })}>
            <thead><tr><th>{t('Class')}</th><th>{t('Subjects')}</th><th className="end">{t('Actions')}</th></tr></thead>
            <tbody>
              {student.classes.map((item) => (
                <tr key={item.enrollmentId}>
                  <th scope="row"><Link to={`/classes/${item.classId}`} className="link">{item.className}</Link></th>
                  <td>{item.subjects.join(', ') || <span className="muted">{t('No subject yet')}</span>}</td>
                  <td className="end">
                    <span className="icon-buttons">
                      <IconButton icon="close" label={t('Remove from {class}', { class: item.className })} onClick={() => setRemoved(item)} />
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {isAdding && <AddToClass student={student} joined={student.classes.map((c) => c.classId)} onClose={() => setIsAdding(false)} />}
      {removed && (
        <ConfirmDialog
          title={t('Remove from {class}?', { class: removed.className })}
          text={t('{name} will no longer see the lessons and homework of {class}. You can add them again.', {
            name: student.fullName, class: removed.className,
          })}
          action={t('Remove')}
          onConfirm={() => api.unenroll(removed.enrollmentId)}
          onClose={() => setRemoved(undefined)}
        />
      )}
    </>
  );
}

function StudentParents({ student }: { student: PersonDetails }) {
  const [isLinking, setIsLinking] = useState(false);
  const [unlinked, setUnlinked] = useState<Person>();
  const [selected, setSelected] = useState<Person[]>([]);
  const close = () => {
    setIsLinking(false);
    setSelected([]);
  };
  const link = useChange(() => api.linkChild(selected[0].id, student.id), close);
  return (
    <>
      <SectionTitle title={t('Parents')}>
        <button className="button outline" onClick={() => setIsLinking(true)}><Icon name="add" size={18} />{t('Link a parent')}</button>
      </SectionTitle>
      {student.parents.length === 0 ? (
        <p className="text">{t('No parent follows this student yet.')}</p>
      ) : (
        <div className="table">
          <table className="small-table" aria-label={t('Parents of {name}', { name: student.fullName })}>
            <thead><tr><th>{t('Name')}</th><th>{t('Username')}</th><th className="end">{t('Actions')}</th></tr></thead>
            <tbody>
              {student.parents.map((parent) => (
                <tr key={parent.id}>
                  <th scope="row"><PersonCell person={parent} to={`/people/${parent.id}`} /></th>
                  <td className="muted">{parent.username}</td>
                  <td className="end">
                    <span className="icon-buttons">
                      <IconButton icon="close" label={t('Unlink {name}', { name: parent.fullName })} onClick={() => setUnlinked(parent)} />
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {isLinking && (
        <FormDialog
          title={t('Link a parent')}
          text={t('They will see the homework, grades and attendance of {name}.', { name: student.fullName })}
          action={t('Link parent')}
          isBusy={link.isPending}
          canSubmit={selected.length > 0}
          error={link.error}
          onSubmit={() => link.mutate()}
          onClose={close}
        >
          <PersonPicker label={t('Parent')} role="Parent" exclude={student.parents.map((p) => p.id)} selected={selected} onChange={setSelected} />
        </FormDialog>
      )}
      {unlinked && <Unlink parent={unlinked} student={student} onClose={() => setUnlinked(undefined)} />}
    </>
  );
}

function Unlink({ parent, student, onClose }: { parent: Person; student: Person; onClose: () => void }) {
  return (
    <ConfirmDialog
      title={t('Unlink {parent} and {student}?', { parent: parent.fullName, student: student.fullName })}
      text={t('{name} will no longer see this student’s homework, grades and attendance. You can link them again.', { name: parent.fullName })}
      action={t('Unlink')}
      onConfirm={() => api.unlinkChild(parent.id, student.id)}
      onClose={onClose}
    />
  );
}

function Children({ parent }: { parent: PersonDetails }) {
  const [unlinked, setUnlinked] = useState<Person>();
  const [selected, setSelected] = useState<Person[]>([]);
  // A new key empties the search after a child was linked.
  const [linked, setLinked] = useState(0);
  const link = useChange(() => api.linkChild(parent.id, selected[0].id), () => {
    setSelected([]);
    setLinked(linked + 1);
  });
  const hasChildren = parent.children.length > 0;
  return (
    <>
      <SectionTitle title={t('Children')} />
      {hasChildren ? (
        <div className="table">
          <table className="small-table" aria-label={t('Children of {name}', { name: parent.fullName })}>
            <thead><tr><th>{t('Name')}</th><th>{t('Class')}</th><th className="end">{t('Actions')}</th></tr></thead>
            <tbody>
              {parent.children.map((child) => (
                <tr key={child.id}>
                  <th scope="row"><PersonCell person={child} showUsername to={`/people/${child.id}`} /></th>
                  <td>{child.classes.join(', ') || <span className="warning">{t('No class')}</span>}</td>
                  <td className="end">
                    <span className="icon-buttons">
                      <IconButton icon="close" label={t('Unlink {name}', { name: child.fullName })} onClick={() => setUnlinked(child)} />
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <p className="warning">{t('They see an empty app until you link a child.')}</p>
      )}
      <form className="card tinted" onSubmit={submit(() => link.mutate())}>
        <SectionTitle title={hasChildren ? t('Link another child') : t('Link a child')} />
        <p className="text">{t('{name} will see this student’s homework, grades and attendance.', { name: parent.fullName })}</p>
        <PersonPicker
          key={linked} label={t('Student')} role="Student" exclude={parent.children.map((c) => c.id)}
          selected={selected} onChange={setSelected}
        />
        <ErrorText error={link.error} />
        <div><button className="button" disabled={selected.length === 0 || link.isPending}>{t('Link child')}</button></div>
      </form>
      {unlinked && <Unlink parent={parent} student={unlinked} onClose={() => setUnlinked(undefined)} />}
    </>
  );
}

function TeacherGroups({ teacher }: { teacher: PersonDetails }) {
  const subjects = [...new Set(teacher.groups.map((group) => group.subjectName))];
  return (
    <>
      <SectionTitle title={t('Subjects and classes')} />
      {subjects.length === 0 ? (
        <p className="warning">{t('They have no class yet. Open a class to give them a subject.')}</p>
      ) : (
        <div className="table">
          <table className="small-table" aria-label={t('Subjects of {name}', { name: teacher.fullName })}>
            <thead><tr><th>{t('Subject')}</th><th>{t('Classes')}</th></tr></thead>
            <tbody>
              {subjects.map((subject) => {
                const groups = teacher.groups.filter((group) => group.subjectName === subject);
                return (
                  <tr key={subject}>
                    <th scope="row"><SubjectTag name={subject} /></th>
                    <td>
                      {groups.length === 1
                        ? <Link to={`/classes/${groups[0].classId}`} className="link">{groups[0].className}</Link>
                        : classList(groups.map((group) => group.className))}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}

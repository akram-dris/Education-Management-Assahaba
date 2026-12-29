import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import { api, type Person } from '../api';
import { AddToClass } from '../components/AddToClass';
import { Icon } from '../components/Icon';
import {
  FormDialog, Loaded, PageHeader, PersonCell, SectionTitle, SubjectTag, TextField, useChange,
} from '../components/ui';
import { plural, t } from '../settings';

export function Classes() {
  const classes = useQuery({ queryKey: ['classes'], queryFn: api.classes });
  const groups = useQuery({ queryKey: ['groups'], queryFn: api.groups });
  const enrollments = useQuery({ queryKey: ['enrollments'], queryFn: api.enrollments });
  const dashboard = useQuery({ queryKey: ['dashboard'], queryFn: api.dashboard });
  const [isAdding, setIsAdding] = useState(false);
  const [student, setStudent] = useState<Person>();
  const studentCount = new Set(enrollments.data?.map((enrollment) => enrollment.studentId)).size;

  return (
    <>
      <PageHeader
        title={t('Classes')}
        text={classes.data && enrollments.data &&
          t('{classes} with {students}', {
            classes: plural(classes.data.length, '{count} class', '{count} classes'),
            students: plural(studentCount, '{count} student', '{count} students'),
          })}
      >
        <button className="button" onClick={() => setIsAdding(true)}><Icon name="add" size={18} />{t('Add class')}</button>
      </PageHeader>
      <Loaded queries={[classes, groups, enrollments, dashboard]}>
        {() => (
          <>
            {classes.data!.length === 0 && <p className="subtitle">{t('There are no classes yet. Add the first one.')}</p>}
            <div className="class-grid">
              {classes.data!.map((item) => {
                const subjects = [...new Set(groups.data!.filter((g) => g.classId === item.id).map((g) => g.subjectName))];
                const missing = dashboard.data!.groupsWithoutTeacher.filter((g) => g.classId === item.id);
                return (
                  <Link key={item.id} to={`/classes/${item.id}`} className="card tinted class-card">
                    <span className="class-name"><strong>{item.name}</strong><Icon name="next" /></span>
                    <span className="subtitle">
                      {plural(enrollments.data!.filter((e) => e.classId === item.id).length, '{count} student', '{count} students')}
                    </span>
                    {subjects.length > 0 && (
                      <span className="chips">{subjects.map((name) => <SubjectTag key={name} name={name} />)}</span>
                    )}
                    {missing.map((g) => <span key={g.allocationId} className="warning">{t('No {subject} teacher yet', { subject: g.subjectName })}</span>)}
                    {subjects.length + missing.length === 0 && <span className="warning">{t('No subject yet')}</span>}
                  </Link>
                );
              })}
            </div>
            {dashboard.data!.studentsWithoutClass.length > 0 && (
              <section className="card">
                <SectionTitle title={t('Students without a class')} />
                <p className="text">{t('They see no lessons or homework until you add them to a class.')}</p>
                <div>
                  {dashboard.data!.studentsWithoutClass.map((person) => (
                    <div key={person.id} className="person-row">
                      <PersonCell person={person} showUsername to={`/people/${person.id}`} />
                      <button className="button outline" aria-label={t('Add {name} to a class', { name: person.fullName })} onClick={() => setStudent(person)}>
                        {t('Add to a class')}
                      </button>
                    </div>
                  ))}
                </div>
              </section>
            )}
          </>
        )}
      </Loaded>
      {isAdding && <ClassName onClose={() => setIsAdding(false)} />}
      {student && <AddToClass student={student} onClose={() => setStudent(undefined)} />}
    </>
  );
}

/** Adds a class, or renames the given one. */
export function ClassName({ schoolClass, onClose }: { schoolClass?: { id: string; name: string }; onClose: () => void }) {
  const [name, setName] = useState(schoolClass?.name ?? '');
  const save = useChange(
    async () => { await (schoolClass ? api.renameClass(schoolClass.id, name.trim()) : api.addClass(name.trim())); },
    onClose,
  );
  return (
    <FormDialog
      title={schoolClass ? t('Rename {name}', { name: schoolClass.name }) : t('Add class')}
      text={schoolClass ? undefined : t('You can add its subjects and students next.')}
      width={480}
      action={schoolClass ? t('Rename') : t('Add class')}
      isBusy={save.isPending}
      canSubmit={name.trim() !== ''}
      error={save.error}
      onSubmit={() => save.mutate()}
      onClose={onClose}
    >
      <TextField label={t('Name')} required placeholder={t('For example, Class E')} value={name} onChange={(e) => setName(e.target.value)} />
    </FormDialog>
  );
}

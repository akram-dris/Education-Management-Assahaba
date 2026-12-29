import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { api, type Enrollment, type Person } from '../api';
import { Icon } from '../components/Icon';
import { PersonPicker } from '../components/PersonPicker';
import {
  ConfirmDialog, ErrorText, FormDialog, IconButton, Loaded, PageHeader, PersonCell, SectionTitle, SelectField, SubjectTag,
  submit, useChange,
} from '../components/ui';
import { ClassName } from './Classes';
import { plural, t } from '../settings';

/** A subject of the class. Without a teacher when the teacher's account was deleted. */
interface ClassSubject {
  id: string;
  subjectId: string;
  subjectName: string;
  teacher?: { id: string; name: string };
}

const useTeachers = () =>
  useQuery({
    queryKey: ['people', 'teachers'],
    queryFn: async () => (await api.people({ role: 'Teacher', pageSize: 500 })).items,
  });

export function ClassDetails() {
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const classes = useQuery({ queryKey: ['classes'], queryFn: api.classes });
  const groups = useQuery({ queryKey: ['groups'], queryFn: api.groups });
  const enrollments = useQuery({ queryKey: ['enrollments'], queryFn: api.enrollments });
  const dashboard = useQuery({ queryKey: ['dashboard'], queryFn: api.dashboard });
  const lessons = useQuery({ queryKey: ['lessons'], queryFn: api.lessons });

  const [dialog, setDialog] = useState<'rename' | 'delete' | 'students'>();
  const [changed, setChanged] = useState<ClassSubject>();
  const [removedSubject, setRemovedSubject] = useState<ClassSubject>();
  const [removedStudent, setRemovedStudent] = useState<Enrollment>();
  const close = () => setDialog(undefined);

  const schoolClass = classes.data?.find((item) => item.id === id);
  const students = enrollments.data?.filter((enrollment) => enrollment.classId === id) ?? [];
  const subjects: ClassSubject[] = [
    ...(groups.data ?? []).filter((g) => g.classId === id).map((g) => ({
      id: g.id, subjectId: g.subjectId, subjectName: g.subjectName, teacher: { id: g.teacherId, name: g.teacherName },
    })),
    ...(dashboard.data?.groupsWithoutTeacher ?? []).filter((g) => g.classId === id).map((g) => ({
      id: g.allocationId, subjectId: g.subjectId, subjectName: g.subjectName,
    })),
  ];
  const back = { to: '/classes', label: t('Classes') };

  if (classes.data && !schoolClass) return <PageHeader title={t('Class not found')} text={t('It may have been deleted.')} back={back} />;

  return (
    <>
      <PageHeader title={schoolClass?.name ?? t('Class')} text={enrollments.data && plural(students.length, '{count} student', '{count} students')} back={back}>
        <button className="button outline" disabled={!schoolClass} onClick={() => setDialog('rename')}>
          <Icon name="edit" size={18} />{t('Rename')}
        </button>
        <button className="button danger-outline" disabled={!schoolClass} onClick={() => setDialog('delete')}>
          <Icon name="trash" size={18} />{t('Delete class')}
        </button>
      </PageHeader>
      <Loaded queries={[classes, groups, enrollments, dashboard, lessons]}>
        {() => (
          <>
            <SectionTitle title={t('Subjects and teachers')} />
            {subjects.length === 0 ? (
              <p className="warning">{t('This class has no subject yet. Add the first one below.')}</p>
            ) : (
              <div className="table">
                <table aria-label={t('Subjects of {name}', { name: schoolClass!.name })}>
                  <thead>
                    <tr>
                      <th style={{ width: '24%' }}>{t('Subject')}</th>
                      <th style={{ width: '32%' }}>{t('Teacher')}</th>
                      <th style={{ width: '26%' }}>{t('Lessons')}</th>
                      <th style={{ width: '18%' }} className="end">{t('Actions')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {subjects.map((subject) => (
                      <tr key={subject.id}>
                        <th scope="row"><SubjectTag name={subject.subjectName} /></th>
                        <td>
                          {subject.teacher
                            ? <PersonCell person={{ fullName: subject.teacher.name, username: '' }} to={`/people/${subject.teacher.id}`} />
                            : <span className="warning">{t('No teacher')}</span>}
                        </td>
                        <td>
                          {subject.teacher
                            ? t('{count} a week', { count: lessons.data!.filter((lesson) => lesson.allocationId === subject.id).length })
                            : <span className="muted">{t('Hidden until you choose a teacher')}</span>}
                        </td>
                        <td className="end">
                          <span className="icon-buttons">
                            <IconButton icon="edit" green label={t('Change the {subject} teacher', { subject: subject.subjectName })} onClick={() => setChanged(subject)} />
                            <IconButton icon="trash" label={t('Remove {name}', { name: subject.subjectName })} onClick={() => setRemovedSubject(subject)} />
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            <AddSubject classId={id} taught={subjects.map((subject) => subject.subjectId)} />

            <SectionTitle title={t('Students')}>
              <button className="button outline" onClick={() => setDialog('students')}><Icon name="add" size={18} />{t('Add students')}</button>
            </SectionTitle>
            {students.length === 0 ? (
              <p className="text">{t('There are no students in this class yet.')}</p>
            ) : (
              <div className="table">
                <table aria-label={t('Students of {name}', { name: schoolClass!.name })}>
                  <thead>
                    <tr>
                      <th style={{ width: '44%' }}>{t('Name')}</th>
                      <th style={{ width: '36%' }}>{t('Username')}</th>
                      <th style={{ width: '20%' }} className="end">{t('Actions')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {students.map((student) => (
                      <tr key={student.id}>
                        <th scope="row"><PersonCell person={student} to={`/people/${student.studentId}`} /></th>
                        <td className="muted">{student.username}</td>
                        <td className="end">
                          <span className="icon-buttons">
                            <IconButton
                              icon="close" label={t('Remove {name} from {class}', { name: student.fullName, class: schoolClass!.name })}
                              onClick={() => setRemovedStudent(student)}
                            />
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </>
        )}
      </Loaded>

      {dialog === 'rename' && <ClassName schoolClass={schoolClass} onClose={close} />}
      {dialog === 'students' && (
        <AddStudents classId={id} className={schoolClass!.name} joined={students.map((s) => s.studentId)} onClose={close} />
      )}
      {dialog === 'delete' && (
        <ConfirmDialog
          title={t('Delete {name}?', { name: schoolClass!.name })}
          text={[
            t('Its lessons and homework will no longer show in the app.'),
            students.length > 0 && plural(
              students.length,
              'Its {count} student will keep their account, but leave this class.',
              'Its {count} students will keep their account, but leave this class.',
            ),
            t('You cannot undo this.'),
          ].filter(Boolean).join(' ')}
          keep={t('Keep class')}
          action={t('Delete class')}
          onConfirm={() => api.deleteClass(id)}
          onClose={close}
          onDone={() => navigate('/classes')}
        />
      )}
      {changed && <ChangeTeacher classId={id} subject={changed} onClose={() => setChanged(undefined)} />}
      {removedSubject && (
        <ConfirmDialog
          title={t('Remove {name} from {class}?', { name: removedSubject.subjectName, class: schoolClass!.name })}
          text={t('Its lessons and homework in this class will no longer show in the app. You cannot undo this.')}
          action={t('Remove')}
          onConfirm={() => api.deleteGroup(removedSubject.id)}
          onClose={() => setRemovedSubject(undefined)}
        />
      )}
      {removedStudent && (
        <ConfirmDialog
          title={t('Remove {name}?', { name: removedStudent.fullName })}
          text={t('They will no longer see the lessons and homework of {class}. You can add them again.', { class: schoolClass!.name })}
          action={t('Remove')}
          onConfirm={() => api.unenroll(removedStudent.id)}
          onClose={() => setRemovedStudent(undefined)}
        />
      )}
    </>
  );
}

function AddSubject({ classId, taught }: { classId: string; taught: string[] }) {
  const subjects = useQuery({ queryKey: ['subjects'], queryFn: api.subjects });
  const teachers = useTeachers();
  const [subjectId, setSubjectId] = useState('');
  const [teacherId, setTeacherId] = useState('');
  const add = useChange(() => api.addGroup({ classId, subjectId, teacherId }), () => {
    setSubjectId('');
    setTeacherId('');
  });
  const others = subjects.data?.filter((subject) => !taught.includes(subject.id)) ?? [];
  return (
    <form className="card tinted" onSubmit={submit(() => add.mutate())}>
      <SectionTitle title={t('Add a subject')} />
      {subjects.data && others.length === 0 ? (
        <p className="text">{t('This class has every subject. Add a new one on the Subjects page.')}</p>
      ) : (
        <div className="fields end">
          <SelectField label={t('Subject')} required value={subjectId} onChange={(e) => setSubjectId(e.target.value)}>
            <option value="">{t('Choose a subject')}</option>
            {others.map((subject) => <option key={subject.id} value={subject.id}>{subject.name}</option>)}
          </SelectField>
          <SelectField label={t('Teacher')} required value={teacherId} onChange={(e) => setTeacherId(e.target.value)}>
            <option value="">{t('Choose a teacher')}</option>
            {teachers.data?.map((teacher) => <option key={teacher.id} value={teacher.id}>{teacher.fullName}</option>)}
          </SelectField>
          <button className="button" disabled={add.isPending}><Icon name="add" size={18} />{t('Add subject')}</button>
        </div>
      )}
      <ErrorText error={add.error ?? subjects.error ?? teachers.error} />
    </form>
  );
}

function ChangeTeacher({ classId, subject, onClose }: { classId: string; subject: ClassSubject; onClose: () => void }) {
  const teachers = useTeachers();
  const [teacherId, setTeacherId] = useState(subject.teacher?.id ?? '');
  const save = useChange(() => api.updateGroup(subject.id, { classId, subjectId: subject.subjectId, teacherId }), onClose);
  return (
    <FormDialog
      title={t('Choose the {subject} teacher', { subject: subject.subjectName })}
      text={t('The lessons and homework of the class stay the same.')}
      width={480}
      action={t('Save')}
      isBusy={save.isPending}
      error={save.error ?? teachers.error}
      onSubmit={() => save.mutate()}
      onClose={onClose}
    >
      <SelectField label={t('Teacher')} required value={teacherId} onChange={(e) => setTeacherId(e.target.value)}>
        <option value="">{t('Choose a teacher')}</option>
        {teachers.data?.map((teacher) => <option key={teacher.id} value={teacher.id}>{teacher.fullName}</option>)}
      </SelectField>
    </FormDialog>
  );
}

function AddStudents({ classId, className, joined, onClose }: {
  classId: string;
  className: string;
  joined: string[];
  onClose: () => void;
}) {
  const [selected, setSelected] = useState<Person[]>([]);
  const add = useChange(async () => {
    for (const student of selected) {
      await api.enroll(student.id, classId);
      // Students who were added leave the selection, so trying again only adds the others.
      setSelected((current) => current.filter((person) => person.id !== student.id));
    }
  }, onClose);
  return (
    <FormDialog
      title={t('Add students to {class}', { class: className })}
      action={selected.length > 0 ? plural(selected.length, 'Add {count} student', 'Add {count} students') : t('Add students')}
      isBusy={add.isPending}
      canSubmit={selected.length > 0}
      error={add.error}
      onSubmit={() => add.mutate()}
      onClose={onClose}
    >
      <PersonPicker label={t('Students')} role="Student" exclude={joined} selected={selected} onChange={setSelected} isMultiple showAll />
    </FormDialog>
  );
}

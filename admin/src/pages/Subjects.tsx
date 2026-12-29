import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { api, type Subject } from '../api';
import { Icon } from '../components/Icon';
import {
  ConfirmDialog, ErrorText, FormDialog, IconButton, Loaded, PageHeader, SectionTitle, submit, TextArea, TextField, useChange,
} from '../components/ui';
import { classList, subjectColor } from '../format';
import { t } from '../settings';

export function Subjects() {
  const subjects = useQuery({ queryKey: ['subjects'], queryFn: api.subjects });
  const groups = useQuery({ queryKey: ['groups'], queryFn: api.groups });
  const [edited, setEdited] = useState<Subject>();
  const [deleted, setDeleted] = useState<Subject>();
  return (
    <>
      <PageHeader title={t('Subjects')} text={t('What the school teaches')} />
      <Loaded queries={[subjects, groups]}>
        {() => (
          <>
            {subjects.data!.length > 0 && (
              <div className="subject-grid">
                {subjects.data!.map((subject) => {
                  const classes = groups.data!.filter((g) => g.subjectId === subject.id).map((g) => g.className);
                  return (
                    <article key={subject.id} className="subject-card">
                      <h2 className={subjectColor(subject.name)}>{subject.name}</h2>
                      <div>
                        <p className="description">{subject.description || <span className="muted">{t('No description yet')}</span>}</p>
                        <span className="text">{classList([...new Set(classes)].sort())}</span>
                        <div className="icon-buttons start">
                          <IconButton icon="edit" green label={t('Edit {name}', { name: subject.name })} onClick={() => setEdited(subject)} />
                          <IconButton icon="trash" label={t('Delete {name}', { name: subject.name })} onClick={() => setDeleted(subject)} />
                        </div>
                      </div>
                    </article>
                  );
                })}
              </div>
            )}
            <AddSubject />
          </>
        )}
      </Loaded>
      {edited && <EditSubject subject={edited} onClose={() => setEdited(undefined)} />}
      {deleted && (
        <ConfirmDialog
          title={t('Delete {name}?', { name: deleted.name })}
          text={t('Its lessons and homework will no longer show in the app, in every class. You cannot undo this.')}
          keep={t('Keep subject')}
          action={t('Delete subject')}
          onConfirm={() => api.deleteSubject(deleted.id)}
          onClose={() => setDeleted(undefined)}
        />
      )}
    </>
  );
}

function SubjectFields({ name, description, setName, setDescription }: {
  name: string;
  description: string;
  setName: (value: string) => void;
  setDescription: (value: string) => void;
}) {
  return (
    <>
      <TextField label={t('Name')} required placeholder={t('For example, Islamic studies')} value={name} onChange={(e) => setName(e.target.value)} />
      <TextArea
        label={t('Description')} rows={4} placeholder={t('Students read this on the course page')}
        value={description} onChange={(e) => setDescription(e.target.value)}
      />
    </>
  );
}

function AddSubject() {
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const add = useChange(() => api.addSubject(name.trim(), description.trim()), () => {
    setName('');
    setDescription('');
  });
  return (
    <form className="card tinted" onSubmit={submit(() => add.mutate())}>
      <SectionTitle title={t('Add a subject')} />
      <SubjectFields {...{ name, description, setName, setDescription }} />
      <ErrorText error={add.error} />
      <div><button className="button" disabled={add.isPending}><Icon name="add" size={18} />{t('Add subject')}</button></div>
    </form>
  );
}

function EditSubject({ subject, onClose }: { subject: Subject; onClose: () => void }) {
  const [name, setName] = useState(subject.name);
  const [description, setDescription] = useState(subject.description ?? '');
  const save = useChange(() => api.updateSubject(subject.id, name.trim(), description.trim()), onClose);
  return (
    <FormDialog
      title={t('Edit {name}', { name: subject.name })} action={t('Save changes')} isBusy={save.isPending} error={save.error}
      onSubmit={() => save.mutate()} onClose={onClose}
    >
      <SubjectFields {...{ name, description, setName, setDescription }} />
    </FormDialog>
  );
}

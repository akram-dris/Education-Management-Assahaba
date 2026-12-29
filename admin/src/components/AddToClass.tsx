import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { api } from '../api';
import { FormDialog, SelectField, useChange } from './ui';
import { t } from '../settings';

export function AddToClass({ student, joined = [], onClose }: {
  student: { id: string; fullName: string };
  /** IDs of the classes the student is already in. */
  joined?: string[];
  onClose: () => void;
}) {
  const classes = useQuery({ queryKey: ['classes'], queryFn: api.classes });
  const [classId, setClassId] = useState('');
  const add = useChange(() => api.enroll(student.id, classId), onClose);
  const others = classes.data?.filter((item) => !joined.includes(item.id)) ?? [];
  return (
    <FormDialog
      title={t('Add to a class')}
      text={t('{name} will see its lessons and homework.', { name: student.fullName })}
      width={480}
      action={t('Add to class')}
      isBusy={add.isPending}
      error={add.error ?? classes.error}
      onSubmit={() => add.mutate()}
      onClose={onClose}
    >
      <SelectField
        label={t('Class')} required value={classId} onChange={(e) => setClassId(e.target.value)}
        hint={classes.data && others.length === 0 ? t('There is no other class. Add one on the Classes page.') : undefined}
      >
        <option value="">{t('Choose a class')}</option>
        {others.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
      </SelectField>
    </FormDialog>
  );
}

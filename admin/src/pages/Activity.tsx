import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { api, type ActivityEntry } from '../api';
import { Loaded, PageHeader, Tag } from '../components/ui';
import { dateTime, list } from '../format';
import { plural, t, type Text } from '../settings';

const actions: Record<ActivityEntry['action'], { label: Text; color: string }> = {
  Added: { label: 'Added', color: 'green' },
  Changed: { label: 'Changed', color: 'blue' },
  Deleted: { label: 'Deleted', color: 'red' },
};

/** What the backend calls the items and their fields. See ActivityRecorder.cs. */
const kinds: Record<string, Text> = {
  Person: 'Person', Class: 'Class', Subject: 'Subject', News: 'News', Lesson: 'Lesson', Group: 'Subject in a class',
  Enrollment: 'Student in a class', ParentLink: 'Parent and child', Homework: 'Homework', Answer: 'Answer',
  Attendance: 'Attendance',
};
const fields: Record<string, Text> = {
  FullName: 'Full name', Password: 'Password', Email: 'Email', PhoneNumber: 'Phone', Address: 'Address', PhotoId: 'Photo',
  DeletionRequestedAt: 'Account request', Name: 'Name', Description: 'Description', Title: 'Title', Content: 'Text',
  ImageId: 'Photo', TeacherId: 'Teacher', ClassId: 'Class', SubjectId: 'Subject', AllocationId: 'Subject and teacher',
  Day: 'Day', StartTime: 'Starts', EndTime: 'Ends', DueDate: 'Due date',
};
const label = (texts: Record<string, Text>, name: string) => (texts[name] ? t(texts[name]) : name);

export function Activity() {
  const [page, setPage] = useState(1);
  const activity = useQuery({
    queryKey: ['activity', page],
    queryFn: () => api.activity(page),
    placeholderData: keepPreviousData,
  });

  return (
    <>
      <PageHeader title={t('Activity')} text={t('What the admins changed in the last year. Nobody can edit this list.')} />
      <Loaded queries={[activity]}>
        {() => {
          const { items, totalCount, pageSize } = activity.data!;
          if (totalCount === 0) return <p className="subtitle" role="status">{t('There is no activity yet.')}</p>;
          return (
            <>
              <div className="table">
                <table aria-label={t('Activity')}>
                  <thead>
                    <tr>
                      <th style={{ width: '20%' }}>{t('Date')}</th>
                      <th style={{ width: '20%' }}>{t('Admin')}</th>
                      <th style={{ width: '18%' }}>{t('Action')}</th>
                      <th style={{ width: '42%' }}>{t('Item')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {items.map((entry) => (
                      <tr key={entry.id}>
                        <td className="muted">{dateTime(entry.at)}</td>
                        <td>{entry.adminName}</td>
                        <td><Tag color={actions[entry.action].color}>{t(actions[entry.action].label)}</Tag></td>
                        <th scope="row">
                          <span className="stack-2">
                            <span className="name">{entry.name || t('Deleted student')}</span>
                            <span className="small">
                              {label(kinds, entry.kind)}
                              {entry.fields.length > 0 && ` · ${list([...new Set(entry.fields.map((field) => label(fields, field)))])}`}
                            </span>
                          </span>
                        </th>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <div className="toolbar">
                <span className="text" role="status">
                  {plural(totalCount, '{count} change', '{count} changes')}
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
    </>
  );
}
